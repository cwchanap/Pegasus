using Godot;

namespace Pegasus.World;

/// <summary>
/// One outfit's billboard sprites: front (walking toward the camera), back (walking away)
/// and side, drawn facing right and flipped for left. Saved under content/characters/.
/// The walk is rows of the one sheet every outfit shares (<c>player_walk.png</c>): six frames
/// side by side, a row per outfit and facing, each frame as big as the standing image. This outfit's
/// rows start at <see cref="WalkFirstRow"/>, in the order front, side, back. With no sheet he walks
/// with the standing image and a bob.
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

    [Export] public Texture2D? WalkSheet { get; set; }
    [Export] public int WalkFirstRow { get; set; }

    /// <summary>Rows in the sheet: the walk of every outfit and facing, each as tall as the standing image.</summary>
    public int WalkRows => WalkSheet != null && Front != null ? WalkSheet.GetHeight() / Front.GetHeight() : 0;

    /// <summary>The sheet row with the six frames (<see cref="WalkCycle.Frames"/>, walk1 first) of a facing.</summary>
    public int WalkRow(Facing facing) => WalkFirstRow + (facing switch
    {
        Facing.Front => 0,
        Facing.Side => 1,
        _ => 2,
    });
}
