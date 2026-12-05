using System.Collections.Generic;
using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;

namespace Pegasus.UI;

/// <summary>
/// Autoload. One short line of feedback under the HUD header. Lines wait their turn, none
/// starts while a fade or the pause menu is up, and the one showing waits out a fade or the
/// menu, so a toast shown just before either is still seen after it. A line equal to the one
/// showing or waiting is dropped, except from <see cref="ShowEach"/>, which says that
/// something happened again (an activity's gains), so each time is seen.
/// </summary>
public partial class Toast : CanvasLayer
{
    private static Toast? _instance;
    private readonly Queue<string> _waiting = new();
    private Label _label = null!;
    private Tween? _tween;

    public static void Show(string text) => _instance?.Enqueue(text, false);

    /// <summary>Like <see cref="Show"/>, but an equal line already showing or waiting does not drop it.</summary>
    public static void ShowEach(string text) => _instance?.Enqueue(text, true);

    public override void _EnterTree()
    {
        _instance = this;
        Game.SaveFailed += WarnSaveFailed;
        YarnBindings.Toasted += Show;
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always;
        var row = new CenterContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            // Top centre, under the HUD header: at the bottom it covered panel buttons and the dialogue box.
            AnchorLeft = 0, AnchorRight = 1, AnchorTop = 0, AnchorBottom = 0,
            OffsetTop = 120, OffsetBottom = 164,
        };
        _label = new Label { ThemeTypeVariation = "ToastLabel", Modulate = Colors.Transparent };
        row.AddChild(_label);
        AddChild(row);
    }

    public override void _ExitTree()
    {
        Game.SaveFailed -= WarnSaveFailed;
        YarnBindings.Toasted -= Show;
    }

    private static void WarnSaveFailed() => Show(L10n.Tr("Couldn't save. Progress since the last save isn't kept."));

    private void Enqueue(string text, bool each)
    {
        // The same line already showing or waiting adds nothing (mashing E on a shut activity queued one each press).
        if (!each && (_waiting.Contains(text) || (_tween?.IsValid() == true && _label.Text == text))) return;
        GD.Print($"[toast] {text}");
        _waiting.Enqueue(text);
    }

    public override void _Process(double delta)
    {
        // A fade or the pause menu (both pause the tree) holds toasts back. The menu also hides the
        // line on screen (it lives above the menu's layer); a fade covers it by itself.
        var fading = SceneRouter.Instance.Busy;
        var busy = fading || GetTree().Paused;
        _label.Visible = fading || !GetTree().Paused;
        // The line on screen holds still behind a fade or the menu, so it keeps the rest of its time for after.
        if (_tween?.IsValid() == true)
        {
            if (busy) _tween.Pause(); else _tween.Play();
            return;
        }
        if (busy || !_waiting.TryDequeue(out var text)) return;
        _label.Text = text;
        _tween = CreateTween();
        // Drop it once done: playing a finished tween only logs an error.
        _tween.Finished += () => _tween = null;
        _tween.TweenProperty(_label, "modulate:a", 1f, 0.15f);
        _tween.TweenInterval(2.5f);
        _tween.TweenProperty(_label, "modulate:a", 0f, 0.6f);
    }
}
