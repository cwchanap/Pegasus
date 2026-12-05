using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Pegasus.Dev;

/// <summary>
/// Dev-only autoload for scripted runs, active in debug builds. User args (after `--`):
///   --shot=out.png        save a screenshot and quit
///   --shot-frames=N       physics frame (60/s) to take it on (default 90)
///   --snap-every=N        also save out_00060.png, out_00120.png ... every N frames until the shot (for picking stills
///                         from a long scripted run)
///   --hold=action@A-B     hold an input action from frame A to frame B (repeatable)
///   --tap=action@A        press an action for one frame at frame A (repeatable)
///   --key=KEY@A           press a physical key (a Godot Key name: D, Escape, Tab, Space) at frame A (repeatable)
///   --state=file.json     start from this game state (same JSON as the save file)
///   --open=res://x.tscn   open this puzzle scene in the close-up on frame 5 (pass a gameplay
///                         scene too: the title's fade holds the input lock then); exits 1 if it can't
///   --click=X,Y@A         left-click at viewport position X,Y on frame A (repeatable)
///   --at=X,Z              put the player at X,Z on frame 2 (skip the walk to a spot; needs a
///                         gameplay scene, exits 1 if there is no player)
///   --at=X,Z@A            the same from frame A, once his hands are free (no conversation, panel or fade)
///   --use=X,Z@A           the same, then press E there; if that opens a panel (an activity's), press
///                         E again to take it. --at and --use run in the order given, each after the last
///                         (repeatable: a route of visits that waits out each conversation)
///   --yarn=Node@A         start the Yarn node as a conversation on frame A (any scene)
///   --lang=ja             show the game in this language (en, ja, zh_Hant) without saving the setting
///   --talk[=F]            advance any conversation by itself (picks the focused, first open choice), until frame F if given
/// Frames count while the tree is paused too (fades, the Tab menu), so a shot can catch them.
/// </summary>
public partial class DevDriver : Node
{
    private string? _shotPath;
    private int _shotFrame = 90;
    private int _snapEvery;
    private int _frame;
    private readonly List<(string Action, int From, int To)> _inputs = new();
    private readonly List<(Vector2 At, int Frame)> _clicks = new();
    private readonly List<(Key Key, int Frame)> _keys = new();
    private string? _puzzle;
    private Vector3? _at;
    // --at@A and --use moves, in order; the next one waits for the last.
    private readonly List<(Vector3 At, int From, bool Use)> _moves = new();
    private int _nextMove;
    private int _movedOn = -1;
    private bool _used;
    private string? _yarn;
    private int _yarnFrame;
    private bool _talk;
    private int _talkUntil = int.MaxValue;
    private readonly List<string> _finished = new(); // the conversations that ended, in order, for a run to assert on

    public override void _Ready()
    {
        SetPhysicsProcess(false);
        ProcessMode = ProcessModeEnum.Always;
        if (!OS.IsDebugBuild()) return;
        Pegasus.Dialogue.Conversation.Finished += node => _finished.Add(node);
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var (key, value) = Split(arg, '=');
            switch (key)
            {
                case "--shot": _shotPath = value; break;
                case "--shot-frames": _shotFrame = int.Parse(value); break;
                case "--lang": Pegasus.Core.Settings.Preview(value); break;
                case "--snap-every": _snapEvery = int.Parse(value); break;
                case "--state":
                    try { Pegasus.Core.Game.Load(Pegasus.Core.SaveData.FromJson(System.IO.File.ReadAllText(value))); }
                    catch (System.Exception e) when (e is System.IO.IOException or System.Text.Json.JsonException)
                    {
                        GD.PushError($"--state: could not load {value}: {e.Message}");
                        GetTree().Quit(1);
                        return;
                    }
                    Pegasus.Core.SaveService.Off = true; // a fixture run never touches the real save
                    break;
                case "--hold":
                {
                    var (action, range) = Split(value, '@');
                    var (from, to) = Split(range, '-');
                    _inputs.Add((action, int.Parse(from), int.Parse(to)));
                    break;
                }
                case "--open": _puzzle = value; break;
                case "--yarn":
                {
                    var (node, at) = Split(value, '@');
                    (_yarn, _yarnFrame) = (node, int.Parse(at));
                    break;
                }
                case "--talk": _talk = true; if (value != "") _talkUntil = int.Parse(value); break;
                case "--at":
                case "--use":
                {
                    var (xz, from) = Split(value, '@');
                    var (x, z) = Split(xz, ',');
                    var at = new Vector3(float.Parse(x), 0, float.Parse(z));
                    if (key == "--at" && from == "") _at = at;
                    else _moves.Add((at, int.Parse(from), key == "--use"));
                    break;
                }
                case "--click":
                {
                    var (xy, at) = Split(value, '@');
                    var (x, y) = Split(xy, ',');
                    _clicks.Add((new Vector2(float.Parse(x), float.Parse(y)), int.Parse(at)));
                    break;
                }
                case "--key":
                {
                    var (name, at) = Split(value, '@');
                    _keys.Add((System.Enum.Parse<Key>(name, true), int.Parse(at)));
                    break;
                }
                case "--tap":
                {
                    var (action, at) = Split(value, '@');
                    _inputs.Add((action, int.Parse(at), int.Parse(at)));
                    break;
                }
            }
        }
        SetPhysicsProcess(_shotPath != null || _inputs.Count > 0 || _keys.Count > 0 || _clicks.Count > 0 || _puzzle != null || _at != null || _moves.Count > 0 || _yarn != null || _talk);
    }

    public override void _PhysicsProcess(double delta)
    {
        _frame++;
        foreach (var (action, from, to) in _inputs)
        {
            if (_frame == from) Press(action, true);
            if (_frame == to + 1) Press(action, false);
        }
        foreach (var (key, frame) in _keys)
            if (_frame == frame || _frame == frame + 1)
                Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = _frame == frame });
        var talk = _talk && _frame < _talkUntil;
        if (talk && Pegasus.Dialogue.Conversation.Active && _frame % 14 == 0) Press("interact", true);
        if (talk && _frame % 14 == 1) Press("interact", false);
        if (_frame == 2 && _at is { } at0)
        {
            if (GetTree().GetFirstNodeInGroup("player") is Node3D p) p.GlobalPosition = at0;
            else
            {
                GD.PushError("--at: no player on frame 2 (pass a gameplay scene)");
                GetTree().Quit(1);
                return;
            }
        }
        Move();
        if (_frame == _yarnFrame && _yarn != null) Pegasus.Dialogue.Conversation.Start(_yarn);
        if (_frame == 5 && _puzzle != null)
        {
            Pegasus.Puzzles.CloseUp.Open(GD.Load<PackedScene>(_puzzle));
            if (!Pegasus.Puzzles.CloseUp.IsOpen)
            {
                GD.PushError($"--open: could not open {_puzzle} on frame 5 (input lock busy; pass a gameplay scene)");
                GetTree().Quit(1);
                return; // or a shot due this frame would quit again with 0
            }
        }
        foreach (var (at, frame) in _clicks)
        {
            if (_frame == frame - 1) Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            if (_frame == frame) Click(at, true);
            if (_frame == frame + 1) Click(at, false);
        }
        if (_shotPath != null && _snapEvery > 0 && _frame % _snapEvery == 0 && _frame < _shotFrame)
            GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath(_shotPath).Replace(".png", $"_{_frame:D5}.png"));
        if (_shotPath == null || _frame < _shotFrame) return;
        var error = GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath(_shotPath));
        if (error != Error.Ok)
        {
            GD.PushError($"Could not save the screenshot to {_shotPath}: {error}");
            GetTree().Quit(1);
            return;
        }
        GD.Print($"Screenshot saved to {_shotPath}");
        if (GetTree().GetFirstNodeInGroup("player") is Node3D player)
            GD.Print($"Player at {player.GlobalPosition}");
        GD.Print($"Scene: {GetTree().CurrentScene?.SceneFilePath}");
        GD.Print($"Input: {(Pegasus.Core.InputLock.IsFree ? "free" : "locked")}");
        foreach (var node in _finished) GD.Print($"Finished: {node}");
        // What each shown label reads, as translated on screen (a scene label's Text stays its English key).
        foreach (var label in GetTree().Root.FindChildren("*", "Label", true, false).OfType<Label>())
            if (label.IsVisibleInTree() && label.Text != "") GD.Print($"Text: {label.Atr(label.Text).ReplaceLineEndings(" ")}");
        GD.Print($"Audio: music={Pegasus.Core.AudioService.Current} ambience={Pegasus.Core.AudioService.CurrentAmbience}");
        GD.Print($"State: {Pegasus.Core.SaveData.ToJson(Pegasus.Core.Game.State).ReplaceLineEndings("")}");
        GetTree().Quit();
    }

    // The next --at@A or --use, once its frame has come, his hands are free and the last move has
    // settled (a story area he was put in has had time to start its conversation); a --use presses E
    // two frames later (the areas see him there by then) and once more 20 frames on if a panel took the lock.
    private void Move()
    {
        var settling = _movedOn >= 0 && _frame - _movedOn <= 23;
        if (!settling && _nextMove < _moves.Count && _frame >= _moves[_nextMove].From && Pegasus.Core.InputLock.IsFree
            && GetTree().GetFirstNodeInGroup("player") is Node3D player)
        {
            var (at, _, use) = _moves[_nextMove++];
            player.GlobalPosition = at;
            (_movedOn, _used) = (_frame, use);
        }
        if (!_used) return;
        var since = _frame - _movedOn;
        if (since is 2 or 3) Press("interact", since == 2);
        var panel = !Pegasus.Dialogue.Conversation.Active && !Pegasus.Core.InputLock.IsFree;
        if (since == 22 && panel) Press("interact", true);
        if (since == 23) Press("interact", false);
    }

    private static void Press(string action, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = pressed ? 1 : 0 });

    private static void Click(Vector2 at, bool pressed) =>
        Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = pressed });

    private static (string, string) Split(string s, char sep)
    {
        var i = s.IndexOf(sep);
        return i < 0 ? (s, "") : (s[..i], s[(i + 1)..]);
    }
}
