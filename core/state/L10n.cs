using System;
using System.Globalization;

namespace Pegasus.Core;

/// <summary>
/// Translation for code. Every string the game shows from code goes through <see cref="Tr(string)"/>
/// (a template with numbered placeholders, "Day {0} · {1}", so a language can reorder them), and
/// `dotnet run --project tools/strings` finds those literals for content/i18n/strings.csv.
/// This class is pure C#: the game points <see cref="Translate"/> at Godot's TranslationServer at
/// boot, and the tests keep the pass-through, so they read English.
/// </summary>
public static class L10n
{
    public static Func<string, string> Translate { get; set; } = s => s;

    /// <summary>The text in the current language; the English itself when it has no translation.</summary>
    public static string Tr(string english) => english == "" ? "" : Translate(english);

    /// <summary>A template in the current language, with its {0}, {1}... filled in.</summary>
    public static string Tr(string template, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, Tr(template), args);

    /// <summary>Marks English that is kept as it is and translated where it is shown (a default
    /// prompt, a place name handed to the HUD), so the strings table still lists it.</summary>
    public static string Key(string english) => english;
}
