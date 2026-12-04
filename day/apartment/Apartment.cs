using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;
using Pegasus.World;

namespace Pegasus.Day;

/// <summary>His room by day. Bed ends the day once it is evening; the door leads to the city map.
/// The desk is an ActivitySpot (horror film), handled by DayLocation. The first afternoon opens
/// with the intro and two control tips; the first morning after a whiteout without a coat gets
/// one line about winter gear. That line is the only guidance the night ever gives.</summary>
public partial class Apartment : DayLocation
{
    [Export] public Interactable? Bed { get; set; }

    public override void _Ready()
    {
        base._Ready();
        if (Bed != null) Bed.Interacted += OnBed;
        SceneRouter.Instance.WhenIdle(Arrive);
    }

    private void Arrive()
    {
        var s = Game.State;
        if (!s.HasFlag(Flags.IntroSeen))
        {
            s.SetFlag(Flags.IntroSeen);
            Conversation.Start("Home_Intro", () =>
            {
                Toast.Show(L10n.Tr("WASD or the arrow keys to walk"));
                Toast.Show(L10n.Tr("E or Space to look, talk and use"));
                Game.Save(); // nothing else has happened yet, so Continue won't play the intro again
            });
        }
        else if (s.HasFlag(Flags.WhitedOut) && !s.HasFlag(Flags.GearHint) && !s.HasItem(Wardrobe.CoatItem))
        {
            s.SetFlag(Flags.GearHint);
            Conversation.Start("Home_GearHint", () => Game.Save());
        }
    }

    private void OnBed()
    {
        if (Clock.CanSleep(Game.State)) DayCycle.GoToBed();
        else Toast.Show(L10n.Tr("It's too early to sleep."));
    }
}
