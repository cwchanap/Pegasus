using System.Linq;
using Godot;

namespace Pegasus.World;

/// <summary>
/// Put on an instanced prop model (content/models/props/*.glb): swaps its imported
/// materials for the toon shader, keeping the base colour, and, when Solid, gives it one
/// box collider around the part of the model below head height, so a lamp or a pole blocks
/// only at its post. A prop the player walks through (the torii) turns Solid off and gets
/// its own shapes in the scene.
/// </summary>
public partial class Prop : Node3D
{
    [Export] public bool Solid { get; set; } = true;

    /// <summary>Only this much of the model, from its base, can stop him.</summary>
    private const float HeadHeight = 1.8f;

    public override void _Ready()
    {
        Aabb? bounds = null;
        foreach (var mesh in FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            for (var i = 0; i < mesh.GetSurfaceOverrideMaterialCount(); i++)
                if (mesh.Mesh.SurfaceGetMaterial(i) is { } material)
                    mesh.SetSurfaceOverrideMaterial(i, Look.ToToon(material));
            if (!Solid) continue;
            var toProp = GlobalTransform.AffineInverse() * mesh.GlobalTransform;
            foreach (var vertex in mesh.Mesh.GetFaces())
            {
                var at = toProp * vertex;
                if (at.Y > HeadHeight) continue;
                bounds = bounds is { } b ? b.Expand(at) : new Aabb(at, Vector3.Zero);
            }
        }
        if (bounds is not { } box) return;
        var body = new StaticBody3D { Name = "Collision" };
        body.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = box.Size },
            Position = box.GetCenter(),
        });
        AddChild(body);
    }
}
