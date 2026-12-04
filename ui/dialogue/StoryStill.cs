using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;

namespace Pegasus.UI;

/// <summary>
/// A full-screen painting behind the dialogue box (in ui/dialogue/conversation.tscn, under the box):
/// Yarn's &lt;&lt;still name&gt;&gt; shows <c>content/art/stills/{name}.png</c> (2560×1440), &lt;&lt;clear_still&gt;&gt;
/// takes it away, and so does the end of the conversation. "window" is the title painting, where it
/// lives. A still with no file yet is not shown (a warning in debug builds), the way AudioService
/// skips a cue with no file.
/// </summary>
public partial class StoryStill : TextureRect
{
    private const float FadeSeconds = 0.5f;
    private const string Window = "window";
    private const string TitlePainting = "res://content/art/ui/title.png";

    private static StoryStill? _instance;
    private Tween? _fade;

    /// <summary>Show a still straight away, e.g. in a scene's _Ready so the fade in reveals it.</summary>
    public static void Show(string name) => _instance?.Change(name, instant: true);

    public override void _EnterTree() => _instance = this;

    public override void _Ready()
    {
        Visible = false;
        YarnBindings.StillChanged += OnChanged;
        Conversation.Finished += OnFinished;
    }

    public override void _ExitTree()
    {
        YarnBindings.StillChanged -= OnChanged;
        Conversation.Finished -= OnFinished;
    }

    private void OnChanged(string? name) => Change(name, instant: false);

    private void OnFinished(string _) => Change(null, instant: false);

    private void Change(string? name, bool instant)
    {
        var art = name == null ? null : Find(name);
        _fade?.Kill();
        if (art != null)
        {
            Texture = art; // one still to the next swaps at once
            if (instant) Modulate = Colors.White;
            else
            {
                if (!Visible) Modulate = Colors.Transparent;
                FadeTo(1f);
            }
            Visible = true;
            return;
        }
        if (!Visible) return;
        if (instant) { Visible = false; return; }
        FadeTo(0f);
        _fade!.Finished += () => Visible = false;
    }

    private void FadeTo(float alpha)
    {
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", alpha, FadeSeconds);
    }

    private static Texture2D? Find(string name)
    {
        var path = name == Window ? TitlePainting : $"res://content/art/stills/{name}.png";
        var art = OptionalArt.At(path);
        if (art == null && OS.IsDebugBuild()) GD.PushWarning($"StoryStill: no still yet at {path}");
        return art;
    }
}
