using Lyra.Web;
using Microsoft.AspNetCore.StaticFiles;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.TypeInfoResolverChain.Insert(0, WebJson.Default)
);

var app = builder.Build();
var root = app.Environment.ContentRootPath;
var version = Environment.GetEnvironmentVariable("LYRA_VERSION") is { Length: > 0 } v
    ? v
    : ReadVersion(root);
var downloadDir = Environment.GetEnvironmentVariable("LYRA_DOWNLOAD_DIR")
    ?? Path.Combine(root, "download");
var notesFile = new[]
{
    Path.Combine(AppContext.BaseDirectory, "release-notes.json"),
    Path.Combine(root, "release-notes.json"),
}.FirstOrDefault(File.Exists);
var release = ReleaseFiles.Load(downloadDir, version, notesFile);
var publicUrl = Environment.GetEnvironmentVariable("LYRA_PUBLIC_URL");

app.Logger.LogInformation(
    "Lyra web {Version}. Lyra.exe: {Exe}",
    version,
    release.ExePath ?? "missing"
);

app.Use(
    async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        await next();
    }
);
app.UseDefaultFiles();
app.UseStaticFiles(
    new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            var name = ctx.File.Name;
            // HTML, CSS and JS revalidate on each load, so that a new version shows at once.
            ctx.Context.Response.Headers.CacheControl =
                name.EndsWith(".html") || name.EndsWith(".css") || name.EndsWith(".js")
                    ? "no-cache"
                    : "public, max-age=3600";
        },
    }
);

app.MapGet("/healthz", () => Results.Text("ok"));

app.MapGet("/api/info", (HttpContext ctx) =>
{
    ctx.Response.Headers.CacheControl = "no-cache";
    return release.HasExe
        ? Results.Json(release.Info, WebJson.Default.UpdateInfo)
        : Results.StatusCode(503);
});

app.MapGet("/download/{file}", (string file) =>
    release.ExePath is { } path
    && string.Equals(file, ReleaseFiles.ExeName, StringComparison.OrdinalIgnoreCase)
        ? Results.File(
            path,
            "application/vnd.microsoft.portable-executable",
            ReleaseFiles.ExeName,
            enableRangeProcessing: true
        )
        : Results.NotFound()
);

app.MapGet("/install.ps1", (HttpContext ctx) =>
{
    var baseUrl = publicUrl is { Length: > 0 }
        ? publicUrl
        : $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    ctx.Response.Headers.CacheControl = "no-cache";
    return Results.Text(InstallScript.Build(baseUrl, version), "text/plain; charset=utf-8");
});

app.MapGet("/api/version", () => Results.Text(version));

app.Run();

static string ReadVersion(string root)
{
    foreach (var dir in new[] { root, Path.Combine(root, "..", "..") })
    {
        var file = Path.Combine(dir, "VERSION");
        if (File.Exists(file))
        {
            return File.ReadAllText(file).Trim();
        }
    }
    return "0.0.0";
}

public partial class Program;
