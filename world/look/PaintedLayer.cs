using Godot;

namespace Pegasus.World;

/// <summary>
/// A painting standing by itself in a side-view place, facing the camera: the roof line over
/// a row of shops, a far skyline, a foreground piece. The node is its bottom centre; one
/// painting is <see cref="Width"/> metres wide and keeps its shape, and <see cref="Repeat"/>
/// lays that many side by side. Its see-through pixels are cut away, so it has its own outline.
/// A building front on a box is a <see cref="PaintedFront"/> instead.
/// </summary>
public partial class PaintedLayer : MeshInstance3D
{
    [Export] public Texture2D? Texture { get; set; }
    [Export] public float Width { get; set; } = 4f;
    [Export(PropertyHint.Range, "1,16")] public int Repeat { get; set; } = 1;
    /// <summary>Multiplies the painting: a foreground piece is darker, a far one paler.</summary>
    [Export] public Color Tint { get; set; } = Colors.White;

    public override void _Ready()
    {
        if (Texture == null) return;
        var height = Width * Texture.GetHeight() / Texture.GetWidth();
        Mesh = new QuadMesh
        {
            Size = new Vector2(Width * Repeat, height),
            CenterOffset = new Vector3(0, height / 2, 0),
        };
        CastShadow = ShadowCastingSetting.Off;
        var material = Look.Painting(Texture, new Vector2(Repeat, 1), cutOut: true);
        material.SetShaderParameter("albedo", Tint);
        MaterialOverride = material;
    }
}
