namespace Pegasus.Core;

/// <summary>
/// Story flags the code itself sets and reads. Flags that only content uses (clues, puzzle
/// steps, the intro's beats, bonds' side facts) are named in the Yarn scripts and scenes instead.
/// </summary>
public static class Flags
{
    /// <summary>The slice is over: the stove in Kissa Mori is lit. Boot shows the end card.</summary>
    public const string Ended = "ended";
}
