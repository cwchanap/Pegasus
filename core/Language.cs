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
