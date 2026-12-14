using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>
/// Draws a song as the projector shows it. The same control draws the projector, the live
/// preview and the previews in the editors, so that they always look the same.
/// </summary>
public sealed class SongCanvas : Control
{
    public static readonly StyledProperty<Song?> SongProperty = AvaloniaProperty.Register<
        SongCanvas,
        Song?
    >(nameof(Song));
    public static readonly StyledProperty<Theme?> SongThemeProperty = AvaloniaProperty.Register<
        SongCanvas,
        Theme?
    >(nameof(SongTheme));
    public static readonly StyledProperty<ColorMode> ModeProperty = AvaloniaProperty.Register<
        SongCanvas,
        ColorMode
    >(nameof(Mode), ColorMode.Dark);
    public static readonly StyledProperty<double> OffsetProperty = AvaloniaProperty.Register<
        SongCanvas,
        double
    >(nameof(Offset));
    public static readonly StyledProperty<double> TextOpacityProperty = AvaloniaProperty.Register<
        SongCanvas,
        double
    >(nameof(TextOpacity), 1);
    public static readonly StyledProperty<int?> SplashNumberProperty = AvaloniaProperty.Register<
        SongCanvas,
        int?
    >(nameof(SplashNumber));
    public static readonly StyledProperty<bool> ShowIndicatorProperty = AvaloniaProperty.Register<
        SongCanvas,
        bool
    >(nameof(ShowIndicator));
    public static readonly StyledProperty<int> SlideProperty = AvaloniaProperty.Register<
        SongCanvas,
        int
    >(nameof(Slide));

    static SongCanvas()
    {
        AffectsRender<SongCanvas>(
            SongProperty,
            SongThemeProperty,
            ModeProperty,
            OffsetProperty,
            TextOpacityProperty,
            SplashNumberProperty,
            ShowIndicatorProperty,
            SlideProperty
        );
    }

    public Song? Song
    {
        get => GetValue(SongProperty);
        set => SetValue(SongProperty, value);
    }
    public Theme? SongTheme
    {
        get => GetValue(SongThemeProperty);
        set => SetValue(SongThemeProperty, value);
    }
    public ColorMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }
    public double Offset
    {
        get => GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }
    public double TextOpacity
    {
        get => GetValue(TextOpacityProperty);
        set => SetValue(TextOpacityProperty, value);
    }
    public int? SplashNumber
    {
        get => GetValue(SplashNumberProperty);
        set => SetValue(SplashNumberProperty, value);
    }
    public bool ShowIndicator
    {
        get => GetValue(ShowIndicatorProperty);
        set => SetValue(ShowIndicatorProperty, value);
    }

    /// <summary>The index of the slide of the song to draw.</summary>
    public int Slide
    {
        get => GetValue(SlideProperty);
        set => SetValue(SlideProperty, value);
    }

    /// <summary>A canvas that draws the presentation state: the song, theme, mode and position.</summary>
    public static SongCanvas For(PresentationState state)
    {
        var canvas = new SongCanvas();
        void Bind(AvaloniaProperty property, string path) =>
            canvas.Bind(property, new Binding(path) { Source = state });
        Bind(SongProperty, nameof(PresentationState.Song));
        Bind(SongThemeProperty, nameof(PresentationState.Theme));
        Bind(ModeProperty, nameof(PresentationState.Mode));
        Bind(OffsetProperty, nameof(PresentationState.Offset));
        Bind(TextOpacityProperty, nameof(PresentationState.TextOpacity));
        Bind(SplashNumberProperty, nameof(PresentationState.SplashNumber));
        Bind(SlideProperty, nameof(PresentationState.SlideIndex));
        return canvas;
    }

    /// <summary>After each draw. The glass of "full screen here" draws its copy again after it.</summary>
    public event EventHandler? Drawn;

    public override void Render(DrawingContext context)
    {
        Drawn?.Invoke(this, EventArgs.Empty);
        var bounds = new Rect(Bounds.Size);
        if (bounds.Width < 2 || bounds.Height < 2)
        {
            return;
        }
        var theme = SongTheme ?? BuiltInThemes.Night;
        var colors = theme.Colors(Mode);
        context.FillRectangle(SongLayoutEngine.Brush(colors.Background), bounds);
        DrawBackground(context, bounds, colors);

        var scale = bounds.Height / Lyra.Core.Model.Theme.ReferenceHeight;
        var aspect = bounds.Width / bounds.Height;

        if (SplashNumber is { } number)
        {
            // The number fades with the text, so "blank" hides it too.
            using (context.PushOpacity(Math.Clamp(TextOpacity, 0, 1)))
            using (context.PushTransform(Matrix.CreateScale(scale, scale)))
            {
                var size = 300.0;
                var text = new TextLayout(
                    number.ToString(),
                    new Typeface(
                        SongLayoutEngine.FontOf(theme.FontFamily),
                        FontStyle.Normal,
                        FontWeight.SemiBold
                    ),
                    size,
                    SongLayoutEngine.Brush(colors.Text),
                    TextAlignment.Center,
                    TextWrapping.NoWrap,
                    TextTrimming.None,
                    null,
                    FlowDirection.LeftToRight,
                    double.PositiveInfinity,
                    double.PositiveInfinity,
                    0,
                    0,
                    1,
                    null,
                    null
                );
                var width = Lyra.Core.Model.Theme.ReferenceHeight * aspect;
                text.Draw(
                    context,
                    new Point(
                        (width - text.Width) / 2,
                        (Lyra.Core.Model.Theme.ReferenceHeight - text.Height) / 2
                    )
                );
            }
            return;
        }

        if (Song is not { } song)
        {
            return;
        }

        var layout = SongLayoutEngine.Layout(song, Slide, theme, Mode, aspect);
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        using (context.PushOpacity(Math.Clamp(TextOpacity, 0, 1)))
        {
            if (layout.TitleBand.Height > 0)
            {
                context.FillRectangle(
                    SongLayoutEngine.Brush(colors.TitleBackground),
                    layout.TitleBand
                );
                var x = layout.TextArea.X;
                if (layout.Number is { } n)
                {
                    n.Draw(context, new Point(x, (layout.TitleBand.Height - n.Height) / 2));
                    x += n.Width + theme.TitleFontSize;
                }
                layout.Title?.Draw(
                    context,
                    new Point(x, (layout.TitleBand.Height - layout.Title.Height) / 2)
                );
            }

            using (
                context.PushClip(
                    new Rect(0, layout.TextArea.Y - 8, layout.Width, layout.TextArea.Height + 16)
                )
            )
            {
                var top = layout.TextArea.Y - Offset;
                var accent = SongLayoutEngine.Brush(colors.Accent);
                var bar = theme.RefrainStyle is RefrainStyle.AccentBar or RefrainStyle.BoldAndBar;
                foreach (var line in layout.Lines)
                {
                    var y = top + line.Top;
                    if (y > layout.TextArea.Bottom + 8 || y + line.Height < layout.TextArea.Y - 8)
                    {
                        continue;
                    }
                    if (line.Refrain && bar)
                    {
                        context.FillRectangle(
                            accent,
                            new Rect(
                                layout.TextArea.X,
                                y + line.Height * 0.12,
                                theme.FontSize * 0.09,
                                line.Height * 0.76
                            )
                        );
                    }
                    if (line.Picture is { } picture)
                    {
                        context.DrawImage(
                            picture,
                            new Rect(picture.Size),
                            line.PictureRect.Translate(new Vector(layout.TextArea.X, y))
                        );
                        continue;
                    }
                    line.Layout?.Draw(context, new Point(layout.TextArea.X + line.Left, y));
                }
            }
        }

        if (ShowIndicator && layout.ContentHeight > layout.TextArea.Height)
        {
            var trackTop = layout.TextArea.Y * scale;
            var trackHeight = layout.TextArea.Height * scale;
            var total = layout.ContentHeight + layout.TextArea.Height;
            var thumbHeight = Math.Max(10, trackHeight * layout.TextArea.Height / total);
            var thumbTop =
                trackTop + (trackHeight - thumbHeight) * (Offset / Math.Max(1, layout.MaxOffset));
            var brush = SongLayoutEngine.Brush(colors.Accent);
            context.FillRectangle(
                new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)),
                new Rect(bounds.Width - 5, trackTop, 3, trackHeight)
            );
            context.FillRectangle(brush, new Rect(bounds.Width - 5, thumbTop, 3, thumbHeight));
        }
    }

    private static void DrawBackground(DrawingContext context, Rect bounds, ThemeColors colors)
    {
        if (Pictures.Get(colors.BackgroundImage) is not { } image)
        {
            return;
        }
        var size = image.Size;
        var fill = Math.Max(bounds.Width / size.Width, bounds.Height / size.Height);
        var w = size.Width * fill;
        var h = size.Height * fill;
        using (context.PushOpacity(Math.Clamp(colors.BackgroundImageOpacity, 0, 1)))
        {
            context.DrawImage(
                image,
                new Rect(size),
                new Rect((bounds.Width - w) / 2, (bounds.Height - h) / 2, w, h)
            );
        }
    }
}
