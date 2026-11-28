using Godot;

namespace Pegasus.World;

/// <summary>
/// A painting on the south face of its parent box (a CSGBox3D, or a MeshInstance3D with a
/// BoxMesh), the face the camera sees: a building front, a shop or a room's back wall. It
/// fits the face by itself, so resizing the box keeps it in place. Repeat tiles it across
/// (house rows), stretching each tile to fit rather than ending mid-house.
/// </summary>
public partial class PaintedFront : MeshInstance3D
{
    [Export] public Texture2D? Texture { get; set; }
    [Export(PropertyHint.Range, "1,8")] public int Repeat { get; set; } = 1;

    /// <summary>Just in front of the face, so it never flickers against it.</summary>
    private const float Gap = 0.005f;

    public override void _Ready()
    {
        if (Texture == null) return;
        var box = GetParent() switch
        {
            CsgBox3D csg => csg.Size,
            MeshInstance3D { Mesh: BoxMesh mesh } => mesh.Size,
            _ => Vector3.Zero,
        };
        if (box == Vector3.Zero)
        {
            GD.PushWarning($"{GetPath()}: a PaintedFront needs a CSGBox3D or a BoxMesh parent");
            return;
        }
        Mesh = new QuadMesh { Size = new Vector2(box.X, box.Y) };
        Position = new Vector3(0, 0, box.Z / 2 + Gap);
        Rotation = Vector3.Zero;
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = Look.Painting(Texture, new Vector2(Repeat, 1));
    }
}
