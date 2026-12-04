using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;
using Pegasus.World;

namespace Pegasus.Night;

/// <summary>
/// The snow world at 3 AM. Warmth starts full (Items.MaxWarmth) and drains while he can
/// move; when it runs out he wakes in bed, which costs nothing but the rest of the night.
/// The home door ends the night early. Both go through DayCycle.WakeUp.
/// The prologue (the night before Day 1, a new game's start) opens on the window still and
/// the first narration, then the walk, use and Warmth tips; its lane is closed: walking up to it
/// ends the night like a whiteout. Night 1 opens with a few lines of its own.
/// </summary>
public partial class SnowArea : Node3D
{
    private const string LightItem = "flashlight";

    [Export] public Interactable? HomeDoor { get; set; }
    [Export] public NightHud? Hud { get; set; }
    [Export] public Light3D? BikeLight { get; set; }
    /// <summary>The lane to the shrine, closed in the prologue.</summary>
    [Export] public Interactable? Lane { get; set; }
    /// <summary>Where the prologue ends if he reaches the lane: an area over its mouth, wider than the lane's prompt.</summary>
    [Export] public Area3D? LaneMouth { get; set; }
    [Export] public Music Music { get; set; } = Music.Night;
    [Export] public Ambience Ambience { get; set; } = Ambience.SnowWind;
    /// <summary>Snow on the toon surfaces' upward faces and the night grade (see world/look).</summary>
    [Export(PropertyHint.Range, "0,1")] public float SnowAmount { get; set; } = 1f;

    private int _max;
    private float _warmth;
    private bool _over;

    private static bool HasLight => Game.State.HasItem(LightItem);

    public override void _Ready()
    {
        Look.SetSnow(SnowAmount);
        AudioService.PlayMusic(Music);
        AudioService.PlayAmbience(Ambience);
        if (HomeDoor != null) HomeDoor.Interacted += () =>
        {
            AudioService.PlaySfx(Sfx.Door);
            End(null);
        };
        _max = Items.MaxWarmth();
        _warmth = _max;
        if (BikeLight != null) BikeLight.Visible = false;
        Hud?.SetWarmth(_warmth, _max);
        Hud?.SetLight(HasLight ? Items.Name(LightItem) : null, false);
        if (Clock.IsPrologue(Game.State))
        {
            StoryStill.Show("window"); // up before the fade in, so the night opens on the window
            if (Lane != null) Lane.Enabled = false;
            if (LaneMouth != null) LaneMouth.BodyEntered += body =>
            {
                if (body is not Player || _over) return;
                _over = Conversation.Start("Prologue_Lane"); // ends with <<wake_up>>
            };
        }
        SceneRouter.Instance.WhenIdle(Arrive);
    }

    public override void _ExitTree() => Look.SetSnow(0);

    private static void Arrive()
    {
        if (Clock.IsPrologue(Game.State))
            Conversation.Start("Prologue", () =>
            {
                Toast.Show(L10n.Tr("WASD or the arrow keys to walk"));
                Toast.Show(L10n.Tr("E or Space to look, talk and use"));
                Toast.Show(L10n.Tr("The cold drains Warmth, even standing still"));
            });
        else if (Clock.IsFirstDay(Game.State)) Conversation.Start("Night_One");
    }

    public override void _Process(double delta)
    {
        if (_over || !InputLock.IsFree) return;
        var before = _warmth;
        _warmth = Mathf.Max(0, _warmth - Warmth.DrainPerSecond * (float)delta);
        if (before >= _max * Warmth.LowShare && _warmth < _max * Warmth.LowShare)
        {
            AudioService.PlaySfx(Sfx.WarmthLow);
            Hud?.WarnLow();
            (GetTree().GetFirstNodeInGroup(Player.Group) as Player)?.SetCold(true);
        }
        Hud?.SetWarmth(_warmth, _max);
        if (_warmth <= 0)
        {
            AudioService.PlaySfx(Sfx.Whiteout);
            End(L10n.Tr("Too cold. Everything goes white."));
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("light") || !HasLight || BikeLight == null || !InputLock.IsFree) return;
        GetViewport().SetInputAsHandled();
        BikeLight.Visible = !BikeLight.Visible;
        AudioService.PlaySfx(Sfx.LightToggle);
        Hud?.SetLight(Items.Name(LightItem), BikeLight.Visible);
    }

    private void End(string? why)
    {
        _over = true;
        DayCycle.WakeUp(why);
    }
}
