using CommunityToolkit.Mvvm.ComponentModel;
using Lyra.App.Services;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>The read view of one song in the middle zone.</summary>
public sealed partial class SongDetailViewModel(AppHost host, Song song) : ObservableObject
{
    public Song Song { get; } = song;
    public string Title => Song.Title;
    public int Number => Song.Number;
    public string Remark => Song.Remark;
    public bool HasRemark => Song.Remark.Length > 0;
    public IReadOnlyList<TagItem> Tags => Song.Tags.Select(t => new TagItem(t)).ToList();
    public bool HasTags => Song.Tags.Count > 0;
    public SongDocument Document { get; } = SongDocument.Parse(song.Text);
    public IReadOnlyList<string> Anchors => Document.Anchors.Select(a => a.Name).ToList();
    public bool HasAnchors => Document.Anchors.Count > 0;
    public string ThemeName =>
        Song.ThemeId is null
            ? Loc.F("detail.theme.default", host.Store.DefaultTheme.Name)
            : host.Store.ThemeFor(Song).Name;
}
