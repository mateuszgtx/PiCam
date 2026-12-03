using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;

namespace pi_camera.Services;

public static class CatalogEndpoints
{
    public static void MapPhotoCatalog(this WebApplication app, PhotoCatalog store)
    {
        var api = app.MapGroup("/api/catalog");
        api.MapGet("/files", () => Results.Ok(store.AvailableFiles()));
        api.MapGet("/photos", (string? q, bool? favorite) => Results.Ok(store.List(q, favorite == true)));
        api.MapGet("/photos/{id:long}", (long id) => store.Get(id) is { } entry ? Results.Ok(entry) : Missing());
        api.MapGet("/photos/{id:long}/image", (long id) =>
        {
            var entry = store.Get(id);
            var path = store.ResolvePhoto(entry?.FileName);
            if (path is null) return Missing();
            var type = Path.GetExtension(path).ToLowerInvariant() switch { ".png" => "image/png", ".bmp" => "image/bmp", _ => "image/jpeg" };
            return Results.File(path, type, enableRangeProcessing: true);
        });
        api.MapPost("/photos", async (HttpRequest request) =>
        {
            var input = await ReadInput(request);
            var errors = store.Validate(input, true);
            if (errors.Count != 0) return Results.ValidationProblem(errors);
            var entry = store.Create(input!);
            return entry is null ? Results.Conflict(new { message = "Plik jest już w katalogu." }) : Results.Created($"/api/catalog/photos/{entry.Id}", entry);
        });
        api.MapPut("/photos/{id:long}", async (long id, HttpRequest request) =>
        {
            if (store.Get(id) is null) return Missing();
            var input = await ReadInput(request);
            var errors = store.Validate(input, false);
            if (errors.Count != 0) return Results.ValidationProblem(errors);
            return store.Update(id, input!) is { } entry ? Results.Ok(entry) : Missing();
        });
        api.MapDelete("/photos/{id:long}", (long id) => store.Delete(id) ? Results.NoContent() : Missing());
    }

    private static IResult Missing() => Results.NotFound(new { message = "Nie znaleziono zdjęcia lub wpisu." });
    private static async Task<PhotoInput?> ReadInput(HttpRequest request)
    {
        if (!request.HasJsonContentType()) return null;
        try { return await request.ReadFromJsonAsync<PhotoInput>(cancellationToken: request.HttpContext.RequestAborted); }
        catch (JsonException) { return null; }
        catch (BadHttpRequestException) { return null; }
    }
}
