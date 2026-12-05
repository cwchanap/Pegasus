using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;

namespace Pegasus.World;

/// <summary>
/// An area that plays a Yarn node the first time the player is in it with his hands free, e.g. the
/// first walk under the railway. If something else holds the input (another conversation, a fade)
/// when he walks in, it waits and plays once that ends while he is still inside, or the next time
/// he walks in. <see cref="SeenFlag"/> records that it played, set only once the node has started,
/// so it stays quiet after. The area needs the player's collision layer in its mask and no layer of its own.
/// </summary>
public partial class StoryTrigger : Area3D
{
    [Export] public string YarnNode { get; set; } = "";
    /// <summary>The flag that marks it as played (saved with the game).</summary>
    [Export] public string SeenFlag { get; set; } = "";

    public override void _PhysicsProcess(double delta)
    {
        if (!InputLock.IsFree || Game.State.HasFlag(SeenFlag)) return;
        foreach (var body in GetOverlappingBodies())
        {
            if (body is not Player) continue;
            if (Conversation.Start(YarnNode)) Game.State.SetFlag(SeenFlag);
            return;
        }
    }
}
