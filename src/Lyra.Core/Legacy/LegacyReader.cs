using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Lyra.Core.Legacy;

/// <summary>
/// Reads lyrasongs.xml, lyrastyles.xml and lists.xml of Lyra 2. Accepts the inline DTD and never
/// loads external entities. Reads UTF-8, and falls back to Windows-1252 when a file is not UTF-8.
/// </summary>
public static class LegacyReader
{
    public const string SongsFile = "lyrasongs.xml";
    public const string StylesFile = "lyrastyles.xml";
    public const string ListsFile = "lists.xml";

    public static LegacyData Read(string folder)
    {
        var songsPath = Path.Combine(folder, SongsFile);
        if (!File.Exists(songsPath))
        {
            throw new FileNotFoundException($"The folder has no {SongsFile}.", songsPath);
        }
        var songsDoc = Load(songsPath);
        var stylesPath = Path.Combine(folder, StylesFile);
        var listsPath = Path.Combine(folder, ListsFile);

        return new LegacyData(
            ReadSongs(songsDoc),
            ReadTranslations(songsDoc),
            File.Exists(stylesPath) ? ReadStyles(Load(stylesPath)) : [],
            File.Exists(listsPath) ? ReadLists(Load(listsPath)) : []
        );
    }

    internal static XDocument Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        string text;
        try
        {
            text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Latin1.GetString(bytes);
        }
        text = text.TrimStart('﻿');

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            XmlResolver = null,
            IgnoreWhitespace = false,
        };
        using var stringReader = new StringReader(text);
        using var reader = XmlReader.Create(stringReader, settings);
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    private static string Value(XElement? e) => e?.Value ?? "";

    private static string Attr(XElement e, string name) => e.Attribute(name)?.Value ?? "";

    private static List<LegacySong> ReadSongs(XDocument doc) =>
        doc.Root?.Element("Songs")
            ?.Elements("Song")
            .Select(s => new LegacySong(
                Attr(s, "id"),
                Value(s.Element("Number")).Trim(),
                Value(s.Element("Title")).Trim(),
                Value(s.Element("Text")),
                Attr(s, "zus").Trim(),
                Attr(s, "style").Trim(),
                Attr(s, "trans")
                    .Split(
                        ',',
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                    ),
                s.Element("Background") is not null || s.Element("FontColor") is not null
            ))
            .ToList()
        ?? [];

    private static List<LegacyTranslation> ReadTranslations(XDocument doc)
    {
        // Lyra 2 gives new ids t0001, t0002, ... in read order and ignores the ids in the file.
        // The trans attributes of the songs hold the ids of the file, so this reader keeps both.
        var result = new List<LegacyTranslation>();
        foreach (var t in doc.Root?.Element("Translations")?.Elements("Translation") ?? [])
        {
            result.Add(
                new LegacyTranslation(
                    Attr(t, "id"),
                    Attr(t, "lang").Trim(),
                    Attr(t, "unform").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    Value(t.Element("Title")).Trim(),
                    Value(t.Element("Text"))
                )
            );
        }
        return result;
    }

    private static List<LegacyStyle> ReadStyles(XDocument doc)
    {
        var result = new List<LegacyStyle>();
        foreach (var s in doc.Root?.Element("Styles")?.Elements("Style") ?? [])
        {
            var fg = s.Element("Foreground");
            var bg = s.Element("Background");
            var image = bg?.Element("image");
            var title = s.Element("Title");
            result.Add(
                new LegacyStyle(
                    Attr(s, "id"),
                    Attr(s, "name"),
                    Attr(s, "isdefault").Equals("yes", StringComparison.OrdinalIgnoreCase),
                    Value(fg?.Element("color")).Trim(),
                    Value(fg?.Element("font")).Trim(),
                    Number(fg?.Element("fontsize")),
                    Value(bg?.Element("color")).Trim(),
                    Value(image?.Element("uri")).Trim(),
                    (int)Number(image?.Element("transparency")),
                    title?.Attribute("mode")?.Value ?? "None",
                    Value(title?.Element("Foreground")?.Element("color")).Trim(),
                    Value(title?.Element("Background")?.Element("color")).Trim(),
                    Value(title?.Element("Foreground")?.Element("font")).Trim(),
                    Number(title?.Element("Foreground")?.Element("fontsize"))
                )
            );
        }
        return result;
    }

    private static double Number(XElement? e) =>
        double.TryParse(
            Value(e).Trim(),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var v
        )
            ? v
            : 0;

    private static List<LegacyList> ReadLists(XDocument doc) =>
        doc.Root?.Elements("List")
            .Select(l => new LegacyList(
                Value(l.Element("Title")).Trim(),
                Value(l.Element("Author")).Trim(),
                Value(l.Element("Date")).Trim(),
                Value(l.Element("Songs"))
                    .Split(
                        ',',
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                    )
            ))
            .ToList()
        ?? [];
}
