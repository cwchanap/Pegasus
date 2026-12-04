using Godot;
using Pegasus.Core;

namespace Pegasus.World;

/// <summary>
/// A way to another strip of the same side-view scene (the lane from the night street to the
/// shrine): behind a short fade he is put at <see cref="To"/> and the camera takes that strip's
/// stops. Both strips are in one scene, so everything else (Warmth, the HUD, the music) carries on.
/// </summary>
public partial class Passage : Interactable
{
    /// <summary>Where he stands on arrival.</summary>
    [Export] public Node3D? To { get; set; }

    /// <summary>The camera stops on the strip he arrives on (see <see cref="FollowCamera.SideLimits"/>).</summary>
    [Export] public Vector2 CameraLimits { get; set; }

    protected override void OnInteract()
    {
        if (To == null || GetTree().GetFirstNodeInGroup(Player.Group) is not Player player) return;
        SceneRouter.Instance.Interlude(null, () =>
        {
            player.Place(To.GlobalPosition);
            if (GetViewport().GetCamera3D() is FollowCamera camera)
            {
                camera.SideLimits = CameraLimits;
                camera.Snap();
            }
        });
    }
}
