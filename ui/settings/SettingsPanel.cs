using Godot;
using Pegasus.Core;

namespace Pegasus.UI;

/// <summary>Volumes, the language and fullscreen, shared by the title screen and the menu's System page.
/// Each row is named for its audio bus. Changes apply at once (core/Settings) and are written
/// when a drag ends or the panel is hidden or freed.</summary>
public partial class SettingsPanel : VBoxContainer
{
    public Control First => GetNode<Control>($"{Settings.Buses[0]}/Slider");

    public override void _Ready()
    {
        foreach (var bus in Settings.Buses)
        {
            var slider = GetNode<HSlider>($"{bus}/Slider");
            var label = GetNode<Label>($"{bus}/Label");
            slider.ValueChanged += value => Settings.SetVolume(bus, (float)value);
            slider.DragEnded += _ => Settings.Save();
            // A slider's own focus mark is faint; light up its row's name instead.
            slider.FocusEntered += () => label.ThemeTypeVariation = "BodyTextOn";
            slider.FocusExited += () => label.ThemeTypeVariation = "BodyText";
        }
        // The language row: left and right (or a press) step through the languages, each named in its own script.
        var picker = GetNode<Button>("%Picker");
        var pickerLabel = GetNode<Label>("Language/Label");
        picker.Pressed += () => StepLanguage(1);
        picker.GuiInput += e =>
        {
            var step = e.IsActionPressed("ui_left") ? -1 : e.IsActionPressed("ui_right") ? 1 : 0;
            if (step == 0) return;
            picker.AcceptEvent();
            StepLanguage(step);
        };
        picker.FocusEntered += () => pickerLabel.ThemeTypeVariation = "BodyTextOn";
        picker.FocusExited += () => pickerLabel.ThemeTypeVariation = "BodyText";
        var fullscreen = GetNode<Button>("%Fullscreen");
        fullscreen.Toggled += on =>
        {
            Settings.SetFullscreen(on);
            ShowFullscreen(fullscreen);
        };
        Refresh();
    }

    // The menu's panel lives in an autoload, so it reads the settings again each time it shows
    // (the title screen's panel may have changed them since), and writes them when it hides.
    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && IsNodeReady())
        {
            if (IsVisibleInTree()) Refresh(); else Settings.Save();
        }
        else if (what == NotificationExitTree) Settings.Save();
    }

    private void StepLanguage(int step)
    {
        var all = Language.All;
        var at = System.Array.FindIndex(all, l => l.Code == Settings.Language);
        Settings.SetLanguage(all[(at + step + all.Length) % all.Length].Code);
        Refresh(); // scene text follows the switch by itself; this panel's own code-set text does not
    }

    private void Refresh()
    {
        GetNode<Label>("%Name").Text = Language.Name(Settings.Language);
        foreach (var bus in Settings.Buses)
            GetNode<HSlider>($"{bus}/Slider").SetValueNoSignal(Settings.Volume(bus));
        var fullscreen = GetNode<Button>("%Fullscreen");
        fullscreen.SetPressedNoSignal(Settings.Fullscreen);
        ShowFullscreen(fullscreen);
    }

    private static void ShowFullscreen(Button button) =>
        button.Text = button.ButtonPressed ? L10n.Tr("Fullscreen: On") : L10n.Tr("Fullscreen: Off");
}
