using Godot;
using Pegasus.Core;

namespace Pegasus.World;

/// <summary>
/// One outfit's billboard sprites: front (walking toward the camera), back (walking away)
/// and side, drawn facing right and flipped for left. Saved under content/characters/.
/// Each facing may also have a walk, found by name beside its standing image: one strip of the six
/// frames side by side, left to right (<c>player_summer_side.png</c> gives <c>player_summer_side_walk.png</c>,
/// six times as wide). A facing without it walks with the standing image and a bob.
/// </summary>
[GlobalClass]
public partial class SpriteSet : Resource
{
    [Export] public Texture2D? Front { get; set; }
    [Export] public Texture2D? Back { get; set; }
    [Export] public Texture2D? Side { get; set; }

    public Texture2D? Stand(Facing facing) => facing switch
    {
        Facing.Front => Front,
        Facing.Back => Back,
        _ => Side,
    };

    /// <summary>The strip of six walk frames (<see cref="WalkCycle.Frames"/>, walk1 first) for a facing, or null when it has none.</summary>
    public Texture2D? Walk(Facing facing) => OptionalArt.Beside(Stand(facing), "_walk");
}
