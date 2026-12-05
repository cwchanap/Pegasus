using Godot;
using Pegasus.Core;

namespace Pegasus.UI;

/// <summary>
/// The stats strip: a pip per stat level, then money, on one line at the top right. It is slim so it clears the
/// shop signs, and it stays off the bottom of the screen, where people stand in a side-view place.
/// </summary>
public partial class StatsPanel : PanelContainer
{
    /// <summary>One stat to a line, name left and pips right, then the money: the menu's status column is too narrow for the strip.</summary>
    [Export] public bool Stacked { get; set; }

    public override void _Ready()
    {
        if (Stacked) Stack();
        foreach (var stat in System.Enum.GetValues<Stat>())
        {
            var pips = GetNode<HBoxContainer>($"%{stat}");
            for (var i = 0; i < GameState.MaxStat; i++)
                pips.AddChild(new Panel { CustomMinimumSize = new Vector2(16, 9), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        }
        Game.Changed += Rebuild;
        Rebuild();
    }

    public override void _ExitTree() => Game.Changed -= Rebuild;

    private void Stack()
    {
        GetNode<BoxContainer>("Row").Vertical = true;
        foreach (var gap in new[] { "Gap0", "Gap1", "Gap2", "Rule", "Gap3" }) GetNode<Control>($"Row/{gap}").Visible = false;
        foreach (var stat in System.Enum.GetValues<Stat>()) GetNode<Control>($"Row/{stat}Cell/{stat}Name").SizeFlagsHorizontal = SizeFlags.ExpandFill;
        GetNode<Control>("%Money").SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
    }

    private void Rebuild()
    {
        foreach (var stat in System.Enum.GetValues<Stat>())
        {
            var level = Game.State.GetStat(stat);
            var pips = GetNode<HBoxContainer>($"%{stat}").GetChildren();
            for (var i = 0; i < pips.Count; i++)
                ((Panel)pips[i]).ThemeTypeVariation = i < level ? "PipOn" : "PipOff";
        }
        GetNode<Label>("%Money").Text = Format.Yen(Game.State.Money);
    }
}
