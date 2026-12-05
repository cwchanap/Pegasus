using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;

namespace Pegasus.Day;

/// <summary>Doing an activity: play its Yarn scene if it has one, then pass the time.</summary>
public static class Activities
{
    public static void Do(ActivityData activity)
    {
        var node = activity.SceneFor(Game.State);
        // A story scene is a beat of the intro, and the intro saves after every beat.
        var save = activity.IsStory(Game.State);
        if (node == "") PassTime(activity, save);
        // No scene, no slot spent: a missed milestone scene must stay replayable.
        else if (!Conversation.Start(node, () => PassTime(activity, save))) Toast.Show(L10n.Tr("Not now"));
    }

    /// <summary>Fade out with the outcome line, spend the slot and apply the gains, then toast them.</summary>
    private static void PassTime(ActivityData activity, bool save) => SceneRouter.Instance.Interlude(L10n.Tr(activity.Outcome), () =>
    {
        var s = Game.State;
        var gained = activity.Describe(s);
        Clock.SpendSlot(s);
        activity.Gains.Apply(s);
        if (save) Game.Save();
        AudioService.PlaySfx(Sfx.ActivityDone);
        // Two quick sessions give the same line twice; each is feedback for its own slot.
        Toast.ShowEach(gained);
    });
}
