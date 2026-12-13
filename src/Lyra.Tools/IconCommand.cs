using SkiaSharp;

namespace Lyra.Tools;

/// <summary>Draws the lyre mark and writes the app icon and the PNG files for app and web.</summary>
public static class IconCommand
{
    private static readonly SKColor Accent = SKColor.Parse("#1F7A6C");
    private static readonly SKColor Paper = SKColor.Parse("#F7F4EE");

    public static int Run()
    {
        var root = Repo.Root;
        var assets = Path.Combine(root, "src", "Lyra.App", "Assets");
        var web = Path.Combine(root, "src", "Lyra.Web", "wwwroot", "img");
        Directory.CreateDirectory(assets);
        Directory.CreateDirectory(web);

        File.WriteAllBytes(Path.Combine(assets, "lyra-mark.png"), Png(Mark(256, Accent, null)));
        File.WriteAllBytes(Path.Combine(web, "lyra-mark.png"), Png(Mark(256, Accent, null)));
        File.WriteAllBytes(Path.Combine(web, "lyra-icon-512.png"), Png(Mark(512, Paper, Accent)));
        File.WriteAllBytes(
            Path.Combine(web, "apple-touch-icon.png"),
            Png(Mark(180, Paper, Accent))
        );
        File.WriteAllText(Path.Combine(web, "lyra-mark.svg"), Svg());

        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
        var ico = Ico(sizes.Select(s => (s, Png(Mark(s, Paper, Accent)))).ToList());
        File.WriteAllBytes(Path.Combine(assets, "lyra.ico"), ico);
        File.WriteAllBytes(
            Path.Combine(web, "favicon.ico"),
            Ico(new[] { 16, 32, 48 }.Select(s => (s, Png(Mark(s, Paper, Accent)))).ToList())
        );
        Console.WriteLine("Wrote the lyre mark, the app icon and the web icons.");
        return 0;
    }

    /// <summary>The lyre in a 256 unit box. A background colour draws a rounded square behind it.</summary>
    private static SKBitmap Mark(int size, SKColor ink, SKColor? background)
    {
        var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(size / 256f);
        if (background is { } bg)
        {
            using var fill = new SKPaint { Color = bg, IsAntialias = true };
            canvas.DrawRoundRect(new SKRect(8, 8, 248, 248), 56, 56, fill);
            canvas.Translate(128, 128);
            canvas.Scale(0.78f);
            canvas.Translate(-128, -128);
        }
        // Thicker lines at small sizes keep the mark readable.
        var boost =
            size <= 24 ? 1.5f
            : size <= 48 ? 1.2f
            : 1f;
        using var frame = Stroke(ink, 13 * boost);
        using var strings = Stroke(ink, 4.5f * boost);
        using var body = new SKPaint
        {
            Color = ink,
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
        };

        using var arms = new SKPath();
        arms.MoveTo(100, 200);
        arms.CubicTo(58, 168, 46, 112, 70, 76);
        arms.CubicTo(80, 60, 72, 42, 54, 36);
        arms.MoveTo(156, 200);
        arms.CubicTo(198, 168, 210, 112, 186, 76);
        arms.CubicTo(176, 60, 184, 42, 202, 36);
        canvas.DrawPath(arms, frame);

        using var yoke = new SKPath();
        yoke.MoveTo(64, 84);
        yoke.QuadTo(128, 66, 192, 84);
        canvas.DrawPath(yoke, frame);

        canvas.DrawRoundRect(new SKRect(84, 192, 172, 220), 12, 12, body);

        foreach (var x in new[] { 104f, 116f, 128f, 140f, 152f })
        {
            var top = 76 + MathF.Pow((x - 128) / 64, 2) * 8;
            canvas.DrawLine(x, top + 4, x, 194, strings);
        }
        return bitmap;
    }

    private static SKPaint Stroke(SKColor color, float width) =>
        new()
        {
            Color = color,
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = width,
            StrokeCap = SKStrokeCap.Round,
            StrokeJoin = SKStrokeJoin.Round,
        };

    private static byte[] Png(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        bitmap.Dispose();
        return data.ToArray();
    }

    private static byte[] Ico(IReadOnlyList<(int Size, byte[] Png)> images)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write((short)0);
        w.Write((short)1);
        w.Write((short)images.Count);
        var offset = 6 + 16 * images.Count;
        foreach (var (size, png) in images)
        {
            w.Write((byte)(size >= 256 ? 0 : size));
            w.Write((byte)(size >= 256 ? 0 : size));
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((short)1);
            w.Write((short)32);
            w.Write(png.Length);
            w.Write(offset);
            offset += png.Length;
        }
        foreach (var (_, png) in images)
        {
            w.Write(png);
        }
        return ms.ToArray();
    }

    private static string Svg() => """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round">
          <path d="M100 200C58 168 46 112 70 76C80 60 72 42 54 36M156 200C198 168 210 112 186 76C176 60 184 42 202 36" stroke-width="13"/>
          <path d="M64 84Q128 66 192 84" stroke-width="13"/>
          <rect x="84" y="192" width="88" height="28" rx="12" fill="currentColor" stroke="none"/>
          <path d="M104 82.5V194M116 81.3V194M128 80V194M140 81.3V194M152 82.5V194" stroke-width="4.5"/>
        </svg>

        """;
}
