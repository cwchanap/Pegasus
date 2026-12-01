using Godot;
using Pegasus.Core;

namespace Pegasus.World;

/// <summary>
/// The one player controller for both worlds. Moves on the ground plane relative to
/// the active camera's facing, and tells his <see cref="CharacterSprite"/> (the outfit Wardrobe
/// picks) which way he faces and how far into the walk cycle he is; the sprite does the rest.
/// </summary>
public partial class Player : CharacterBody3D
{
    public const string Group = "player";

    [Export] public float Speed { get; set; } = 4.5f;
    [Export] public float Acceleration { get; set; } = 30f;
    [Export] public CharacterSprite? Sprite { get; set; }
    [Export] public Interactor? Interactor { get; set; }
    [Export] public SpriteSet? Summer { get; set; }
    [Export] public SpriteSet? Coat { get; set; }
    /// <summary>Footstep sound for this ground (floor by day, snow at night).</summary>
    [Export] public Sfx Step { get; set; } = Sfx.StepFloor;
    /// <summary>
    /// Show a faint copy of him through whatever stands between him and the camera (roofs, trees),
    /// for scenes where he can walk behind scenery. See world/player/see_through.gdshader.
    /// </summary>
    [Export] public bool SeeThrough { get; set; }
    [Export] public ShaderMaterial? SeeThroughMaterial { get; set; }

    /// <summary>Each step's pitch drifts up to this much either way, so one file per ground doesn't sound mechanical.</summary>
    private const float StepPitchSpread = 0.08f;
    private float _cycle = WalkCycle.Start;

    private readonly float _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

    public override void _EnterTree() => AddToGroup(Group);

    public override void _Ready()
    {
        if (Interactor != null) Interactor.Interacting += OnInteracting;
        if (Sprite == null) return;
        Sprite.Outfit = Wardrobe.Wears(Game.State) == Outfit.Coat ? Coat : Summer;
        if (SeeThrough) Sprite.UseOverlay(SeeThroughMaterial);
        Sprite.Snap(Facing.Front, left: false);
    }

    /// <summary>He shivers: Warmth is low (the night's cold setting in).</summary>
    public void SetCold(bool cold)
    {
        if (Sprite != null) Sprite.Cold = cold;
    }

    /// <summary>E on something: he turns to face it and gives a small nod.</summary>
    private void OnInteracting(Interactable target)
    {
        if (Sprite == null) return;
        var to = target.GlobalPosition - GlobalPosition;
        var (right, forward) = CameraAxes();
        var onScreen = new Vector2(to.Dot(right), -to.Dot(forward));
        if (onScreen.LengthSquared() > 0.01f) Face(onScreen);
        Sprite.Nod();
    }

    /// <summary>
    /// Show the see-through copy of him whether or not anything solid hides him, e.g. under scenery a
    /// Cutaway has faded (which no longer fills the depth buffer, but still veils him).
    /// </summary>
    public void Reveal(bool on) => SeeThroughMaterial?.SetShaderParameter("always", on ? 1f : 0f);

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        var input = InputLock.IsFree
            ? Input.GetVector("move_left", "move_right", "move_forward", "move_back")
            : Vector2.Zero;

        var direction = CameraRelative(input);
        var target = direction * Speed;
        var velocity = Velocity;
        velocity.X = Mathf.MoveToward(velocity.X, target.X, Acceleration * dt);
        velocity.Z = Mathf.MoveToward(velocity.Z, target.Z, Acceleration * dt);
        velocity.Y = IsOnFloor() ? 0 : velocity.Y - _gravity * dt;
        Velocity = velocity;
        MoveAndSlide();
        Footsteps(dt);
        Animate(input);
    }

    private void Animate(Vector2 input)
    {
        if (Sprite == null) return;
        if (input.LengthSquared() > 0.01f)
        {
            // Face the way he actually goes (sliding along a wall shows the slide), or the way he
            // pushes when he is stuck. On screen, +Y is toward the camera, so it shows his front.
            var (right, forward) = CameraAxes();
            var moved = GetRealVelocity();
            var onScreen = new Vector2(moved.Dot(right), -moved.Dot(forward));
            Face(onScreen.LengthSquared() > 0.25f ? onScreen : input);
        }
        Sprite.Walking = IsWalking;
        Sprite.Cycle = _cycle;
    }

    private void Face(Vector2 onScreen) => Sprite?.Face(Facings.From(onScreen.X, onScreen.Y, out var left), left);

    /// <summary>
    /// Metres per second he actually moved along the ground in the last physics step: not the velocity
    /// asked for, because a wall takes some of it (Velocity after a slide is projected, not measured).
    /// </summary>
    private float GroundSpeed()
    {
        var real = GetRealVelocity();
        return new Vector2(real.X, real.Z).Length();
    }

    private bool IsWalking => IsOnFloor() && GroundSpeed() >= 0.5f;

    /// <summary>
    /// Walking advances the cycle the sprite draws its frame from, and a footstep plays each time it
    /// reaches a contact frame, so the sound lands as the foot does. Standing resets it, so the next
    /// walk starts mid-step and the first footstep comes quickly.
    /// </summary>
    private void Footsteps(float dt)
    {
        if (!IsWalking) { _cycle = WalkCycle.Start; return; }
        _cycle = WalkCycle.Advance(_cycle, GroundSpeed() * dt, out var contacts);
        if (contacts > 0) AudioService.PlaySfx(Step, StepPitchSpread);
    }

    private Vector3 CameraRelative(Vector2 input)
    {
        if (input == Vector2.Zero) return Vector3.Zero;
        var (right, forward) = CameraAxes();
        var dir = right * input.X - forward * input.Y;
        return dir.LengthSquared() > 1 ? dir.Normalized() : dir;
    }

    /// <summary>The active camera's right and forward, flat on the ground.</summary>
    private (Vector3 Right, Vector3 Forward) CameraAxes()
    {
        var basis = GetViewport().GetCamera3D()?.GlobalBasis ?? Basis.Identity;
        return ((basis.X with { Y = 0 }).Normalized(), (-basis.Z with { Y = 0 }).Normalized());
    }
}
