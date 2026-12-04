using System.Collections.Generic;
using System.Linq;
using Godot;
using Pegasus.Core;

namespace Pegasus.World;

/// <summary>
/// Area3D on the player. Tracks interactables in range, focuses the nearest one,
/// and triggers it on the "interact" action.
/// </summary>
public partial class Interactor : Area3D
{
    [Signal] public delegate void FocusChangedEventHandler(Interactable? focused);

    /// <summary>E on this one, just before it acts (the player turns to face it).</summary>
    [Signal] public delegate void InteractingEventHandler(Interactable target);

    public Interactable? Focused { get; private set; }

    private readonly List<Interactable> _inRange = new();

    public override void _Ready()
    {
        AreaEntered += area => { if (area is Interactable i) _inRange.Add(i); };
        AreaExited += area => { if (area is Interactable i) _inRange.Remove(i); };
    }

    public override void _PhysicsProcess(double delta)
    {
        var nearest = InputLock.IsFree
            ? _inRange
                .Where(i => IsInstanceValid(i) && i.Enabled)
                .OrderBy(i => i.GlobalPosition.DistanceSquaredTo(GlobalPosition))
                .FirstOrDefault()
            : null;
        if (nearest == Focused) return;
        Focused = nearest;
        EmitSignal(SignalName.FocusChanged, Focused!);
    }

    /// <summary>Forget what was in reach, after he is moved: the areas around him report in on the next physics step.</summary>
    public void Clear()
    {
        _inRange.Clear();
        if (Focused == null) return;
        Focused = null;
        EmitSignal(SignalName.FocusChanged, Focused!);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("interact") || !InputLock.IsFree) return;
        // Focus is picked per physics frame, so check it again: an interaction may have
        // turned its target off or freed it before the next frame.
        if (Focused is not { } target || !IsInstanceValid(target) || !target.Enabled || !_inRange.Contains(target)) return;
        GetViewport().SetInputAsHandled();
        EmitSignal(SignalName.Interacting, target);
        target.Interact();
    }
}
