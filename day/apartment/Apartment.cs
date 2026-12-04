using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;
using Pegasus.World;

namespace Pegasus.Day;

/// <summary>His room by day. Bed ends the day once it is evening; the door leads to the city map.
/// The desk is an ActivitySpot (horror film), handled by DayLocation. The morning after the
/// prologue opens with the coat mission (beat 3 of the intro), which sets the goal line.</summary>
public partial class Apartment : DayLocation
{
    [Export] public Interactable? Bed { get; set; }

    public override void _Ready()
    {
        base._Ready();
        if (Bed != null) Bed.Interacted += OnBed;
        SceneRouter.Instance.WhenIdle(Arrive);
    }

    private static void Arrive()
    {
        // The mission has not started: no coat and no goal yet. It saves once the goal is set.
        var s = Game.State;
        if (Clock.IsFirstDay(s) && s.Goal == "" && !s.HasItem(Wardrobe.CoatItem)) Conversation.Start("Morning_After");
    }

    private void OnBed()
    {
        if (Clock.CanSleep(Game.State)) DayCycle.GoToBed();
        else Toast.Show(L10n.Tr("It's too early to sleep."));
    }
}
