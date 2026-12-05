using Godot;
using Pegasus.Core;
using Pegasus.World;

namespace Pegasus.UI;

/// <summary>
/// "[E] Examine" label that floats over whatever the player's Interactor has focused.
/// Drop it into any scene that has a Player.
/// </summary>
public partial class InteractPrompt : Control
{
    [Export] public Label? VerbLabel { get; set; }

    private const float ScreenMargin = 16f;

    private Interactable? _target;

    public override void _Ready()
    {
        Visible = false;
        var player = GetTree().GetFirstNodeInGroup(Player.Group) as Node;
        var interactor = player?.GetNodeOrNull<Interactor>("Interactor");
        if (interactor != null) interactor.FocusChanged += OnFocusChanged;
    }

    private void OnFocusChanged(Interactable? focused)
    {
        _target = focused;
        if (focused == null) Visible = false; // now, even while a fade has the tree paused
        else if (VerbLabel != null)
        {
            VerbLabel.Text = L10n.Tr(focused.Prompt);
            ResetSize(); // a container only grows by itself: drop the width the longest earlier prompt left
        }
    }

    public override void _Process(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        if (_target == null || !IsInstanceValid(_target) || camera == null || camera.IsPositionBehind(_target.PromptPosition))
        {
            Visible = false;
            return;
        }
        Visible = true;
        // Over the target, but kept inside the screen: a tight camera can leave a target in reach
        // (a wide lantern row, a door at the edge of the view) with its anchor off screen.
        var wanted = camera.UnprojectPosition(_target.PromptPosition) - Size / 2;
        var room = GetViewportRect().Size - Size - new Vector2(ScreenMargin, ScreenMargin);
        Position = new Vector2(
            Mathf.Clamp(wanted.X, ScreenMargin, Mathf.Max(ScreenMargin, room.X)),
            Mathf.Clamp(wanted.Y, ScreenMargin, Mathf.Max(ScreenMargin, room.Y)));
    }
}
