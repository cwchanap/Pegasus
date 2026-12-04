using Godot;

namespace Pegasus.World;

/// <summary>
/// Follow camera. Its rotation is fixed per scene (from Distance, Height and
/// Yaw), so movement directions stay steady; only the position follows the target,
/// using the target's interpolated transform so it stays smooth on high-refresh screens.
/// By default it is tilted and follows him everywhere. With <see cref="Side"/> it is the
/// camera of a side-view place: it follows him sideways only, along the strip.
/// </summary>
public partial class FollowCamera : Camera3D
{
    [Export] public Node3D? Target { get; set; }
    [Export] public float Distance { get; set; } = 7f;
    [Export] public float Height { get; set; } = 4f;
    [Export] public float YawDegrees { get; set; } = 0f;
    [Export] public float LookHeight { get; set; } = 1f;
    [Export] public float Smoothing { get; set; } = 8f;
    /// <summary>
    /// A side-view place: follow him along X only, from in front of the walk band, so stepping
    /// toward or away from the camera does not move the picture. Set Height equal to LookHeight
    /// for a level view, in which every painting facing the camera shows undistorted.
    /// </summary>
    [Export] public bool Side { get; set; }
    /// <summary>World Z of the middle of the walk band (the depth the camera frames).</summary>
    [Export] public float SideDepth { get; set; }
    /// <summary>
    /// The camera stops here (X from, X to), so a 16:9 window never shows past the ends of the strip.
    /// A narrower window shows less to the sides, so there it goes on past a stop as far as it
    /// takes to keep him in frame. Equal values: no stop.
    /// </summary>
    [Export] public Vector2 SideLimits { get; set; }

    /// <summary>How near a screen edge he may come (metres at his depth) before the camera goes past a stop.</summary>
    private const float SideMargin = 0.6f;

    private Vector3 Offset => new Vector3(0, Height, Distance).Rotated(Vector3.Up, Mathf.DegToRad(YawDegrees));

    public override void _Ready()
    {
        TopLevel = true;
        // Moved in _Process from the interpolated target, so it must not be interpolated again.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        Target ??= GetTree().GetFirstNodeInGroup(Player.Group) as Node3D;
        if (Target != null) Snap();
    }

    public override void _Process(double delta)
    {
        if (Target == null) return;
        var weight = 1f - Mathf.Exp(-Smoothing * (float)delta);
        GlobalPosition = GlobalPosition.Lerp(TargetPosition(Target.GetGlobalTransformInterpolated().Origin) + Offset, weight);
    }

    /// <summary>
    /// Jump straight to the follow position and set the fixed rotation, e.g. after a scene change or
    /// after he is moved (his interpolated position still shows where he was until the next frame).
    /// </summary>
    public void Snap()
    {
        var target = TargetPosition(Target!.GlobalPosition);
        GlobalPosition = target + Offset;
        LookAt(target + Vector3.Up * LookHeight);
    }

    private Vector3 TargetPosition(Vector3 at)
    {
        if (!Side) return at;
        var x = SideLimits.X < SideLimits.Y ? Mathf.Clamp(at.X, SideLimits.X, SideLimits.Y) : at.X;
        var screen = GetViewport().GetVisibleRect().Size;
        var halfWidth = (SideDepth + Distance - at.Z) * Mathf.Tan(Mathf.DegToRad(Fov / 2)) * screen.X / screen.Y;
        var reach = Mathf.Max(halfWidth - SideMargin, 0f);
        return new Vector3(Mathf.Clamp(x, at.X - reach, at.X + reach), 0, SideDepth);
    }
}
