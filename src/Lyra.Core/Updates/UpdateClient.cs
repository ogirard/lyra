using System.Net.Http.Json;
using System.Security.Cryptography;
using Lyra.Core.Storage;

namespace Lyra.Core.Updates;

/// <summary>Asks the update server for a new version and downloads it.</summary>
public sealed class UpdateClient(HttpClient http)
{
    public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(4);

    /// <summary>The update source: the setting, else the file that install.ps1 wrote, else null.</summary>
    public static string? ResolveSource(string? setting, string sourceFile)
    {
        if (!string.IsNullOrWhiteSpace(setting))
        {
            return setting.Trim();
        }
        try
        {
            if (File.Exists(sourceFile))
            {
                var value = File.ReadAllText(sourceFile).Trim();
                return value.Length > 0 ? value : null;
            }
        }
        catch (IOException)
        {
            // No source: no update check.
        }
        return null;
    }

    /// <summary>Returns an offer when the server has a higher version. Returns null for each error.</summary>
    public async Task<UpdateOffer?> CheckAsync(
        string source,
        AppVersion current,
        CancellationToken ct = default
    )
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(CheckTimeout);
            var url = new Uri(new Uri(source.TrimEnd('/') + "/"), "api/info");
            var info = await http.GetFromJsonAsync(url, LyraJson.Context.UpdateInfo, timeout.Token);
            if (
                info is null
                || string.IsNullOrEmpty(info.File)
                || !AppVersion.TryParse(info.Version, out var version)
            )
            {
                return null;
            }
            return version > current ? new UpdateOffer(source, info, version, current) : null;
        }
        catch (Exception ex)
            when (ex
                    is HttpRequestException
                        or TaskCanceledException
                        or System.Text.Json.JsonException
                        or UriFormatException
                        or NotSupportedException
            )
        {
            return null;
        }
    }

    /// <summary>Downloads the new EXE to <paramref name="targetPath"/> and checks size and SHA-256.</summary>
    public async Task DownloadAsync(
        UpdateOffer offer,
        string targetPath,
        IProgress<double>? progress = null,
        CancellationToken ct = default
    )
    {
        var temp = targetPath + ".part";
        using (
            var response = await http.GetAsync(
                offer.DownloadUri,
                HttpCompletionOption.ResponseHeadersRead,
                ct
            )
        )
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? offer.Info.Bytes;
            await using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = File.Create(temp);
            var buffer = new byte[81920];
            long done = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, ct)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                done += read;
                if (total > 0)
                {
                    progress?.Report((double)done / total);
                }
            }
        }

        var info = new FileInfo(temp);
        if (offer.Info.Bytes > 0 && info.Length != offer.Info.Bytes)
        {
            File.Delete(temp);
            throw new InvalidDataException(
                $"The download has {info.Length} bytes, the server said {offer.Info.Bytes}."
            );
        }
        if (!string.IsNullOrEmpty(offer.Info.Sha256))
        {
            await using var stream = File.OpenRead(temp);
            var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
            if (!hash.Equals(offer.Info.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                stream.Close();
                File.Delete(temp);
                throw new InvalidDataException("The SHA-256 value of the download is not correct.");
            }
        }
        File.Move(temp, targetPath, overwrite: true);
    }
}
