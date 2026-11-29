using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Pegasus.Core;

/// <summary>Music cues. File: content/audio/music/{snake_case}.ogg. Every track must loop seamlessly.</summary>
public enum Music
{
    /// <summary>No music; for a puzzle, keep the world's.</summary>
    None,
    /// <summary>Title screen and end card. About 1 to 2 min.</summary>
    Title,
    /// <summary>Osaka by day: apartment, city map, places. About 2 min.</summary>
    Day,
    /// <summary>The snow world at 3 AM. About 2 min.</summary>
    Night,
    /// <summary>Kissa Mori, the locked room. Tension. About 1 to 2 min.</summary>
    LockedRoom,
}

/// <summary>Ambience loops, under the music. File: content/audio/ambience/{snake_case}.ogg. Always looped, stereo, about 20 to 30 s.</summary>
public enum Ambience
{
    /// <summary>No ambience: the apartment, the city map, the title and the end card.</summary>
    None,
    /// <summary>Cicadas, faint street and a far-off train. Outdoor day places: university, shrine, arcade.</summary>
    SummerDay,
    /// <summary>Soft cold wind over deep snow. The snow area, its close-ups and Kissa Mori.</summary>
    SnowWind,
}

/// <summary>Sound cues. File: content/audio/sfx/{snake_case}.ogg. One-shots, under 2 s unless noted.</summary>
public enum Sfx
{
    /// <summary>Any button pressed (menus, choices, hotspots).</summary>
    UiClick,
    /// <summary>The Tab menu opens.</summary>
    MenuOpen,
    /// <summary>A door: leaving a place by day, the home door at night.</summary>
    Door,
    /// <summary>One footstep indoors or on pavement (played every ~0.35 s while walking).</summary>
    StepFloor,
    /// <summary>One footstep in deep snow.</summary>
    StepSnow,
    /// <summary>He gets or buys an item.</summary>
    ItemGet,
    /// <summary>A puzzle is solved.</summary>
    PuzzleSolved,
    /// <summary>A new notebook entry (pencil scratch).</summary>
    Notebook,
    /// <summary>Warmth drops below a quarter.</summary>
    WarmthLow,
    /// <summary>Warmth runs out and everything goes white. About 2 s.</summary>
    Whiteout,
    /// <summary>A Kissa Mori stove dial turns one notch.</summary>
    DialTurn,
    /// <summary>The stove lock opens.</summary>
    LockOpen,
    /// <summary>A shrine lantern is lit.</summary>
    LanternLit,
    /// <summary>The stove fire lights, which ends the game. The loudest cue; it stands in for PuzzleSolved there. 2 to 3 s.</summary>
    FireLit,
    /// <summary>The bike light turns on or off (F).</summary>
    LightToggle,
    /// <summary>An activity finishes and its result shows. Clearly unlike ItemGet.</summary>
    ActivityDone,
}

/// <summary>
/// Autoload. Plays music and ambience (both looping, crossfaded; music on the Music bus, ambience
/// on the SFX bus, so the sound-effects slider sets it) and one-shot sounds on the SFX bus.
/// Cues are the enums above; a cue whose file doesn't exist yet is skipped (with a warning in debug
/// builds), so the game runs silent until the sound tickets land. Levels live in the files: there
/// is no per-cue volume. Loads <see cref="Settings"/> first, since they set the bus volumes.
/// </summary>
public partial class AudioService : Node
{
    private const float FadeSeconds = 1.5f;

    private static AudioService? _instance;
    private static readonly HashSet<string> Missing = new();

    private Layer _music = null!, _ambience = null!;
    private Ambience _ambienceNow;

    /// <summary>The music playing now (or that would be, if its file is missing).</summary>
    public static Music Current { get; private set; }

    /// <summary>The ambience playing now (or that would be, if its file is missing).</summary>
    public static Ambience CurrentAmbience => _instance?._ambienceNow ?? Ambience.None;

    public override void _EnterTree()
    {
        _instance = this;
        ProcessMode = ProcessModeEnum.Always;
        Settings.Load();
        _music = new Layer(this, "Music");
        _ambience = new Layer(this, "SFX");
        // Every button clicks, wherever it is built.
        GetTree().NodeAdded += node =>
        {
            if (node is BaseButton button) button.Pressed += () => PlaySfx(Sfx.UiClick);
        };
    }

    /// <summary>Crossfade to <paramref name="music"/>. The same cue again does nothing.</summary>
    public static void PlayMusic(Music music)
    {
        if (_instance == null || music == Current) return;
        Current = music;
        _instance._music.Crossfade(music == Music.None ? null : Load("music", music.ToString()));
    }

    /// <summary>Crossfade to <paramref name="ambience"/> (None fades it out). The same cue again does nothing.</summary>
    public static void PlayAmbience(Ambience ambience)
    {
        if (_instance == null || ambience == _instance._ambienceNow) return;
        _instance._ambienceNow = ambience;
        _instance._ambience.Crossfade(ambience == Ambience.None ? null : Load("ambience", ambience.ToString()));
    }

    /// <summary>Play a one-shot. <paramref name="pitchSpread"/> shifts its pitch by a random amount up to that much either way (0.08 is eight percent), so a repeated sound doesn't repeat exactly.</summary>
    public static void PlaySfx(Sfx sfx, float pitchSpread = 0)
    {
        if (_instance == null || Load("sfx", sfx.ToString()) is not { } stream) return;
        var player = new AudioStreamPlayer { Stream = stream, Bus = "SFX", PitchScale = 1 + (float)GD.RandRange(-pitchSpread, pitchSpread) };
        _instance.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }

    /// <summary>One looping layer: two players, so a new loop fades in as the old one fades out.</summary>
    private sealed class Layer
    {
        private readonly Node _owner;
        private AudioStreamPlayer _a, _b;
        private Tween? _fade;

        public Layer(Node owner, string bus)
        {
            _owner = owner;
            _a = new AudioStreamPlayer { Bus = bus };
            _b = new AudioStreamPlayer { Bus = bus };
            owner.AddChild(_a);
            owner.AddChild(_b);
        }

        public void Crossfade(AudioStream? stream)
        {
            _fade?.Kill();
            (_a, _b) = (_b, _a); // _a is now the incoming player, _b the outgoing one
            var incoming = _a;
            var outgoing = _b;
            var outFrom = Mathf.DbToLinear(outgoing.VolumeDb);
            var inFrom = 0f;
            if (stream != null && incoming.Playing && incoming.Stream == stream)
            {
                // Back to the loop that was still fading out: keep it playing from where it is.
                // (Assigning the stream would stop it and restart the loop.)
                inFrom = Mathf.DbToLinear(incoming.VolumeDb);
            }
            else
            {
                incoming.Stream = stream;
                incoming.VolumeDb = Mathf.LinearToDb(0);
                if (stream != null) incoming.Play();
            }
            // Fade in linear volume; a tween over decibels stays near silent for most of the fade.
            _fade = _owner.CreateTween();
            _fade.TweenMethod(Callable.From<float>(t =>
            {
                incoming.VolumeDb = Mathf.LinearToDb(Mathf.Lerp(inFrom, 1f, t));
                outgoing.VolumeDb = Mathf.LinearToDb(outFrom * (1 - t));
            }), 0f, 1f, FadeSeconds);
            _fade.TweenCallback(Callable.From(outgoing.Stop));
        }
    }

    private static AudioStream? Load(string folder, string cue)
    {
        var path = $"res://content/audio/{folder}/{Snake(cue)}.ogg";
        if (!ResourceLoader.Exists(path))
        {
            if (OS.IsDebugBuild() && Missing.Add(path)) GD.PushWarning($"AudioService: no file yet at {path}");
            return null;
        }
        var stream = GD.Load<AudioStream>(path);
        if (folder != "sfx" && stream is AudioStreamOggVorbis ogg) ogg.Loop = true; // music and ambience always loop
        return stream;
    }

    private static string Snake(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
