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
    private static readonly Dictionary<Material, ShaderMaterial> Converted = new();

    public static Shader Toon => _toon ??= GD.Load<Shader>("res://world/look/toon.gdshader");

    /// <summary>The toon shader with a <c>fade_alpha</c> and no depth writes, for scenery that fades out (Cutaway).</summary>
    public static Shader ToonFade => _toonFade ??= GD.Load<Shader>("res://world/look/toon_fade.gdshader");

    /// <summary>The toon shader with back faces drawn, for a model with open surfaces (the cedar's foliage).</summary>
    public static Shader ToonDoubleSided =>
        _toonDoubleSided ??= GD.Load<Shader>("res://world/look/toon_double_sided.gdshader");

    /// <summary>Snow on every toon surface's upward faces, from 0 (summer) to 1 (deep snow).</summary>
    public static void SetSnow(float amount) => RenderingServer.GlobalShaderParameterSet(SnowAmount, amount);

    /// <summary>A toon material showing a painting (a front, a wall) repeated across the surface.</summary>
    public static ShaderMaterial Painting(Texture2D texture, Vector2 repeat)
    {
        var material = new ShaderMaterial { Shader = Toon };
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
