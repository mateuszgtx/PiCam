using pi_camera.Services;

namespace pi_camera;

public static partial class Program
{
    private static void RegisterCatalog(WebApplication app, string outputDir)
    {
        var root = Path.GetFullPath(outputDir);
        var db = Environment.GetEnvironmentVariable("CEGLA_CATALOG_DB");
        var store = new PhotoCatalog(string.IsNullOrWhiteSpace(db) ? Path.Combine(root, "catalog.sqlite") : db, root);
        app.MapPhotoCatalog(store);
        var page = Path.Combine(app.Environment.WebRootPath, "catalog", "index.html");
        app.MapGet("/catalog", () => Results.File(page, "text/html; charset=utf-8"));
        app.MapGet("/catalog/new", () => Results.File(page, "text/html; charset=utf-8"));
        app.MapGet("/catalog/photos/{id:long}", () => Results.File(page, "text/html; charset=utf-8"));
    }

    // Local presentation mode: only catalog, no GPIO, camera, Wi-Fi or streaming actions.
    private static async Task RunCatalogOnlyAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.WebHost.UseUrls(Arg(args, "--api-url=", "http://127.0.0.1:5000"));
        var app = builder.Build();
        app.UseStaticFiles();
        RegisterCatalog(app, Arg(args, "--out=", Path.Combine(Environment.CurrentDirectory, "demo-media")));
        app.MapGet("/", () => Results.Redirect("/catalog"));
        await app.RunAsync();
    }
}
