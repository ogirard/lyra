using SkiaSharp;

namespace Lyra.Tools;

/// <summary>
/// Makes the app icon and the PNG files for app and web from the logo pictures in design/logo.
/// The light logo (deep teal) is for light surfaces, the dark logo (light teal) for dark ones.
/// </summary>
public static class IconCommand
{
    private static readonly SKColor Paper = SKColor.Parse("#F7F4EE");

    public static int Run()
    {
        var root = Repo.Root;
        var assets = Path.Combine(root, "src", "Lyra.App", "Assets");
        var web = Path.Combine(root, "src", "Lyra.Web", "wwwroot", "img");
        Directory.CreateDirectory(assets);
        Directory.CreateDirectory(web);
        using var light = Trim(
            SKBitmap.Decode(Path.Combine(root, "design", "logo", "lyra-logo-light.png"))
        );
        using var dark = Trim(
            SKBitmap.Decode(Path.Combine(root, "design", "logo", "lyra-logo-dark.png"))
        );

        File.WriteAllBytes(Path.Combine(assets, "lyra-mark.png"), Png(Mark(256, light, null)));
        File.WriteAllBytes(Path.Combine(assets, "lyra-mark-dark.png"), Png(Mark(256, dark, null)));
        File.WriteAllBytes(Path.Combine(web, "lyra-mark.png"), Png(Mark(128, light, null)));
        File.WriteAllBytes(Path.Combine(web, "lyra-mark-dark.png"), Png(Mark(128, dark, null)));
        File.WriteAllBytes(Path.Combine(web, "lyra-icon-512.png"), Png(Mark(512, light, Paper)));
        File.WriteAllBytes(Path.Combine(web, "apple-touch-icon.png"), Png(Mark(180, light, Paper)));

        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
        var ico = Ico(sizes.Select(s => (s, Png(Mark(s, light, Paper)))).ToList());
        File.WriteAllBytes(Path.Combine(assets, "lyra.ico"), ico);
        File.WriteAllBytes(
            Path.Combine(web, "favicon.ico"),
            Ico(new[] { 16, 32, 48 }.Select(s => (s, Png(Mark(s, light, Paper)))).ToList())
        );
        Console.WriteLine("Wrote the app icon and the logo files for app and web.");
        return 0;
    }

    /// <summary>Cuts the empty, transparent edge of a logo picture.</summary>
    private static SKBitmap Trim(SKBitmap source)
    {
        int left = source.Width,
            top = source.Height,
            right = -1,
            bottom = -1;
        for (var y = 0; y < source.Height; y++)
        {
            for (var x = 0; x < source.Width; x++)
            {
                if (source.GetPixel(x, y).Alpha > 16)
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
        }
        if (right < 0)
        {
            return source;
        }
        var result = new SKBitmap(right - left + 1, bottom - top + 1);
        source.ExtractSubset(result, new SKRectI(left, top, right + 1, bottom + 1));
        var copy = result.Copy();
        source.Dispose();
        return copy;
    }

    /// <summary>
    /// The logo, centred in a square of the given size. A background colour draws a rounded
    /// square behind it, as for the Windows icon.
    /// </summary>
    private static SKBitmap Mark(int size, SKBitmap logo, SKColor? background)
    {
        var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        var box = (float)size;
        if (background is { } bg)
        {
            using var fill = new SKPaint { Color = bg, IsAntialias = true };
            var inset = size / 32f;
            canvas.DrawRoundRect(
                new SKRect(inset, inset, size - inset, size - inset),
                size * 0.22f,
                size * 0.22f,
                fill
            );
            // Small icons need a larger logo to stay readable.
            box = size * (size <= 32 ? 0.86f : 0.74f);
        }
        var scale = box / Math.Max(logo.Width, logo.Height);
        var w = logo.Width * scale;
        var h = logo.Height * scale;
        var dest = SKRect.Create((size - w) / 2, (size - h) / 2, w, h);
        using var image = SKImage.FromBitmap(logo);
        canvas.DrawImage(image, dest, new SKSamplingOptions(SKCubicResampler.Mitchell));
        return bitmap;
    }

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
}
