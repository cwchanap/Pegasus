using System;
using Pegasus.World;
using Xunit;

namespace Pegasus.Tests;

public class SideFramingTests
{
    [Fact]
    public void The_camera_aims_at_him_held_at_the_stops_but_never_out_of_reach()
    {
        Assert.Equal(0.5f, SideFraming.Aim(0.5f, -1f, 1f, 10f));
        Assert.Equal(1f, SideFraming.Aim(5f, -1f, 1f, 10f));
        Assert.Equal(2f, SideFraming.Aim(5f, -1f, 1f, 3f));
        Assert.Equal(5f, SideFraming.Aim(5f, 0f, 0f, 3f));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(4f / 3f)]
    [InlineData(16f / 9f)]
    public void Walking_to_either_end_of_his_room_never_brings_him_nearer_the_edge_than_the_margin(float aspect)
    {
        // His room: fov 30, Distance 8, band middle at z -0.5, stops at +-0.4. He walks along the front
        // of the band (z 0.25, nearest the camera, so the least width shows) at 4.5 m/s, at 60 frames a
        // second with the camera's smoothing of 8, from one end (x +-3.85) to the other and back.
        const float fov = 30f, distance = 8f, depth = -0.5f, z = 0.25f, end = 3.85f, speed = 4.5f, dt = 1f / 60f;
        var halfWidth = SideFraming.HalfWidth(depth + distance - z, fov, aspect);
        var reach = SideFraming.Reach(halfWidth);
        var weight = 1f - MathF.Exp(-8f * dt);
        var x = -end;
        var camera = SideFraming.Aim(x, -0.4f, 0.4f, reach);
        var least = float.MaxValue;
        foreach (var direction in new[] { 1f, -1f })
        {
            for (var frame = 0; frame < 4 * 60; frame++)
            {
                x = Math.Clamp(x + direction * speed * dt, -end, end);
                camera = SideFraming.Follow(camera, SideFraming.Aim(x, -0.4f, 0.4f, reach), x, reach, weight);
                least = MathF.Min(least, halfWidth - MathF.Abs(x - camera));
            }
        }
        Assert.True(least >= SideFraming.Margin - 1e-4f, $"he came within {least:0.00} m of the edge");
    }
}
