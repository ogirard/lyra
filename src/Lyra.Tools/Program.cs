using Lyra.Tools;

var command = args.FirstOrDefault() ?? "help";
return command switch
{
    "tokens" => TokensCommand.Run(),
    "icon" => IconCommand.Run(),
    "screenshot" => ScreenshotCommand.Run(args),
    "release" => ReleaseCommand.Run(args),
    _ => Help(),
};

static int Help()
{
    Console.WriteLine("Lyra dev tools");
    Console.WriteLine("  tokens       Write the Avalonia and CSS files from design/tokens.json");
    Console.WriteLine("  screenshot   Render the app with the sample songs into PNG files");
    Console.WriteLine(
        "  release      Make the GitHub release vX.Y.Z from VERSION (--dry-run to check)"
    );
    Console.WriteLine("  icon         Draw the lyre mark, the app icon and the web icons");
    return 1;
}
