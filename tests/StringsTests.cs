using System;
using System.IO;
using System.Linq;
using Pegasus.Tools;
using Xunit;

namespace Pegasus.Tests;

/// <summary>
/// The strings table against the game's text: every Yarn line has a line ID, every shown string has
/// a row in every language, no row is left over or changed since it was translated, and translations
/// keep their {0} placeholders and a line's "Name: " speaker, and narration gains no colon Yarn would read as one.
/// </summary>
public class StringsTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "project.godot"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No project.godot above the test output.");
    }

    [Fact]
    public void The_strings_table_matches_the_game()
    {
        Assert.Empty(StringsTable.Check(Root()));
    }

    [Fact]
    public void New_lines_get_the_next_id_in_their_node()
    {
        var lines = new[] { "title: Shrine_Gate", "---", "A gate. #line:Shrine_Gate-2", "-> Go in. #needs:guts>=1", "<<jump Elsewhere>>", "Snow. // falling", "===" }.ToList();
        var taken = StringsTable.YarnLines(lines).Select(l => l.Id).OfType<string>().ToHashSet();
        Assert.Equal(2, StringsTable.TagLines(lines, taken));
        Assert.Equal("-> Go in. #needs:guts>=1 #line:Shrine_Gate-3", lines[3]);
        Assert.Equal("Snow. #line:Shrine_Gate-4 // falling", lines[5]);
        Assert.Equal(new[] { "A gate.", "Go in.", "Snow." }, StringsTable.YarnLines(lines).Select(l => l.Text));
    }

    [Fact]
    public void A_line_id_in_a_comment_does_not_count()
    {
        var lines = new[] { "title: Gate", "---", "Snow. // old #line:Gate-1", "===" }.ToList();
        Assert.Null(StringsTable.YarnLines(lines).Single().Id);
        Assert.Equal(1, StringsTable.TagLines(lines, new()));
    }

    [Fact]
    public void Doubled_braces_are_no_placeholder()
    {
        Assert.Equal(new[] { "{0}" }, StringsTable.Placeholders("Night {0}"));
        Assert.Empty(StringsTable.Placeholders("{{0}}日目の夜"));
    }
}
