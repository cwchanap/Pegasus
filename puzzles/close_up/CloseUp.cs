using System.Collections.Generic;
using System.Linq;
using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.UI;

namespace Pegasus.Puzzles;

/// <summary>
/// Autoload (puzzles/close_up/close_up.tscn): the one close-up layout from the mockup that
/// every puzzle opens in. Title and view dots on top, the puzzle's current view in the
/// middle with arrows to turn, his items along the bottom (pick one, then a hotspot to use
/// it there, or another item to combine) and Warmth, paused, at night. It holds the input
/// lock while open, so night Warmth stops; Esc asks the puzzle to step back, which by
/// default drops any partial progress, and Tab opens the menu for the notebook (ui/menu). Mouse
/// and keyboard both work: arrows move focus, E, Space or Enter press, Esc leaves.
/// </summary>
public partial class CloseUp : CanvasLayer
{
    private static readonly Vector2 SlotSize = new(84, 84);
    private const int MinSlots = 6;

    private static CloseUp? _instance;

    private Puzzle? _puzzle;
    private int _view;
    private string? _using;
    private bool _closeAfter;
    private Control? _lastFocus;
    private readonly Dictionary<Button, string> _slots = new();
    private Node? _scene;
    private Music _worldMusic;

    public static bool IsOpen => _instance?._puzzle != null;

    public static void Open(PackedScene scene) => _instance?.OpenScene(scene);

    public override void _EnterTree() => _instance = this;

    public override void _Ready()
    {
        Visible = false;
        Conversation.Finished += OnConversationFinished;
        GetNode<Button>("%Prev").Pressed += () => Turn(-1);
        GetNode<Button>("%Next").Pressed += () => Turn(1);
    }

    public override void _ExitTree() => Conversation.Finished -= OnConversationFinished;

    // A switch from the menu over a close-up relabels its title, arrows and item line.
    public override void _Notification(int what)
    {
        if (what != NotificationTranslationChanged || _puzzle == null) return;
        ShowView();
        ShowUsing();
    }

    private void OpenScene(PackedScene scene)
    {
        if (_puzzle != null || !InputLock.IsFree) return;
        InputLock.Acquire(nameof(CloseUp));
        _puzzle = scene.Instantiate<Puzzle>();
        _puzzle.Frame = this;
        GetNode<Control>("%Stage").AddChild(_puzzle);
        foreach (var spot in Hotspots())
        {
            spot.Pressed += () => OnHotspot(spot);
            spot.FocusEntered += () => ShowTag(spot);
            spot.FocusExited += HideTag;
        }
        _view = 0;
        _using = null;
        _closeAfter = false;
        _lastFocus = null;
        ShowChrome(true);
        ShowView();
        BuildSlots();
        ShowWarmth();
        Visible = true;
        FocusFirst();
        // A scene change (he wakes up) ends the close-up too.
        _scene = GetTree().CurrentScene;
        _scene.TreeExiting += SceneLeaving;
        _worldMusic = AudioService.Current;
        if (_puzzle.Music != Music.None) AudioService.PlayMusic(_puzzle.Music);
        _puzzle.Opened();
    }

    // The next scene names its own music, so the world's cue isn't put back on the way out.
    private void SceneLeaving() => Close(restoreMusic: false);

    internal void Close() => Close(restoreMusic: true);

    private void Close(bool restoreMusic)
    {
        if (_puzzle == null) return;
        if (_scene != null && IsInstanceValid(_scene)) _scene.TreeExiting -= SceneLeaving;
        _scene = null;
        Visible = false;
        _puzzle.QueueFree();
        _puzzle = null;
        if (restoreMusic) AudioService.PlayMusic(_worldMusic);
        HideTag();
        SetRoomInput(true);
        GetViewport().GuiReleaseFocus();
        Callable.From(() => InputLock.Release(nameof(CloseUp))).CallDeferred();
    }

    public override void _Input(InputEvent e)
    {
        if (_puzzle == null || Conversation.Active) return;
        if (e.IsActionPressed("pause") || e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            _puzzle.StepBack();
        }
    }

    private void OnHotspot(Hotspot spot)
    {
        if (_puzzle == null || Conversation.Active) return;
        _lastFocus = spot;
        _puzzle.Press(spot, _using);
    }

    /// <summary>Play a Yarn node over the close-up; optionally step back once it ends.</summary>
    internal void Say(string node, bool closeAfter = false)
    {
        _closeAfter |= closeAfter;
        if (!Conversation.Start(node))
        {
            if (_closeAfter) Close();
            return;
        }
        HideTag();
        SetRoomInput(false);
        GetViewport().GuiReleaseFocus();
        // The last line of a solved puzzle (or the ending) plays over the painting alone, with no controls left to use.
        if (_closeAfter) ShowChrome(false);
    }

    /// <summary>The title bar, Esc hint, arrows and item bar around the painted view.</summary>
    private void ShowChrome(bool on)
    {
        foreach (var path in new[] { "Frame/Back", "Frame/Notes", "Frame/TitleRow", "Frame/Bottom", "%Prev", "%Next" })
            GetNode<Control>(path).Visible = on;
    }

    /// <summary>
    /// While a line plays the room is out of reach: the blocker stops the mouse and the room's
    /// controls drop out of keyboard focus, so Tab, arrows and Space only reach the dialogue, and the
    /// item bar steps aside (its hint and slot edges showed under the box). A solved puzzle's last
    /// line has no bar at all.
    /// </summary>
    private void SetRoomInput(bool on)
    {
        GetNode<Control>("%Blocker").Visible = !on;
        if (!_closeAfter) GetNode<Control>("Frame/Bottom").Visible = on;
        var focus = on ? Control.FocusBehaviorRecursiveEnum.Inherited : Control.FocusBehaviorRecursiveEnum.Disabled;
        foreach (var name in new[] { "%Stage", "%Prev", "%Next", "%Slots" })
            GetNode<Control>(name).FocusBehaviorRecursive = focus;
    }

    private void OnConversationFinished(string node)
    {
        if (_puzzle == null) return;
        SetRoomInput(true);
        if (_closeAfter)
        {
            // A line that ended the night or the game is fading the scene out; the scene change closes it.
            if (!SceneRouter.Instance.Busy) Close();
            return;
        }
        BuildSlots(); // what he saw may have given him something
        // The last hotspot may be on a wall he has turned away from since.
        if (_lastFocus != null && IsInstanceValid(_lastFocus) && _lastFocus.IsVisibleInTree()) _lastFocus.GrabFocus();
        else FocusFirst();
    }

    private IEnumerable<Hotspot> Hotspots(Node? under = null) =>
        (under ?? _puzzle!).FindChildren("*", "", true, false).OfType<Hotspot>();

    private void ShowView()
    {
        var views = _puzzle!.Views;
        for (var i = 0; i < views.Count; i++) views[i].Visible = i == _view;
        var title = $"{L10n.Tr(_puzzle.Title)} · {ViewName(views[_view])}".ToUpperInvariant();
        GetNode<Label>("%Title").Text = title;
        GetNode<Label>("%Dots").Text = views.Count > 1 ? string.Join(" ", views.Select((_, i) => i == _view ? "●" : "○")) : "";
        var prev = GetNode<Button>("%Prev");
        var next = GetNode<Button>("%Next");
        prev.Visible = next.Visible = views.Count > 1;
        if (views.Count < 2) return;
        prev.Text = "‹\n" + ViewName(views[(_view + views.Count - 1) % views.Count]).ToUpperInvariant().Replace(" ", "\n");
        next.Text = "›\n" + ViewName(views[(_view + 1) % views.Count]).ToUpperInvariant().Replace(" ", "\n");
    }

    /// <summary>A view's name for the title and arrows: its `metadata/title`, else its node name.</summary>
    private static string ViewName(Node view) => L10n.Tr((string)view.GetMeta("title", view.Name.ToString().Capitalize()));

    private void Turn(int step)
    {
        if (_puzzle == null || Conversation.Active) return;
        var count = _puzzle!.Views.Count;
        _view = (_view + step + count) % count;
        ShowView();
        LinkFocus();
        FocusFirst();
    }

    private void FocusFirst()
    {
        var first = Hotspots(_puzzle!.Views[_view]).FirstOrDefault(h => h.IsVisibleInTree());
        if (first != null) first.GrabFocus();
    }

    /// <summary>
    /// The tag goes above the hotspot, else below, right or left: the first place on the stage
    /// that covers no other hotspot and nothing drawn on one (a dial face, a sign's word).
    /// It lives in the centred Frame, so it moves with the stage when the window resizes.
    /// </summary>
    private void ShowTag(Hotspot spot)
    {
        const float gap = 8;
        var tag = GetNode<Label>("%Tag");
        tag.Visible = spot.Label != "";
        if (!tag.Visible) return;
        tag.Text = L10n.Tr(spot.Label);
        tag.ResetSize();
        var size = tag.Size;
        var rect = spot.GetGlobalRect();
        var mid = rect.GetCenter();
        var stage = GetNode<Control>("%Stage").GetGlobalRect();
        var x = Mathf.Clamp(mid.X - size.X / 2, stage.Position.X, stage.End.X - size.X);
        Vector2[] tries =
        [
            new(x, rect.Position.Y - gap - size.Y),
            new(x, rect.End.Y + gap),
            new(rect.End.X + gap, mid.Y - size.Y / 2),
            new(rect.Position.X - gap - size.X, mid.Y - size.Y / 2),
        ];
        var spots = Hotspots(_puzzle!.Views[_view]).Where(h => h.IsVisibleInTree()).ToList();
        var taken = spots.Where(h => h != spot)
            .Concat(spots.SelectMany(h => h.GetChildren().OfType<Control>()).Where(c => c.IsVisibleInTree()))
            .Select(c => c.GetGlobalRect()).ToList();
        var onStage = tries.Select(p => new Rect2(p, size)).Where(r => stage.Encloses(r)).ToList();
        tag.GlobalPosition = onStage.Where(r => !taken.Any(t => r.Intersects(t))).Concat(onStage)
            .Select(r => r.Position).DefaultIfEmpty(tries[0]).First();
    }

    private void HideTag() => GetNode<Label>("%Tag").Visible = false;

    private void BuildSlots()
    {
        var row = GetNode<HBoxContainer>("%Slots");
        foreach (var child in row.GetChildren())
        {
            // Out of the group first, or pressing the new slot below unpresses this one and drops _using.
            if (child is Button slot) slot.ButtonGroup = null;
            row.RemoveChild(child);
            child.QueueFree();
        }
        _slots.Clear();
        if (_using != null && !Game.State.HasItem(_using)) _using = null;
        foreach (var id in Game.State.Items)
        {
            var slot = ItemSlots.Create(ItemSlots.Data(id), SlotSize);
            slot.ToggleMode = true;
            slot.ButtonPressed = id == _using;
            slot.Toggled += on => OnSlot(id, on);
            _slots[slot] = id;
            row.AddChild(slot);
        }
        for (var i = Game.State.Items.Count; i < MinSlots; i++) row.AddChild(ItemSlots.Empty(SlotSize));
        ShowUsing();
        LinkFocus();
    }

    /// <summary>
    /// One item at a time. Picking a second while holding one first offers the pair to the
    /// puzzle to combine; if they don't go together he just switches.
    /// </summary>
    private void OnSlot(string id, bool on)
    {
        if (Conversation.Active)
        {
            foreach (var (slot, slotId) in _slots) slot.SetPressedNoSignal(slotId == _using);
            return;
        }
        if (on && _using != null && _using != id && _puzzle!.Combine(_using, id))
        {
            _using = null; // the slots rebuild once the line ends
            return;
        }
        if (on) _using = id;
        else if (_using == id) _using = null;
        foreach (var (slot, slotId) in _slots) slot.SetPressedNoSignal(slotId == _using);
        ShowUsing();
    }

    /// <summary>Down from any hotspot reaches the items, up from the items returns to the view.</summary>
    private void LinkFocus()
    {
        var slots = GetNode<HBoxContainer>("%Slots").GetChildren().OfType<Button>().ToList();
        var spots = Hotspots(_puzzle!.Views[_view]).ToList();
        if (slots.Count == 0 || spots.Count == 0) return;
        // Only spots with nothing under them go down to the items, so a column (the tablet) still steps down itself.
        foreach (var spot in spots.Where(s => !spots.Any(o => o != s && IsBelow(o, s))))
            spot.FocusNeighborBottom = slots[0].GetPath();
        foreach (var slot in slots) slot.FocusNeighborTop = spots[0].GetPath();
    }

    private static bool IsBelow(Control o, Control s) =>
        o.GlobalPosition.Y > s.GlobalPosition.Y + s.Size.Y / 2
        && o.GlobalPosition.X < s.GlobalPosition.X + s.Size.X && s.GlobalPosition.X < o.GlobalPosition.X + o.Size.X;

    private void ShowUsing()
    {
        GetNode<Label>("%UsingName").Text = _using == null ? L10n.Tr("Nothing") : L10n.Tr(ItemSlots.Data(_using).DisplayName);
        GetNode<Label>("%UsingHint").Text = _using == null ? L10n.Tr("Pick an item, then a hotspot.") : L10n.Tr("Use it on a hotspot or an item.");
    }

    private void ShowWarmth()
    {
        var hud = NightHud.Current;
        GetNode<Control>("%WarmthBox").Visible = hud != null;
        if (hud == null) return;
        var bar = GetNode<ProgressBar>("%Warmth");
        bar.Value = hud.Share;
        bar.ThemeTypeVariation = NightHud.BarStyle(hud.Share);
    }
}
