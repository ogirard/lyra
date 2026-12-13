using System.Diagnostics;
using System.Text.Json;

namespace Lyra.Tools;

/// <summary>
/// Makes the GitHub release vX.Y.Z from VERSION and release-notes.json. The release workflow
/// then builds Lyra.exe and the image. See docs/release.md.
/// </summary>
public static class ReleaseCommand
{
    public static int Run(string[] args)
    {
        var root = Repo.Root;
        var version = File.ReadAllText(Path.Combine(root, "VERSION")).Trim();
        var tag = "v" + version;
        var dryRun = args.Contains("--dry-run");

        if (Git(root, "rev-parse --abbrev-ref HEAD").Trim() != "main")
        {
            return Fail("Make a release from the branch main only.");
        }
        if (Git(root, "status --porcelain").Trim().Length > 0)
        {
            return Fail("The work tree has changes. Commit or remove them first.");
        }
        Git(root, "fetch origin main --quiet");
        if (Git(root, "rev-parse HEAD").Trim() != Git(root, "rev-parse origin/main").Trim())
        {
            return Fail("main and origin/main differ. Push or pull first.");
        }
        if (Git(root, $"tag --list {tag}").Trim().Length > 0)
        {
            return Fail($"The tag {tag} exists. Increase VERSION first.");
        }

        var notesFile = Path.Combine(root, "release-notes.json");
        var all = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
            File.ReadAllText(notesFile)
        ) ?? [];
        if (
            !all.TryGetValue(version, out var notes)
            || !notes.ContainsKey("de")
            || !notes.ContainsKey("en")
        )
        {
            return Fail($"release-notes.json has no German and English notes for {version}.");
        }

        var body = $"{notes["en"]}\n\n{notes["de"]}";
        var bodyFile = Path.Combine(Path.GetTempPath(), $"lyra-release-{version}.md");
        File.WriteAllText(bodyFile, body);
        Console.WriteLine($"Release {tag}:");
        Console.WriteLine(body);
        if (dryRun)
        {
            Console.WriteLine("Dry run: no release.");
            return 0;
        }
        var code = RunTool(
            root,
            "gh",
            $"release create {tag} --target main --title \"Lyra {version}\" --notes-file \"{bodyFile}\""
        );
        if (code == 0)
        {
            Console.WriteLine(
                "The workflow Release builds Lyra.exe and the image now, and then updates the Pi. Follow it with 'gh run watch'."
            );
        }
        return code;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    private static string Git(string root, string arguments)
    {
        var info = new ProcessStartInfo("git", arguments)
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return output;
    }

    private static int RunTool(string root, string file, string arguments)
    {
        using var process = Process.Start(
            new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = root,
                UseShellExecute = false,
            }
        )!;
        process.WaitForExit();
        return process.ExitCode;
    }
}
