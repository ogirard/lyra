using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Lyra.App.Presentation;

/// <summary>
/// A blurred copy of the song canvas behind the controls of "full screen here", like acrylic
/// glass. It finds the <see cref="SongCanvas"/> of its window and draws the part behind itself.
/// It takes no pointer input.
/// </summary>
public sealed class BackdropBlur : Border
{
    private readonly VisualBrush _brush = new()
    {
        Stretch = Stretch.None,
        AlignmentX = AlignmentX.Left,
        AlignmentY = AlignmentY.Top,
        TileMode = TileMode.None,
    };
    private readonly Border _layer;
    private SongCanvas? _source;

    public BackdropBlur()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        // The layer is larger than the clip, so the blur has no soft edge inside the bar.
        _layer = new Border
        {
            Background = _brush,
            Margin = new Thickness(-40),
            Effect = new BlurEffect { Radius = 36 },
        };
        Child = _layer;
        LayoutUpdated += (_, _) => Align();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _source = TopLevel
            .GetTopLevel(this)
            ?.GetVisualDescendants()
            .OfType<SongCanvas>()
            .FirstOrDefault();
        _brush.Visual = _source;
        if (_source is not null)
        {
            _source.Drawn += OnSourceDrawn;
        }
        Align();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_source is not null)
        {
            _source.Drawn -= OnSourceDrawn;
        }
        _source = null;
        _brush.Visual = null;
        base.OnDetachedFromVisualTree(e);
    }

    // The brush does not see a change of the canvas by itself: draw the blur again after it.
    private void OnSourceDrawn(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(_layer.InvalidateVisual, DispatcherPriority.Render);

    private void Align()
    {
        if (_source is null || _layer.TranslatePoint(default, _source) is not { } at)
        {
            return;
        }
        var rect = new RelativeRect(
            -at.X,
            -at.Y,
            _source.Bounds.Width,
            _source.Bounds.Height,
            RelativeUnit.Absolute
        );
        if (_brush.DestinationRect != rect)
        {
            _brush.DestinationRect = rect;
        }
    }
}
