namespace Pegasus.World;

/// <summary>Which way a billboarded character shows: toward the camera, away from it, or in profile.</summary>
public enum Facing { Front, Back, Side }

public static class Facings
{
    /// <summary>
    /// The facing for a direction on screen (x right, y toward the camera, so +y shows his front).
    /// Diagonals show the side; the 0.95 keeps measured velocity's rounding from tipping a diagonal
    /// over to front or back. <paramref name="left"/> is for the side view, which is drawn facing
    /// right and flipped.
    /// </summary>
    public static Facing From(float x, float y, out bool left)
    {
        left = x < 0;
        return System.Math.Abs(x) >= System.Math.Abs(y) * 0.95f ? Facing.Side : y > 0 ? Facing.Front : Facing.Back;
    }
}
