using System.Net;
using System.Security.Cryptography;
using System.Text;
using Lyra.Core.Updates;

namespace Lyra.Core.Tests;

public class UpdateTests
{
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct
        ) => Task.FromResult(respond(request));
    }

    private static HttpClient Client(string json, byte[]? file = null) =>
        new(
            new FakeHandler(r =>
                r.RequestUri!.AbsolutePath == "/api/info"
                    ? new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json"),
                    }
                    : new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(file ?? []),
                    }
            )
        );

    [Theory]
    [InlineData("1.10.0", "1.9.9", true)]
    [InlineData("1.2.0", "1.2.0", false)]
    [InlineData("v2.0", "1.99.99", true)]
    [InlineData("0.9.1", "1.0.0", false)]
    public void Versions_compare_by_number(string a, string b, bool greater) =>
        Assert.Equal(greater, AppVersion.Parse(a) > AppVersion.Parse(b));

    [Fact]
    public async Task Offers_a_higher_version()
    {
        var http = Client(
            """{ "name": "Lyra", "version": "1.3.0", "file": "Lyra.exe", "bytes": 3, "sha256": "", "notes": { "de": "Neu", "en": "New" } }"""
        );
        var offer = await new UpdateClient(http).CheckAsync(
            "https://lyra.example",
            AppVersion.Parse("1.2.0"),
            TestContext.Current.CancellationToken
        );
        Assert.NotNull(offer);
        Assert.Equal("https://lyra.example/download/Lyra.exe", offer.DownloadUri.ToString());
        Assert.Equal("Neu", offer.NotesFor("de"));
    }

    [Fact]
    public async Task Same_version_or_bad_answer_gives_no_offer()
    {
        var same = Client("""{ "version": "1.2.0", "file": "Lyra.exe" }""");
        Assert.Null(
            await new UpdateClient(same).CheckAsync(
                "https://x",
                AppVersion.Parse("1.2.0"),
                TestContext.Current.CancellationToken
            )
        );
        var bad = Client("not json");
        Assert.Null(
            await new UpdateClient(bad).CheckAsync(
                "https://x",
                AppVersion.Parse("1.2.0"),
                TestContext.Current.CancellationToken
            )
        );
    }

    [Fact]
    public async Task Download_checks_the_hash()
    {
        using var dir = new TempDir();
        var bytes = "EXE"u8.ToArray();
        var good = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var target = Path.Combine(dir.Path, "Lyra.new.exe");

        var okOffer = new UpdateOffer(
            "https://x",
            new UpdateInfo
            {
                Version = "2.0.0",
                File = "Lyra.exe",
                Bytes = 3,
                Sha256 = good,
            },
            new(2, 0, 0),
            new(1, 0, 0)
        );
        await new UpdateClient(Client("{}", bytes)).DownloadAsync(
            okOffer,
            target,
            ct: TestContext.Current.CancellationToken
        );
        Assert.Equal(bytes, File.ReadAllBytes(target));

        var badOffer = okOffer with { Info = okOffer.Info with { Sha256 = new string('0', 64) } };
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new UpdateClient(Client("{}", bytes)).DownloadAsync(
                badOffer,
                target + "2",
                ct: TestContext.Current.CancellationToken
            )
        );
        Assert.False(File.Exists(target + "2"));
    }

    [Fact]
    public void Source_comes_from_setting_then_file()
    {
        using var dir = new TempDir();
        var file = Path.Combine(dir.Path, "source.txt");
        Assert.Null(UpdateClient.ResolveSource("", file));
        File.WriteAllText(file, "https://lyra.familiegirard.ch\n");
        Assert.Equal("https://lyra.familiegirard.ch", UpdateClient.ResolveSource(null, file));
        Assert.Equal("https://other", UpdateClient.ResolveSource("https://other", file));
    }

    [Fact]
    public void Update_script_quotes_paths()
    {
        var script = UpdateScript.Build(
            42,
            @"C:\Temp\O'Neil\new.exe",
            @"C:\Lyra\Lyra.exe",
            @"C:\e.txt",
            @"C:\l.txt"
        );
        Assert.Contains("$pidToWait = 42", script);
        Assert.Contains("'C:\\Temp\\O''Neil\\new.exe'", script);
    }
}
