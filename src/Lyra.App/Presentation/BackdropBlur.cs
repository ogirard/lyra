using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Lyra.App.Presentation;

/// <summary>
/// A soft copy of the song behind the controls of "full screen here", like acrylic glass.
/// After each draw of the song canvas, it draws a copy of the same <see cref="State"/> at a
/// tenth of the size into a bitmap. It then shows the part of the bitmap behind itself, scaled
/// up ten times, which makes it soft. This does not depend on what part of the window the renderer
/// draws again. It takes no pointer input.
/// </summary>
public sealed class BackdropBlur : Control
{
    private const double Scale = 0.1;

    public static readonly StyledProperty<PresentationState?> StateProperty =
        AvaloniaProperty.Register<BackdropBlur, PresentationState?>(nameof(State));

    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<BackdropBlur, CornerRadius>(nameof(CornerRadius));

    private SongCanvas? _copy;
    private SongCanvas? _source;
    private RenderTargetBitmap? _bitmap;
    private bool _pending;
    private Point _at;

    public BackdropBlur()
    {
        IsHitTestVisible = false;
        LayoutUpdated += (_, _) => Follow();
    }

    public PresentationState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StateProperty)
        {
            _copy = State is { } state ? SongCanvas.For(state) : null;
            Schedule();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Attach(
            TopLevel.GetTopLevel(this)?.GetVisualDescendants().OfType<SongCanvas>().FirstOrDefault()
        );
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Attach(null);
        _bitmap?.Dispose();
        _bitmap = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void Attach(SongCanvas? source)
    {
        if (_source is not null)
        {
            _source.Drawn -= OnSourceDrawn;
        }
        _source = source;
        if (_source is not null)
        {
            _source.Drawn += OnSourceDrawn;
        }
        Schedule();
    }

    private void OnSourceDrawn(object? sender, EventArgs e) => Schedule();

    private void Schedule()
    {
        if (_pending)
        {
            return;
        }
        _pending = true;
        Dispatcher.UIThread.Post(Redraw, DispatcherPriority.Background);
    }

    private void Redraw()
    {
        _pending = false;
        if (_copy is null || _source is not { Bounds.Width: > 1, Bounds.Height: > 1 } source)
        {
            return;
        }
        var size = source.Bounds.Size;
        _copy.Measure(size);
        _copy.Arrange(new Rect(size));
        var pixels = new PixelSize(
            Math.Max(1, (int)Math.Ceiling(size.Width * Scale)),
            Math.Max(1, (int)Math.Ceiling(size.Height * Scale))
        );
        if (_bitmap is null || _bitmap.PixelSize != pixels)
        {
            _bitmap?.Dispose();
            _bitmap = new RenderTargetBitmap(pixels);
        }
        // The copy draws at a tenth of its size: one bitmap pixel holds ten by ten pixels of the song.
        using (var context = _bitmap.CreateDrawingContext())
        using (context.PushTransform(Matrix.CreateScale(Scale, Scale)))
        {
            _copy.Render(context);
        }
        InvalidateVisual();
    }

    // The bar moves (for example when it grows): show the part of the copy that is now behind it.
    private void Follow()
    {
        if (_source is not null && this.TranslatePoint(default, _source) is { } at && at != _at)
        {
            _at = at;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        if (_bitmap is null || _source is null)
        {
            return;
        }
        var area = new Rect(Bounds.Size);
        // The bitmap holds the song canvas at a tenth of its size.
        var part = new Rect(_at * Scale, Bounds.Size * Scale);
        using (context.PushClip(new RoundedRect(area, CornerRadius)))
        using (
            context.PushRenderOptions(
                new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }
            )
        )
        {
            context.DrawImage(_bitmap, part, area);
        }
    }
}
