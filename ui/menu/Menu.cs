using System.Linq;
using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;
using Pegasus.Puzzles;
using Pegasus.World;

namespace Pegasus.UI;

/// <summary>
/// Autoload (ui/menu/menu.tscn). Two pages. Tab opens the status page, per the menu mockup:
/// status, items and the notebook (ui/notebook). Esc opens the System page (the pause menu):
/// resume, settings, quit to title. In the menu, Esc on the status page goes to System and Esc on
/// System resumes; Tab on System goes back to status and Tab on status closes. It opens only
/// where the player is and only while the input lock is free, so never over a conversation, a
/// panel or a scene fade. The one exception is a close-up, where Tab opens it so the notebook can
/// be read while solving. While open it holds the lock and pauses the tree, so nothing timed
/// (night Warmth) runs.
/// </summary>
public partial class Menu : CanvasLayer
{
    private const int SlotsPerRow = 4;

    private bool _noted;
    private bool _system;
    private Control? _focusBefore; // what had keyboard focus under the menu (a close-up's hotspot), to give it back

    public override void _Ready()
    {
        // A new clue says so once its conversation ends, so the toast doesn't cover the box.
        YarnBindings.ClueNoted += _ => _noted = true;
        Conversation.Finished += _ =>
        {
            if (!_noted) return;
            _noted = false;
            // Two clues in one scene (the photo, the brass plate) are two discoveries, so each says so.
            Toast.ShowEach(L10n.Tr("Notebook updated"));
            AudioService.PlaySfx(Sfx.Notebook);
        };
        GetNode<Button>("%Resume").Pressed += Close;
        GetNode<Button>("%QuitToTitle").Pressed += () =>
        {
            Close();
            SceneRouter.Instance.GoTo(Scenes.Title);
        };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Visible || !InputLock.IsFree || GetTree().GetFirstNodeInGroup("player") == null) return;
        var menu = e.IsActionPressed("menu");
        if (!menu && !e.IsActionPressed("pause")) return;
        GetViewport().SetInputAsHandled();
        Open(system: !menu);
    }

    // _Input, not _UnhandledInput: a focused item slot would otherwise eat Tab as "next focus".
    public override void _Input(InputEvent e)
    {
        if (!Visible)
        {
            // A close-up holds the input lock, so it never reaches _UnhandledInput; Tab also moves focus there.
            if (CloseUp.IsOpen && !Conversation.Active && !SceneRouter.Instance.Busy && e.IsActionPressed("menu"))
            {
                GetViewport().SetInputAsHandled();
                Open(system: false);
            }
            return;
        }
        var tab = e.IsActionPressed("menu");
        var esc = e.IsActionPressed("pause") || e.IsActionPressed("ui_cancel");
        if (!tab && !esc) return;
        GetViewport().SetInputAsHandled();
        if (tab == _system) ShowPage(system: !_system); // Tab on System, Esc on status: switch pages
        else Close();
    }

    private void Open(bool system)
    {
        _focusBefore = GetViewport().GuiGetFocusOwner();
        InputLock.Acquire(nameof(Menu));
        GetTree().Paused = true;
        Rebuild();
        Visible = true;
        AudioService.PlaySfx(Sfx.MenuOpen);
        ShowPage(system);
    }

    // A switch on the System page relabels the code-set text there and on the status page.
    public override void _Notification(int what)
    {
        if (what != NotificationTranslationChanged || !Visible) return;
        Rebuild();
        ShowHints();
    }

    private void ShowPage(bool system)
    {
        _system = system;
        GetNode<Control>("%Columns").Visible = !system;
        GetNode<Control>("%System").Visible = system;
        ShowHints();
        if (system) GetNode<Button>("%Resume").GrabFocus();
        else
        {
            // Empty pockets: start on the notebook so the keys still reach it.
            var first = GetNode<GridContainer>("%Slots").GetChildren().OfType<Button>().FirstOrDefault()
                ?? GetNode<Notebook>("%Notes").FirstCard();
            first?.GrabFocus();
        }
    }

    private void ShowHints()
    {
        var system = _system;
        GetNode<Label>("%TabHint").Text = system ? L10n.Tr("Status") : L10n.Tr("Close");
        GetNode<Label>("%EscHint").Text = system ? L10n.Tr("Resume") : L10n.Tr("Pause and settings");
        GetNode<Label>("%QuitNote").Text = Game.State.Slot == TimeSlot.Night
            ? L10n.Tr("Tonight's progress is lost. You'll start again at 3 AM.")
            : !Game.State.HasItem(Wardrobe.CoatItem) // the coat mission saves after every step, so he returns with the goal where it was
                ? L10n.Tr("You'll start again in your room, with the coat hunt where you left it.")
                : L10n.Tr("Today's progress is lost. You'll start the day again.");
    }

    private void Close()
    {
        Visible = false;
        GetViewport().GuiReleaseFocus();
        if (_focusBefore is { } before && IsInstanceValid(before) && before.IsVisibleInTree()) before.GrabFocus();
        _focusBefore = null;
        GetTree().Paused = false;
        Callable.From(() => InputLock.Release(nameof(Menu))).CallDeferred();
    }

    private void Rebuild()
    {
        var s = Game.State;
        GetNode<Label>("%Title").Text = Clock.Describe(s);
        GetNode<Label>("%Date").Text = Clock.Long(Clock.Date(s));
        GetNode<Label>("%Warmth").Text = Items.MaxWarmth().ToString();
        var why = Warmth.Describe(s, Items.WarmthOf);
        GetNode<Label>("%WarmthWhy").Text = why == "" ? L10n.Tr("No winter gear yet") : why;
        BuildBonds(s);
        BuildItems(s);
        GetNode<Notebook>("%Notes").Rebuild();
    }

    private void BuildBonds(GameState s)
    {
        var list = Clear(GetNode<VBoxContainer>("%Bonds"));
        foreach (var who in Conversation.Instance.Characters.Where(c => c.HasBond))
        {
            var row = new HBoxContainer();
            var names = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            names.AddThemeConstantOverride("separation", 0);
            names.AddChild(new Label { Text = L10n.Tr(who.DisplayName), ThemeTypeVariation = "BodyText" });
            names.AddChild(new Label { Text = L10n.Tr(who.Subtitle), ThemeTypeVariation = "MenuMuted" });
            row.AddChild(names);
            var bond = s.GetBond(who.Id);
            row.AddChild(new Label
            {
                Text = new string('◆', bond) + new string('◇', GameState.MaxBond - bond),
                ThemeTypeVariation = "BondPips",
                VerticalAlignment = VerticalAlignment.Center,
            });
            list.AddChild(row);
        }
    }

    private static readonly Vector2 SlotSize = new(90, 92);

    private void BuildItems(GameState s)
    {
        var grid = Clear(GetNode<GridContainer>("%Slots"));
        var owned = s.Items.Select(ItemSlots.Data).ToList();
        foreach (var item in owned)
        {
            var slot = ItemSlots.Create(item, SlotSize);
            slot.FocusEntered += () => ShowDetail(item);
            grid.AddChild(slot);
        }
        var slots = System.Math.Max(SlotsPerRow * 2, (owned.Count + SlotsPerRow - 1) / SlotsPerRow * SlotsPerRow);
        for (var i = owned.Count; i < slots; i++) grid.AddChild(ItemSlots.Empty(SlotSize));
        ShowDetail(owned.FirstOrDefault());
    }

    private void ShowDetail(ItemData? item)
    {
        GetNode<Label>("%DetailName").Text = item == null ? L10n.Tr("Empty pockets") : L10n.Tr(item.DisplayName);
        GetNode<Label>("%Worn").Visible = item is { Warmth: > 0 };
        GetNode<Label>("%Worn").Text = L10n.Tr("WORN AT NIGHT · WARMTH +{0}", item?.Warmth ?? 0);
        GetNode<Label>("%DetailText").Text = item == null ? L10n.Tr("Things you buy or are given show up here.") : L10n.Tr(item.Description);
    }

    private static T Clear<T>(T container) where T : Node
    {
        foreach (var child in container.GetChildren()) { container.RemoveChild(child); child.QueueFree(); }
        return container;
    }
}
