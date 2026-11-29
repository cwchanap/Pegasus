using Godot;

namespace Pegasus.World;

/// <summary>
/// The sky painting on a large plane far to the north of an outdoor scene, facing the
/// camera. The node sits at the plane's bottom centre; the painting repeats left to right
/// every TileWidth metres and keeps its 4:1 shape, so its height is TileWidth / 4. Unlit
/// and unfogged, so it shows as painted.
/// </summary>
public partial class Backdrop : MeshInstance3D
{
    [Export] public Texture2D? Sky { get; set; }
    [Export] public float Width { get; set; } = 200;
    [Export] public float TileWidth { get; set; } = 48;

    public override void _Ready()
    {
        if (Sky == null) return;
        var tile = new Vector2(TileWidth, TileWidth * Sky.GetHeight() / Sky.GetWidth());
        Mesh = new QuadMesh
        {
            Size = new Vector2(Width, tile.Y),
            CenterOffset = new Vector3(0, tile.Y / 2, 0),
        };
        CastShadow = ShadowCastingSetting.Off;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/look/backdrop.gdshader") };
        material.SetShaderParameter("sky", Sky);
        material.SetShaderParameter("tiles", Width / TileWidth);
        MaterialOverride = material;
    }

    /// <summary>Multiply the painting by a colour (white shows it as painted).</summary>
    public void SetTint(Color tint) => (MaterialOverride as ShaderMaterial)?.SetShaderParameter("tint", tint);
}
