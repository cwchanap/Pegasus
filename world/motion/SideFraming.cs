using System;

namespace Pegasus.World;

/// <summary>
/// Where a side-view camera sits along the strip (its X), as plain numbers so tests/ can walk it.
/// It aims at him held between the stops, but never so far from him that he comes nearer a screen
/// edge than <see cref="Margin"/>; the smoothed follow keeps that too, so he stays in frame while walking.
/// </summary>
public static class SideFraming
{
    /// <summary>How near a screen edge he may come (metres at his depth).</summary>
    public const float Margin = 0.6f;

    /// <summary>Half the screen width in metres, <paramref name="depth"/> metres in front of the camera.</summary>
    public static float HalfWidth(float depth, float fovDegrees, float aspect) =>
        depth * MathF.Tan(fovDegrees * MathF.PI / 360f) * aspect;

    /// <summary>How far the camera may sit from him, sideways, with him still <see cref="Margin"/> inside the screen.</summary>
    public static float Reach(float halfWidth) => MathF.Max(halfWidth - Margin, 0f);

    /// <summary>The X the camera heads for: his, held between the stops (none when from is not below to), within reach of him.</summary>
    public static float Aim(float x, float from, float to, float reach)
    {
        var held = from < to ? Math.Clamp(x, from, to) : x;
        return Keep(held, x, reach);
    }

    /// <summary>One smoothed step toward the aim (weight 0 to 1), kept within reach of him, so the lag never crops him.</summary>
    public static float Follow(float cameraX, float aim, float x, float reach, float weight) =>
        Keep(cameraX + (aim - cameraX) * weight, x, reach);

    private static float Keep(float cameraX, float x, float reach) => Math.Clamp(cameraX, x - reach, x + reach);
}
