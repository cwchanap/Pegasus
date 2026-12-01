namespace Pegasus.World;

/// <summary>
/// The protagonist's walk, as a distance and not a clock: one cycle is two steps, six drawn frames
/// (walk1 to walk3 on one foot, walk4 to walk6 on the other: contact, down, passing). Distance walked
/// picks the frame, so he never walks on the spot, and the footstep sound is the cycle crossing a contact
/// frame (walk1 or walk4), so the sound lands as the foot does. Pure, so tests/ can compile it.
/// </summary>
public static class WalkCycle
{
    /// <summary>Metres per step.</summary>
    public const float StepLength = 1.4f;

    /// <summary>Metres per cycle: two steps.</summary>
    public const float Length = StepLength * 2;

    public const int Frames = 6;

    /// <summary>
    /// Where a walk starts: most of the way through a step, in the passing pose (walk3), the one
    /// nearest standing. The first contact, and its sound, comes soon after (0.42 m).
    /// </summary>
    public const float Start = StepLength * 0.7f;

    /// <summary>0 to 5 (walk1 to walk6) for a position in the cycle.</summary>
    public static int Frame(float cycle) => System.Math.Clamp((int)(cycle / Length * Frames), 0, Frames - 1);

    /// <summary>Walk <paramref name="distance"/> metres on; <paramref name="contacts"/> counts the contact frames reached.</summary>
    public static float Advance(float cycle, float distance, out int contacts)
    {
        var next = cycle + distance;
        contacts = (int)(next / StepLength) - (int)(cycle / StepLength);
        return next % Length;
    }
}
