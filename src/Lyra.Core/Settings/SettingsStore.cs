using Lyra.Core.Storage;

namespace Lyra.Core.Settings;

/// <summary>Reads and writes settings.json. A damaged file gives the default settings.</summary>
public sealed class SettingsStore(string path)
{
    public string Path { get; } = path;

    public AppSettings Load()
    {
        try
        {
            return File.Exists(Path)
                ? LyraJson.Deserialize<AppSettings>(File.ReadAllText(Path))
                : new AppSettings();
        }
        catch (Exception)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings) =>
        AtomicFile.WriteAllText(Path, LyraJson.Serialize(settings));
}
