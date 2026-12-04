using System;
using Godot;
using Pegasus.Conditions;
using Pegasus.Core;
using Pegasus.World;
using YarnSpinnerGodot;

namespace Pegasus.Dialogue;

/// <summary>
/// The only way Yarn scripts touch the game. GameState stays the single source of
/// truth: scripts read it with met("...") and change it with commands. Do not keep game
/// facts in Yarn $variables; they are not saved.
///
///   &lt;&lt;if met("guts >= 2 | item:flashlight")&gt;&gt;   branch on any condition
///   &lt;&lt;stat guts 1&gt;&gt;  &lt;&lt;money 500&gt;&gt;  &lt;&lt;money -300&gt;&gt;
///   &lt;&lt;give coat&gt;&gt;  &lt;&lt;take coat&gt;&gt;  &lt;&lt;flag name&gt;&gt; (clue_* writes the notebook)  &lt;&lt;unflag name&gt;&gt;  &lt;&lt;bond aoi 1&gt;&gt;
///   &lt;&lt;buy down_coat&gt;&gt;                         pay the item's price for it (the coat's sale is a conversation)
///   &lt;&lt;goal "Find a winter coat"&gt;&gt;  &lt;&lt;clear_goal&gt;&gt;   the day HUD's goal line (English text; the HUD translates it)
///   &lt;&lt;save&gt;&gt;                                   save now (the intro saves after every beat)
///   &lt;&lt;wake_up "You fell asleep in the cold."&gt;&gt;   end the night (last line of a node)
///   &lt;&lt;end_game "You wake to cicadas."&gt;&gt;         end the slice and go to the end card (last line)
///
/// Two commands only touch the screen, which listens for them (ui/dialogue/StoryStill, ui/Toast):
///   &lt;&lt;still kissa_day_counter&gt;&gt;  &lt;&lt;clear_still&gt;&gt;   a painting behind the dialogue box until cleared or the end
///   &lt;&lt;toast "The evening is yours"&gt;&gt;          one line of feedback
///
/// A choice that needs something is tagged, not wrapped in &lt;&lt;if&gt;&gt;, so it stays visible
/// but locked with its requirement: <c>-&gt; Tell her about the snow #needs:guts&gt;=3</c>.
/// &lt;&lt;if&gt;&gt; on a choice hides it entirely.
/// A line picks the speaker's portrait with a mood tag: <c>Aoi: Don't laugh. #mood:worried</c>
/// (smile or worried; untagged lines are neutral). Tag parsing lives in LineTags.
/// </summary>
public static class YarnBindings
{
    public const string CluePrefix = "clue_";

    /// <summary>Raised when &lt;&lt;flag clue_*&gt;&gt; sets a clue flag for the first time.</summary>
    public static event Action<string>? ClueNoted;

    /// <summary>&lt;&lt;still name&gt;&gt; (a story still's name) and &lt;&lt;clear_still&gt;&gt; (null).</summary>
    public static event Action<string?>? StillChanged;

    /// <summary>&lt;&lt;toast "text"&gt;&gt;.</summary>
    public static event Action<string>? Toasted;

    public static void Register(DialogueRunner runner)
    {
        runner.AddFunction("met", (Func<string, bool>)(text => Condition.Check(text, Game.State)));
        runner.AddCommandHandler("stat", (Action<string, int>)((stat, amount) => Game.State.AddStat(Enum.Parse<Stat>(stat, ignoreCase: true), amount)));
        runner.AddCommandHandler("money", (Action<int>)(amount => Game.State.AddMoney(amount)));
        runner.AddCommandHandler("give", (Action<string>)(item => { Items.Get(item); /* warns if the id has no item data */ Game.State.GiveItem(item); AudioService.PlaySfx(Sfx.ItemGet); }));
        runner.AddCommandHandler("take", (Action<string>)(item => Game.State.TakeItem(item)));
        runner.AddCommandHandler("buy", (Action<string>)(item =>
        {
            if (Items.Get(item) is { } data && Game.State.TryBuy(item, data.Price)) AudioService.PlaySfx(Sfx.ItemGet);
            else GD.PushWarning($"<<buy {item}>>: not bought (no item data, already owned, or not enough money)");
        }));
        runner.AddCommandHandler("flag", (Action<string>)(flag =>
        {
            var noted = flag.StartsWith(CluePrefix) && !Game.State.HasFlag(flag);
            Game.State.SetFlag(flag);
            if (noted) ClueNoted?.Invoke(flag);
        }));
        runner.AddCommandHandler("unflag", (Action<string>)(flag => Game.State.SetFlag(flag, false)));
        runner.AddCommandHandler("bond", (Action<string, int>)((who, amount) => Game.State.AddBond(who, amount)));
        runner.AddCommandHandler("goal", (Action<string>)(text => Game.State.SetGoal(text)));
        runner.AddCommandHandler("clear_goal", (Action)(() => Game.State.SetGoal("")));
        runner.AddCommandHandler("save", (Action)(() => Game.Save()));
        runner.AddCommandHandler("still", (Action<string>)(name => StillChanged?.Invoke(name)));
        runner.AddCommandHandler("clear_still", (Action)(() => StillChanged?.Invoke(null)));
        // A command's quoted text is interface text, keyed by its English in content/i18n/strings.csv
        // (the goal is saved in English and translated where the HUD shows it).
        runner.AddCommandHandler("toast", (Action<string>)(text => Toasted?.Invoke(L10n.Tr(text))));
        runner.AddCommandHandler("wake_up", (Action<string>)(why => DayCycle.WakeUp(L10n.Tr(why))));
        runner.AddCommandHandler("end_game", (Action<string>)(caption => DayCycle.Finish(L10n.Tr(caption))));
    }
}
