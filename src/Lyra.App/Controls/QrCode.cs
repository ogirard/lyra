using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using QRCoder;

namespace Lyra.App.Controls;

/// <summary>
/// Draws a QR code for <see cref="Text"/>. The modules use <see cref="Foreground"/> on
/// <see cref="Background"/>. A scanner needs dark modules on a light ground.
/// </summary>
public sealed class QrCode : Control
{
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<
        QrCode,
        string?
    >(nameof(Text));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<
        QrCode,
        IBrush?
    >(nameof(Foreground));

    public static readonly StyledProperty<IBrush?> BackgroundProperty = AvaloniaProperty.Register<
        QrCode,
        IBrush?
    >(nameof(Background));

    private bool[][] _modules = [];

    static QrCode()
    {
        AffectsRender<QrCode>(TextProperty, ForegroundProperty, BackgroundProperty);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty)
        {
            _modules = Encode(Text);
        }
    }

    /// <summary>The modules of the code, with the quiet zone. Empty for an empty text.</summary>
    public static bool[][] Encode(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return data
            .ModuleMatrix.Select(row =>
                Enumerable.Range(0, row.Length).Select(i => row[i]).ToArray()
            )
            .ToArray();
    }

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (_modules.Length == 0 || size <= 0)
        {
            return;
        }
        if (Background is { } ground)
        {
            context.FillRectangle(ground, new Rect(0, 0, size, size));
        }
        if (Foreground is not { } ink)
        {
            return;
        }
        // Whole pixels for each module keep the edges sharp.
        var count = _modules.Length;
        var module = Math.Max(1, Math.Floor(size / count));
        var start = Math.Floor((size - module * count) / 2);
        for (var y = 0; y < count; y++)
        {
            for (var x = 0; x < count; x++)
            {
                if (_modules[y][x])
                {
                    context.FillRectangle(
                        ink,
                        new Rect(start + x * module, start + y * module, module, module)
                    );
                }
            }
        }
    }
}
