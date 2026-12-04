using Godot;
using Pegasus.Core;

namespace Pegasus.UI;

/// <summary>
/// The goal line under the day header (GameState.Goal, set from Yarn with &lt;&lt;goal "..."&gt;&gt;),
/// hidden while there is none. A new goal gets a "New" tag for a few seconds of free play, so
/// one set during a conversation is still flagged once it ends. The text is the saved English,
/// which the label translates when shown.
/// </summary>
public partial class GoalLine : HBoxContainer
{
    private const float NewSeconds = 5f;

    private string _shown = "";
    private float _newLeft;

    public override void _Ready()
    {
        _shown = Game.State.Goal;
        Game.Changed += OnChanged;
        Refresh();
    }

    public override void _ExitTree() => Game.Changed -= OnChanged;

    private void OnChanged()
    {
        if (Game.State.Goal == _shown) return;
        _shown = Game.State.Goal;
        _newLeft = _shown == "" ? 0 : NewSeconds;
        Refresh();
    }

    private void Refresh()
    {
        Visible = _shown != "";
        GetNode<Label>("%Text").Text = _shown;
        GetNode<Control>("%New").Visible = _newLeft > 0;
    }

    public override void _Process(double delta)
    {
        if (_newLeft <= 0 || !InputLock.IsFree) return;
        _newLeft -= (float)delta;
        if (_newLeft <= 0) GetNode<Control>("%New").Visible = false;
    }
}
