using System.Collections.Generic;
using Pegasus.World;
using Xunit;

namespace Pegasus.Tests;

public class WalkCycleTests
{
    [Fact]
    public void A_cycle_runs_the_six_frames_in_order()
    {
        var seen = new List<int>();
        for (var d = 0f; d < WalkCycle.Length; d += 0.05f)
            if (seen.Count == 0 || seen[^1] != WalkCycle.Frame(d)) seen.Add(WalkCycle.Frame(d));
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, seen);
    }

    [Fact]
    public void The_contact_frames_start_each_step()
    {
        Assert.Equal(0, WalkCycle.Frame(0));
        Assert.Equal(3, WalkCycle.Frame(WalkCycle.StepLength));
        Assert.Equal(2, WalkCycle.Frame(WalkCycle.StepLength - 0.01f));
        Assert.Equal(5, WalkCycle.Frame(WalkCycle.Length - 0.01f));
    }

    [Fact]
    public void A_footstep_plays_exactly_when_a_contact_frame_shows()
    {
        // Walk a long way in small steps of every size: each contact arrives on walk1 or walk4,
        // and nothing else ever makes a sound.
        foreach (var stride in new[] { 0.01f, 0.07f, 0.3f })
        {
            var cycle = WalkCycle.Start;
            var steps = 0;
            for (var walked = 0f; walked < 40f; walked += stride)
            {
                cycle = WalkCycle.Advance(cycle, stride, out var contacts);
                steps += contacts;
                if (contacts > 0) Assert.Contains(WalkCycle.Frame(cycle), new[] { 0, 3 });
            }
            Assert.InRange(steps, 28, 29); // 40 m of 1.4 m steps, from 0.42 m before the first
        }
    }

    [Fact]
    public void A_walk_starts_in_the_passing_pose_and_the_first_footstep_comes_soon()
    {
        Assert.Equal(2, WalkCycle.Frame(WalkCycle.Start));
        WalkCycle.Advance(WalkCycle.Start, 0.4f, out var early);
        WalkCycle.Advance(WalkCycle.Start, 0.45f, out var landed);
        Assert.Equal(0, early);
        Assert.Equal(1, landed);
    }

    [Fact]
    public void The_cycle_wraps_and_a_long_stride_counts_every_contact()
    {
        var cycle = WalkCycle.Advance(WalkCycle.Length - 0.1f, 0.2f, out var contacts);
        Assert.Equal(1, contacts);
        Assert.Equal(0.1f, cycle, 3);
        Assert.Equal(0, WalkCycle.Frame(cycle));

        WalkCycle.Advance(0, WalkCycle.Length, out var both);
        Assert.Equal(2, both);
    }
}

public class FacingTests
{
    [Theory]
    [InlineData(1f, 0f, Facing.Side, false)]
    [InlineData(-1f, 0f, Facing.Side, true)]
    [InlineData(0f, 1f, Facing.Front, false)]   // down the screen: toward the camera
    [InlineData(0f, -1f, Facing.Back, false)]
    [InlineData(1f, 1f, Facing.Side, false)]    // diagonals show the side
    [InlineData(-1f, -1f, Facing.Side, true)]
    [InlineData(0.5f, 1f, Facing.Front, false)]
    public void A_direction_on_screen_picks_the_facing(float x, float y, Facing facing, bool left)
    {
        Assert.Equal(facing, Facings.From(x, y, out var isLeft));
        Assert.Equal(left, isLeft);
    }
}
