using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Lyra.Core.Markup;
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
        var ground = Ground(colors);
        context.FillRectangle(ground, bounds);
        DrawCover(
            context,
            bounds,
            Pictures.Get(colors.BackgroundImage),
            colors.BackgroundImageOpacity
        );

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
        // The background picture of the slide, under a veil of the theme background. It fades with
        // the text, so "blank" shows the plain theme background.
        if (layout.Background is { } slideGround && Pictures.Get(slideGround.Key) is { } cover)
        {
            using (context.PushOpacity(Math.Clamp(TextOpacity, 0, 1)))
            {
                DrawCover(context, bounds, cover, 1);
                using (context.PushOpacity(slideGround.Dim / 100.0))
                {
                    context.FillRectangle(ground, bounds);
                }
            }
        }

        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        using (context.PushOpacity(Math.Clamp(TextOpacity, 0, 1)))
        {
            if (layout.TitleBand.Height > 0)
            {
                context.FillRectangle(
                    SongLayoutEngine.Brush(colors.TitleBackground),
                    layout.TitleBand
                );
                // A thin line in the accent colour closes the band.
                using (context.PushOpacity(0.7))
                {
                    context.FillRectangle(
                        SongLayoutEngine.Brush(colors.Accent),
                        new Rect(0, layout.TitleBand.Height - 3, layout.Width, 3)
                    );
                }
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

            // The text fades out at the top and the bottom edge of the text area.
            var window = new Rect(
                0,
                layout.TextArea.Y - FadeTop,
                layout.Width,
                layout.TextArea.Height + FadeTop + FadeBottom
            );
            using (context.PushClip(window))
            using (context.PushOpacityMask(EdgeFade(window.Height), window))
            {
                var top = layout.TextArea.Y - Offset;
                var accent = SongLayoutEngine.Brush(colors.Accent);
                var bar = theme.RefrainStyle is RefrainStyle.AccentBar or RefrainStyle.BoldAndBar;
                var barWidth = theme.FontSize * 0.09;
                foreach (var block in layout.Blocks)
                {
                    var y = top + block.Top;
                    if (y > window.Bottom || y + block.Height < window.Y)
                    {
                        continue;
                    }
                    var area = new Rect(layout.TextArea.X, y, layout.TextArea.Width, block.Height);
                    var radius = theme.FontSize * 0.22;
                    switch (block.Kind)
                    {
                        case RunStyle.Refrain when bar:
                            var inset = theme.FontSize * theme.LineHeight * 0.14;
                            context.DrawRectangle(
                                accent,
                                null,
                                new RoundedRect(
                                    new Rect(area.X, y + inset, barWidth, block.Height - 2 * inset),
                                    barWidth / 2
                                )
                            );
                            break;
                        case RunStyle.Note:
                            // A soft fill and a thin frame in the accent colour.
                            using (context.PushOpacity(0.16))
                            {
                                context.DrawRectangle(accent, null, new RoundedRect(area, radius));
                            }
                            using (context.PushOpacity(0.45))
                            {
                                context.DrawRectangle(
                                    null,
                                    new Pen(accent, 2),
                                    new RoundedRect(area.Deflate(1), radius)
                                );
                            }
                            break;
                        case RunStyle.Quote:
                            // A soft fill in the text colour and a strong bar at the left.
                            using (context.PushOpacity(0.07))
                            {
                                context.DrawRectangle(
                                    SongLayoutEngine.Brush(colors.Text),
                                    null,
                                    new RoundedRect(area, radius)
                                );
                            }
                            context.DrawRectangle(
                                accent,
                                null,
                                new RoundedRect(
                                    new Rect(area.X, y, barWidth * 1.6, block.Height),
                                    radius,
                                    0,
                                    0,
                                    radius
                                )
                            );
                            break;
                    }
                }
                foreach (var line in layout.Lines)
                {
                    var y = top + line.Top;
                    if (y > window.Bottom || y + line.Height < window.Y)
                    {
                        continue;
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

    // The text is fully visible in the text area. It fades over these reference pixels outside it.
    private const double FadeTop = 40;
    private const double FadeBottom = 30;

    private static IBrush EdgeFade(double height) =>
        new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Colors.Transparent, 0),
                new GradientStop(Colors.Black, FadeTop / height),
                new GradientStop(Colors.Black, 1 - (FadeBottom + 10) / height),
                new GradientStop(Colors.Transparent, 1),
            },
        };

    // The background of a theme: one colour, or a soft gradient from the top to the bottom.
    private static IBrush Ground(ThemeColors colors)
    {
        if (
            !Color.TryParse(colors.Background, out var from)
            || !Color.TryParse(colors.BackgroundEnd, out var to)
        )
        {
            return SongLayoutEngine.Brush(colors.Background);
        }
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(from, 0), new GradientStop(to, 1) },
        };
    }

    // Draws a picture so that it covers the bounds.
    private static void DrawCover(
        DrawingContext context,
        Rect bounds,
        Bitmap? image,
        double opacity
    )
    {
        if (image is null)
        {
            return;
        }
        var size = image.Size;
        var fill = Math.Max(bounds.Width / size.Width, bounds.Height / size.Height);
        var w = size.Width * fill;
        var h = size.Height * fill;
        using (context.PushClip(bounds))
        using (context.PushOpacity(Math.Clamp(opacity, 0, 1)))
        {
            context.DrawImage(
                image,
                new Rect(size),
                new Rect((bounds.Width - w) / 2, (bounds.Height - h) / 2, w, h)
            );
        }
    }
}
