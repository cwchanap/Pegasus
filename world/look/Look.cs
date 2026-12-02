using System.Collections.Generic;
using Godot;

namespace Pegasus.World;

/// <summary>
/// The anime look's shared pieces: the toon shader every 3D surface uses and the global
/// snow amount (0 by day, 1 at night) that turns its upward faces to snow.
/// </summary>
public static class Look
{
    public const string SnowAmount = "snow_amount";

    /// <summary>How much of a painting shows as painted whatever the scene's light.</summary>
    private const float PaintingSelfLit = 0.5f;

    private static Shader? _toon;
    private static Shader? _toonDoubleSided;
    private static Shader? _toonFade;
    private static Shader? _toonCutOut;
    private static readonly Dictionary<Material, ShaderMaterial> Converted = new();

    public static Shader Toon => _toon ??= GD.Load<Shader>("res://world/look/toon.gdshader");

    /// <summary>The toon shader with a <c>fade_alpha</c> and no depth writes, for scenery that fades out (Cutaway).</summary>
    public static Shader ToonFade => _toonFade ??= GD.Load<Shader>("res://world/look/toon_fade.gdshader");

    /// <summary>The toon shader with back faces drawn, for a model with open surfaces (the cedar's foliage).</summary>
    public static Shader ToonDoubleSided =>
        _toonDoubleSided ??= GD.Load<Shader>("res://world/look/toon_double_sided.gdshader");

    /// <summary>The toon shader that cuts away a painting's see-through pixels (PaintedLayer).</summary>
    public static Shader ToonCutOut => _toonCutOut ??= GD.Load<Shader>("res://world/look/toon_cutout.gdshader");

    /// <summary>Snow on every toon surface's upward faces, from 0 (summer) to 1 (deep snow).</summary>
    public static void SetSnow(float amount) => RenderingServer.GlobalShaderParameterSet(SnowAmount, amount);

    private static readonly Color DuskSun = new(1f, 0.56f, 0.34f);
    private static readonly Color DuskShade = new(0.72f, 0.58f, 0.80f);
    private static readonly Color DuskSky = new(1f, 0.70f, 0.58f);

    /// <summary>
    /// Warm a day place toward dusk: the key light goes orange, the shade band and the sky purple
    /// and pink. <paramref name="amount"/> runs from 0 (the afternoon as built) to 1 (late evening).
    /// Each call blends from the colours the scene was built with (kept as metadata on first touch),
    /// so it can be called again when the slot moves on. The slot only moves forward, so 0 does nothing.
    /// Edits its lights, its environment (a copy, so the scene's shared resource stays as built) and its sky backdrop.
    /// </summary>
    public static void SetDusk(Node scene, float amount)
    {
        if (amount <= 0f) return;
        foreach (var node in scene.FindChildren("*", "", true, false))
        {
            switch (node)
            {
                case DirectionalLight3D sun:
                    sun.LightColor = Built(sun, "dusk_light", sun.LightColor).Lerp(DuskSun, amount);
                    break;
                case WorldEnvironment { Environment: { } shared } world:
                    var env = world.HasMeta("dusk_ambient") ? shared : (Godot.Environment)shared.Duplicate();
                    env.AmbientLightColor = Built(world, "dusk_ambient", env.AmbientLightColor).Lerp(DuskShade, amount);
                    env.BackgroundColor = Built(world, "dusk_sky", env.BackgroundColor).Lerp(DuskSky, amount);
                    world.Environment = env;
                    break;
                case Backdrop sky:
                    sky.SetTint(Colors.White.Lerp(DuskSky, amount));
                    break;
            }
        }
    }

    /// <summary>The colour a node was built with: stored the first time, then read back.</summary>
    private static Color Built(Node node, string key, Color current)
    {
        if (!node.HasMeta(key)) node.SetMeta(key, current);
        return node.GetMeta(key).AsColor();
    }

    /// <summary>
    /// A toon material showing a painting (a front, a wall) repeated across the surface.
    /// <paramref name="cutOut"/> cuts away its see-through pixels (a roof line, a foreground piece).
    /// </summary>
    public static ShaderMaterial Painting(Texture2D texture, Vector2 repeat, bool cutOut = false)
    {
        var material = new ShaderMaterial { Shader = cutOut ? ToonCutOut : Toon };
        material.SetShaderParameter("albedo_texture", texture);
        material.SetShaderParameter("use_texture", true);
        material.SetShaderParameter("uv_scale", repeat);
        // The snow fronts are painted with their snow and in the night palette already.
        material.SetShaderParameter("snow_cover", 0f);
        material.SetShaderParameter("night_grade", 0f);
        material.SetShaderParameter("self_lit", PaintingSelfLit);
        return material;
    }

    /// <summary>
    /// The toon version of an imported material (a Tripo prop's base colour), made once and
    /// shared. A double-sided import stays double-sided.
    /// </summary>
    public static ShaderMaterial ToToon(Material source)
    {
        if (Converted.TryGetValue(source, out var done)) return done;
        var doubleSided = source is BaseMaterial3D { CullMode: BaseMaterial3D.CullModeEnum.Disabled };
        var material = new ShaderMaterial { Shader = doubleSided ? ToonDoubleSided : Toon };
        if (source is BaseMaterial3D standard)
        {
            material.SetShaderParameter("albedo", standard.AlbedoColor);
            if (standard.AlbedoTexture != null)
            {
                material.SetShaderParameter("albedo_texture", standard.AlbedoTexture);
                material.SetShaderParameter("use_texture", true);
            }
        }
        Converted[source] = material;
        return material;
    }
}
