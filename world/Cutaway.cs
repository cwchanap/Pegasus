using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace Pegasus.World;

/// <summary>
/// An area where tall scenery would hide him from the follow camera (under a bridge, say):
/// while the player is inside, the listed meshes turn see-through. Visual only, so collision stays.
/// Each mesh needs a toon ShaderMaterial (its MaterialOverride, or a CSG shape's Material); the fade
/// swaps in a copy of it on the toon_fade shader. GeometryInstance3D.Transparency is not used: a
/// faded mesh still writes depth, so he would be cut out of the picture behind it.
/// </summary>
public partial class Cutaway : Area3D
{
    private const float Seconds = 0.2f;

    [Export] public Array<GeometryInstance3D> Fade { get; set; } = new();
    /// <summary>How see-through the meshes get while he is inside: 0 leaves them solid, 1 hides them.</summary>
    [Export(PropertyHint.Range, "0,1")] public float Transparency { get; set; } = 0.8f;

    private readonly List<(GeometryInstance3D Mesh, Material? Solid, GeometryInstance3D.ShadowCastingSetting Shadow, ShaderMaterial Faded)> _meshes = new();
    private float _opacity = 1f;
    private Tween? _tween;

    public override void _Ready()
    {
        foreach (var mesh in Fade)
        {
            var solid = mesh.MaterialOverride;
            if ((solid ?? mesh.Get("material").As<Material>()) is not ShaderMaterial toon)
            {
                GD.PushWarning($"Cutaway: {mesh.Name} has no toon material to fade");
                continue;
            }
            var faded = (ShaderMaterial)toon.Duplicate();
            faded.Shader = Look.ToonFade;
            _meshes.Add((mesh, solid, mesh.CastShadow, faded));
        }
        BodyEntered += body => { if (body is Player player) { player.Reveal(true); To(1f - Transparency); } };
        BodyExited += body => { if (body is Player player) { player.Reveal(false); To(1f); } };
    }

    /// <summary>Fade the meshes to this opacity; at 1 they go back to their own solid material.</summary>
    private void To(float opacity)
    {
        if (opacity < 1f)
            foreach (var (mesh, _, _, faded) in _meshes)
            {
                mesh.MaterialOverride = faded;
                mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; // a cut-away bridge leaves no shadow on him
            }
        _tween?.Kill();
        _tween = CreateTween();
        _tween.TweenMethod(Callable.From<float>(Apply), _opacity, opacity, Seconds);
        if (opacity >= 1f) _tween.TweenCallback(Callable.From(Restore));
    }

    private void Apply(float opacity)
    {
        _opacity = opacity;
        foreach (var (_, _, _, faded) in _meshes) faded.SetShaderParameter("fade_alpha", opacity);
    }

    private void Restore()
    {
        foreach (var (mesh, solid, shadow, _) in _meshes)
        {
            mesh.MaterialOverride = solid;
            mesh.CastShadow = shadow;
        }
    }
}
