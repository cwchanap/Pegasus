using System.Collections.Generic;
using Godot;

namespace Pegasus.Core;

/// <summary>
/// The game's languages. <see cref="Use"/> sets Godot's locale (scene text and content/i18n/strings.csv
/// follow it, and Yarn lines through their line IDs), points the pure code's <see cref="L10n"/> at
/// it, and gives the theme a font for that script: Noto Sans JP or TC (content/fonts, SIL OFL), each
/// with the other behind it, so a language name in the other script still shows. English keeps
/// Godot's own font, with both behind it.
/// </summary>
public static class Language
{
    public static readonly (string Code, string Name)[] All = { ("en", "English"), ("ja", "日本語"), ("zh_Hant", "繁體中文") };

    private const string Japanese = "res://content/fonts/NotoSansJP-SemiBold.ttf";
    private const string Chinese = "res://content/fonts/NotoSansTC-SemiBold.ttf";
    private static readonly Dictionary<string, Font> Fonts = new();

    // Godot's own Japanese line breaking is the loose kind, which can start a line with ー or a small kana
    // (マスタ / ーは). The BCP 47 line-break extension asks the text server for the strict kind; a text node
    // takes it as its `language`, and no other language has the problem.
    private const string StrictBreaks = "ja-u-lb-strict";
    private static string _breakLanguage = "";
    private static bool _hooked;

    /// <summary>The first launch's language: Japanese, Traditional Chinese for any Chinese system, else English.</summary>
    public static string FromSystem() => OS.GetLocaleLanguage() switch
    {
        "ja" => "ja",
        "zh" => "zh_Hant",
        _ => "en",
    };

    public static string Name(string code) => System.Array.Find(All, l => l.Code == code).Name ?? code;

    public static void Use(string code)
    {
        L10n.Translate = s => TranslationServer.Translate(s);
        TranslationServer.SetLocale(code);
        ThemeDB.GetProjectTheme().DefaultFont = FontFor(code);
        _breakLanguage = code == "ja" ? StrictBreaks : "";
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        if (!_hooked) { tree.NodeAdded += SetBreaks; _hooked = true; } // text made or loaded later
        SetBreaksIn(tree.Root); // and the text already up
    }

    private static void SetBreaksIn(Node node)
    {
        SetBreaks(node);
        foreach (var child in node.GetChildren()) SetBreaksIn(child);
    }

    private static void SetBreaks(Node node)
    {
        switch (node)
        {
            case Label label: label.Language = _breakLanguage; break;
            case RichTextLabel rich: rich.Language = _breakLanguage; break;
            case Button button: button.Language = _breakLanguage; break;
        }
    }

    private static Font FontFor(string code)
    {
        if (Fonts.TryGetValue(code, out var font)) return font;
        var ja = GD.Load<FontFile>(Japanese);
        var zh = GD.Load<FontFile>(Chinese);
        var variation = code switch
        {
            "ja" => new FontVariation { BaseFont = ja, Fallbacks = [zh] },
            "zh_Hant" => new FontVariation { BaseFont = zh, Fallbacks = [ja] },
            _ => new FontVariation { BaseFont = ThemeDB.FallbackFont, Fallbacks = [ja, zh] },
        };
        return Fonts[code] = variation;
    }
}
