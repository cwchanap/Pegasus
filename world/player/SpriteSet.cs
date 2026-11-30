using Godot;
using Pegasus.Core;

namespace Pegasus.World;

/// <summary>
/// One outfit's billboard sprites: front (walking toward the camera), back (walking away)
/// and side, drawn facing right and flipped for left. Saved under content/characters/.
/// Each facing may also have a six-frame walk, found by name beside its standing image
/// (<c>player_summer_side.png</c> gives <c>player_summer_side_walk1.png</c> to <c>_walk6.png</c>);
/// a facing missing any of them has none and walks with the standing image and a bob.
/// </summary>
[GlobalClass]
public partial class SpriteSet : Resource
{
    [Export] public Texture2D? Front { get; set; }
    [Export] public Texture2D? Back { get; set; }
    [Export] public Texture2D? Side { get; set; }

    private readonly Texture2D[]?[] _walks = new Texture2D[]?[3];
    private readonly bool[] _looked = new bool[3];

    public Texture2D? Stand(Facing facing) => facing switch
    {
        Facing.Front => Front,
        Facing.Back => Back,
        _ => Side,
    };

    /// <summary>The six walk frames (walk1 first) for a facing, or null when it has no full set.</summary>
    public Texture2D[]? Walk(Facing facing)
    {
        var i = (int)facing;
        if (_looked[i]) return _walks[i];
        _looked[i] = true;
        var frames = new Texture2D[WalkCycle.Frames];
        for (var f = 0; f < frames.Length; f++)
        {
            if (OptionalArt.Beside(Stand(facing), $"_walk{f + 1}") is not { } frame) return null;
            frames[f] = frame;
        }
        return _walks[i] = frames;
    }
}
