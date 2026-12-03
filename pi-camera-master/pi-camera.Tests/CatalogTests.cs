using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using pi_camera.Services;
using Xunit;

namespace Camera.Tests;

public sealed class CatalogTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cegla-tests-" + Guid.NewGuid().ToString("N"));
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private string Db => Path.Combine(_root, "catalog.sqlite");
    private const string Api = "/api/catalog/photos";
    private static PhotoInput Valid => new("sample.jpg", "Test zdjęcia", "Opis", true);

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_root);
        await File.WriteAllBytesAsync(Path.Combine(_root, "sample.jpg"), [0xff, 0xd8, 0xff, 0xd9]);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        _app = builder.Build();
        _app.MapPhotoCatalog(new PhotoCatalog(Db, _root));
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose(); await _app.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_root, true);
    }

    private async Task<PhotoEntry> CreateAsync()
    {
        using var response = await _client.PostAsJsonAsync(Api, Valid);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = (await response.Content.ReadFromJsonAsync<PhotoEntry>())!;
        Assert.Equal($"{Api}/{entry.Id}", response.Headers.Location?.OriginalString);
        return entry;
    }

    [Fact] public async Task Post_creates_entry_and_get_returns_it()
    {
        var created = await CreateAsync();
        Assert.Equal(created, await _client.GetFromJsonAsync<PhotoEntry>($"{Api}/{created.Id}"));
        Assert.Single((await _client.GetFromJsonAsync<PhotoEntry[]>(Api))!);
    }

    [Fact] public async Task Put_updates_metadata_without_changing_original_file()
    {
        var created = await CreateAsync();
        using var response = await _client.PutAsJsonAsync($"{Api}/{created.Id}", new PhotoInput("other.jpg", "Nowy tytuł", "Nowy opis", false));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await _client.GetFromJsonAsync<PhotoEntry>($"{Api}/{created.Id}"))!;
        Assert.Equal("Nowy tytuł", updated.Title); Assert.Equal("Nowy opis", updated.Description);
        Assert.False(updated.Favorite); Assert.Equal("sample.jpg", updated.FileName);
    }

    [Fact] public async Task Delete_removes_record_but_preserves_original()
    {
        var created = await CreateAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"{Api}/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Api}/{created.Id}")).StatusCode);
        Assert.True(File.Exists(Path.Combine(_root, "sample.jpg")));
    }

    [Fact] public async Task Post_rejects_empty_title()
    {
        using var response = await _client.PostAsJsonAsync(Api, Valid with { Title = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("title", await response.Content.ReadAsStringAsync());
        Assert.Empty((await _client.GetFromJsonAsync<PhotoEntry[]>(Api))!);
    }

    [Fact] public async Task Post_rejects_path_traversal()
    {
        using var response = await _client.PostAsJsonAsync(Api, Valid with { FileName = "../sample.jpg" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] public async Task Missing_entry_returns_404_for_get_put_delete()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(Api + "/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync(Api + "/999", Valid)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(Api + "/999")).StatusCode);
    }

    [Fact] public async Task Record_persists_when_store_is_reopened()
    {
        var created = await CreateAsync();
        var reopened = new PhotoCatalog(Db, _root);
        Assert.Equal(created, reopened.Get(created.Id));
    }

    [Fact] public async Task Duplicate_file_returns_conflict_and_filters_work()
    {
        await CreateAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsJsonAsync(Api, Valid)).StatusCode);
        Assert.Single((await _client.GetFromJsonAsync<PhotoEntry[]>(Api + "?q=Test&favorite=true"))!);
        Assert.Empty((await _client.GetFromJsonAsync<PhotoEntry[]>(Api + "?q=missing"))!);
    }

    [Fact] public async Task Image_endpoint_serves_existing_file()
    {
        var created = await CreateAsync();
        using var response = await _client.GetAsync($"{Api}/{created.Id}/image");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
    }
}
