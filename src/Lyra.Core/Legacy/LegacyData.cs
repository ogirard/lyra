namespace Lyra.Core.Legacy;

/// <summary>The raw content of the three Lyra 2 files.</summary>
public sealed record LegacyData(
    IReadOnlyList<LegacySong> Songs,
    IReadOnlyList<LegacyTranslation> Translations,
    IReadOnlyList<LegacyStyle> Styles,
    IReadOnlyList<LegacyList> Lists
);

public sealed record LegacySong(
    string Id,
    string NumberText,
    string Title,
    string Text,
    string Remark,
    string StyleId,
    IReadOnlyList<string> TranslationIds,
    bool HasOldChildren
);

public sealed record LegacyTranslation(
    string Id,
    string Language,
    bool Unformatted,
    string Title,
    string Text
);

public sealed record LegacyStyle(
    string Id,
    string Name,
    bool IsDefault,
    string TextColor,
    string Font,
    double FontSize,
    string BackgroundColor,
    string ImageUri,
    int ImageTransparency,
    string TitleMode,
    string TitleColor,
    string TitleBackground,
    string TitleFont,
    double TitleFontSize
);

public sealed record LegacyList(
    string Title,
    string Author,
    string Date,
    IReadOnlyList<string> SongIds
);
