using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Lyra.Core.Updates;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lyra.Web.Tests;

public sealed class WebTests : IDisposable
{
    private readonly string _dir = Path.Combine(
        Path.GetTempPath(),
        "lyra-web-tests-" + Guid.NewGuid().ToString("N")
    );
    private readonly byte[] _exe = RandomNumberGenerator.GetBytes(4096);

    public WebTests()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllBytes(Path.Combine(_dir, "Lyra.exe"), _exe);
        Environment.SetEnvironmentVariable("LYRA_DOWNLOAD_DIR", _dir);
        Environment.SetEnvironmentVariable("LYRA_VERSION", "9.8.7");
        Environment.SetEnvironmentVariable("LYRA_PUBLIC_URL", "https://lyra.example.ch");
    }

    public void Dispose() => Directory.Delete(_dir, true);

    private static HttpClient Client() => new WebApplicationFactory<Program>().CreateClient();

    [Fact]
    public async Task InfoGivesTheVersionSizeAndHash()
    {
        var info = await Client()
            .GetFromJsonAsync<UpdateInfo>("/api/info", TestContext.Current.CancellationToken);
        Assert.NotNull(info);
        Assert.Equal("9.8.7", info.Version);
        Assert.Equal("Lyra.exe", info.File);
        Assert.Equal(_exe.Length, info.Bytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(_exe)), info.Sha256);
    }

    [Fact]
    public async Task DownloadSupportsRanges()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/download/Lyra.exe");
        request.Headers.Range = new RangeHeaderValue(10, 19);
        var response = await Client().SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.PartialContent, response.StatusCode);
        var bytes = await response.Content.ReadAsByteArrayAsync(
            TestContext.Current.CancellationToken
        );
        Assert.Equal(_exe[10..20], bytes);
    }

    [Fact]
    public async Task OnlyLyraExeIsForDownload()
    {
        var response = await Client()
            .GetAsync("/download/other.exe", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InstallScriptUsesThePublicAddress()
    {
        var script = await Client()
            .GetStringAsync("/install.ps1", TestContext.Current.CancellationToken);
        Assert.Contains("$base = 'https://lyra.example.ch'", script);
        Assert.Contains("Get-FileHash", script);
        Assert.DoesNotContain("$home =", script);
    }

    [Fact]
    public async Task HomepageAndHealthAnswer()
    {
        var client = Client();
        Assert.Equal(
            "ok",
            await client.GetStringAsync("/healthz", TestContext.Current.CancellationToken)
        );
        var html = await client.GetStringAsync("/", TestContext.Current.CancellationToken);
        Assert.Contains("install.ps1", html);
    }

    [Fact]
    public async Task StylesAndScriptsRevalidateOnEachLoad()
    {
        using var client = Client();
        foreach (var path in new[] { "/css/site.css", "/js/site.js", "/" })
        {
            using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal("no-cache", response.Headers.CacheControl?.ToString());
        }
    }
}
