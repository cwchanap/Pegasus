using Godot;
using Pegasus.Core;

namespace Pegasus.UI;

/// <summary>Top-left day header from the HUD mockup: date block, slot pills, place.</summary>
public partial class DayHeader : Control
{
    private string _place = "", _spot = "";

    public string Place { get => _place; set { _place = value; if (IsNodeReady()) Rebuild(); } }
    /// <summary>Sub-place shown after the name, e.g. "Library".</summary>
    public string Spot { get => _spot; set { _spot = value; if (IsNodeReady()) Rebuild(); } }

    public override void _Ready()
    {
        Game.Changed += Rebuild;
        Rebuild();
    }

    public override void _ExitTree() => Game.Changed -= Rebuild;

    public override void _Notification(int what)
    {
        if (what == NotificationTranslationChanged && IsNodeReady()) Rebuild();
    }

    private void Rebuild()
    {
        var s = Game.State;
        var (date, weekday) = Clock.Short(Clock.Date(s));
        GetNode<Label>("%Date").Text = date;
        GetNode<Label>("%Weekday").Text = weekday;
        SetPill(GetNode<RichTextLabel>("%Afternoon"), L10n.Tr("AFTERNOON"), TimeSlot.Afternoon, s.Slot);
        SetPill(GetNode<RichTextLabel>("%Evening"), L10n.Tr("EVENING"), TimeSlot.Evening, s.Slot);
        // Place and spot come in English (a location's name, a scene's Spot) and are translated here.
        GetNode<Label>("%Place").Text = _spot == "" ? L10n.Tr(_place) : $"{L10n.Tr(_place)} · {L10n.Tr(_spot)}";
    }

    private static void SetPill(RichTextLabel pill, string text, TimeSlot slot, TimeSlot now)
    {
        var spent = now > slot;
        pill.Text = spent ? $"[s]{text}[/s]" : text;
        pill.ThemeTypeVariation = now == slot ? "PillNow" : spent ? "PillSpent" : "PillOpen";
    }
}
