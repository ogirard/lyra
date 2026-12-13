using Lyra.Core.Storage;

namespace Lyra.Core.Legacy;

public enum ImportMode
{
    Replace,
    Merge,
}

/// <summary>Reads a Lyra 2 folder and writes it into a store.</summary>
public static class LegacyImport
{
    public static ImportReport Run(
        string legacyFolder,
        LyraStore? store,
        ImportMode mode,
        bool dryRun
    )
    {
        var legacy = LegacyReader.Read(legacyFolder);
        var (data, report) = LegacyConverter.Convert(legacy);
        if (dryRun || store is null)
        {
            return report;
        }
        if (mode == ImportMode.Replace)
        {
            store.ReplaceAll(data);
        }
        else
        {
            var skipped = store.Merge(data);
            foreach (var song in skipped)
            {
                report.Warnings.Add(
                    $"Song {song.Number} \"{song.Title}\": the number is in use. Song skipped."
                );
            }
            report.Songs -= skipped.Count;
        }
        return report;
    }
}
