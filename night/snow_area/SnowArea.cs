using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;
using Pegasus.World;

namespace Pegasus.Night;

/// <summary>
/// The snow world at 3 AM. Warmth starts full (Items.MaxWarmth) and drains while he can
/// move; when it runs out he wakes in bed, which costs nothing but the rest of the night.
/// The home door ends the night early. Both go through DayCycle.WakeUp. The first night
/// opens with a few lines of narration and one tip about Warmth.
/// </summary>
public partial class SnowArea : Node3D
{
    private const string LightItem = "flashlight";

    [Export] public Interactable? HomeDoor { get; set; }
    [Export] public NightHud? Hud { get; set; }
    [Export] public Light3D? BikeLight { get; set; }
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
        SceneRouter.Instance.WhenIdle(Arrive);
    }

    public override void _ExitTree() => Look.SetSnow(0);

    private static void Arrive()
    {
        if (Game.State.HasFlag(Flags.NightSeen)) return;
        Game.State.SetFlag(Flags.NightSeen);
        Conversation.Start("Night_First", () => Toast.Show(L10n.Tr("The cold drains Warmth, even standing still")));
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
            Game.State.SetFlag(Flags.WhitedOut);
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
