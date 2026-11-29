using Godot;
using Pegasus.Core;
using Pegasus.Dialogue;

namespace Pegasus.World;

/// <summary>
/// An area that plays a Yarn node the first time the player walks into it, e.g. the first walk
/// under the railway. <see cref="SeenFlag"/> records that it played, so it stays quiet after.
/// The area needs the player's collision layer in its mask and no layer of its own.
/// </summary>
public partial class StoryTrigger : Area3D
{
    [Export] public string YarnNode { get; set; } = "";
    /// <summary>The flag that marks it as played (saved with the game).</summary>
    [Export] public string SeenFlag { get; set; } = "";

    public override void _Ready() => BodyEntered += body =>
    {
        if (body is not Player || Game.State.HasFlag(SeenFlag)) return;
        Game.State.SetFlag(SeenFlag);
        Conversation.Start(YarnNode);
    };
}
