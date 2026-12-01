using Godot;

namespace Pegasus.World;

/// <summary>
/// A billboarded character (the player, Aoi, Kenta) and all its motion. The owner says what the
/// character is doing (<see cref="Face"/>, <see cref="Walking"/> with the distance into the
/// <see cref="WalkCycle"/>, <see cref="Cold"/>, <see cref="Nod"/>); this picks the image and moves
/// the node: position and scale, anchored at the feet, so the night see-through copy (a material
/// overlay on this same node) follows for free.
/// <list type="bullet">
/// <item>Walk: the six frames of the outfit's row on the walk sheet, by distance. With no sheet it shows
/// the standing image and hops once a step, landing with the footstep.</item>
/// <item>Breathing: whoever stands still rises about 1% over about 3 s, each on its own rhythm.</item>
/// <item>Turn: a paper-flip when the facing changes, so the image swap never pops.</item>
/// <item>Nod: a quick dip, after any turn it waits for.</item>
/// <item>Cold: short shivers every couple of seconds.</item>
/// </list>
/// With no <see cref="Outfit"/> it keeps the Texture it was given (an NPC) and only breathes.
/// Runs in the physics tick like the player it rides on, so physics interpolation smooths it.
/// </summary>
public partial class CharacterSprite : Sprite3D
{
    // Starting values to tune in game.
    private const float BreathHeight = 0.012f;
    private const float BreathSeconds = 3f;
    private const float TurnSeconds = 0.1f;
    private const float TurnWidth = 0.2f;
    private const float NodHeight = 0.04f;
    private const float NodSeconds = 0.08f;
    /// <summary>About 3 px at the night camera, where he is about 295 px tall.</summary>
    private const float ShiverMetres = 0.016f;
    private const float ShiverSeconds = 0.2f;
    private const float ShiverHertz = 12f;
    // The walk of a facing with no drawn frames: one hop per step, landing with the footstep. (A lean
    // does not work: the billboard keeps world up, so the sprite stays upright whatever the node's basis.)
    private const float BobHeight = 0.05f;

    /// <summary>The outfit's images by facing; null keeps whatever Texture is set (an NPC).</summary>
    public SpriteSet? Outfit
    {
        get => _outfit;
        set { _outfit = value; Refresh(); }
    }

    /// <summary>He is walking: show the walk frame for <see cref="Cycle"/> (or bob), not the standing image.</summary>
    public bool Walking { get; set; }

    /// <summary>Metres into the <see cref="WalkCycle"/>.</summary>
    public float Cycle { get; set; }

    /// <summary>Shiver in bursts.</summary>
    public bool Cold
    {
        get => _cold;
        set
        {
            if (value && !_cold) _shiverGap = 0.3f; // the first burst comes soon
            _cold = value;
        }
    }

    private SpriteSet? _outfit;
    private Facing _facing, _shownFacing;
    private bool _left, _shownLeft, _cold;
    private bool _turning, _nodPending;
    private float _turnTime, _nodTime = -1;
    private float _breathTime, _breathPeriod, _still = 1;
    private float _shiverTime = -1, _shiverGap;
    private float _lift;
    private Vector3 _home;
    private ShaderMaterial? _overlay;

    public override void _Ready()
    {
        _home = Position;
        // Each on its own rhythm and phase, so people never breathe together.
        _breathPeriod = BreathSeconds * (0.9f + GD.Randf() * 0.2f);
        _breathTime = GD.Randf();
    }

    /// <summary>Show this facing, flipping to it if it differs from the one on screen. <paramref name="left"/> only counts for the side view.</summary>
    public void Face(Facing facing, bool left)
    {
        _facing = facing;
        _left = facing == Facing.Side && left;
    }

    /// <summary>Show this facing at once, with no flip (arriving in a scene).</summary>
    public void Snap(Facing facing, bool left)
    {
        Face(facing, left);
        _shownFacing = _facing;
        _shownLeft = _left;
        _turning = false;
        Refresh();
    }

    /// <summary>A small nod, once any turn has finished.</summary>
    public void Nod() => _nodPending = true;

    /// <summary>
    /// Draw this material over the sprite (the night see-through copy). It is a custom shader, so
    /// the sprite hands it each image it shows (the flip is in the mesh).
    /// </summary>
    public void UseOverlay(ShaderMaterial? material)
    {
        MaterialOverlay = _overlay = material;
        if (Texture == null) return;
        _overlay?.SetShaderParameter("sprite", Texture);
        _overlay?.SetShaderParameter("frames", new Vector2(Hframes, Vframes));
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        var width = Turning(dt);
        Refresh();

        // Breathing, only while standing still; it eases out when he sets off.
        _still = Mathf.MoveToward(_still, Walking ? 0 : 1, dt * 4);
        _breathTime = (_breathTime + dt / _breathPeriod) % 1;
        var height = 1 + BreathHeight * _still * 0.5f * (1 - Mathf.Cos(Mathf.Tau * _breathTime));
        height *= Nodding(dt);

        // Where no walk frames carry it, a hop on each step stands in for them.
        var cutout = Walking && _outfit != null && _outfit.WalkSheet == null;
        var hop = Mathf.Sin(Mathf.Pi * (Cycle % WalkCycle.StepLength) / WalkCycle.StepLength) * BobHeight;
        _lift = Mathf.MoveToward(_lift, cutout ? hop : 0, BobHeight * 12 * dt);

        // Scale about the feet: the middle of the image (its origin) is _home.Y up, so it rises with the height.
        Basis = Basis.FromScale(new Vector3(width, height, 1));
        Position = new Vector3(_home.X, _home.Y * height + _lift, _home.Z) + SideOffset(Shivering(dt));
    }

    /// <summary>The picture for the pose on screen: a frame of the walk sheet, or the standing image.</summary>
    private void Refresh()
    {
        if (_outfit == null) return;
        var walk = Walking && _outfit.WalkSheet != null;
        var texture = walk ? _outfit.WalkSheet : _outfit.Stand(_shownFacing);
        if (texture == null) return;
        if (texture != Texture)
        {
            Texture = texture;
            Hframes = walk ? WalkCycle.Frames : 1;
            Vframes = walk ? _outfit.WalkRows : 1;
            _overlay?.SetShaderParameter("sprite", texture);
            _overlay?.SetShaderParameter("frames", new Vector2(Hframes, Vframes));
        }
        Frame = walk ? _outfit.WalkRow(_shownFacing) * WalkCycle.Frames + WalkCycle.Frame(Cycle) : 0;
        FlipH = _shownLeft;
    }

    /// <summary>
    /// Turning is a flip: the width squashes to a fifth, the picture swaps at the narrowest, and it
    /// widens again. Returns the width now (1 when not turning).
    /// </summary>
    private float Turning(float dt)
    {
        if (!_turning && (_shownFacing != _facing || _shownLeft != _left))
        {
            _turning = true;
            _turnTime = 0;
        }
        if (!_turning) return 1;
        var before = _turnTime;
        _turnTime += dt / TurnSeconds;
        if (before < 0.5f && _turnTime >= 0.5f)
        {
            _shownFacing = _facing;
            _shownLeft = _left;
        }
        if (_turnTime < 1) return Mathf.Lerp(TurnWidth, 1f, Mathf.Abs(2 * _turnTime - 1));
        _turning = false;
        return 1;
    }

    /// <summary>Height factor of the nod: dips by <see cref="NodHeight"/> and comes back within <see cref="NodSeconds"/>.</summary>
    private float Nodding(float dt)
    {
        if (_nodPending && !_turning)
        {
            _nodPending = false;
            _nodTime = 0;
        }
        if (_nodTime < 0) return 1;
        _nodTime += dt;
        if (_nodTime >= NodSeconds)
        {
            _nodTime = -1;
            return 1;
        }
        return 1 - NodHeight * Mathf.Sin(Mathf.Pi * _nodTime / NodSeconds);
    }

    /// <summary>Metres to the side now: a burst of a few quick shakes, then a gap of 1.5 to 2.5 s.</summary>
    private float Shivering(float dt)
    {
        if (!_cold)
        {
            _shiverTime = -1;
            return 0;
        }
        if (_shiverTime < 0)
        {
            _shiverGap -= dt;
            if (_shiverGap <= 0) _shiverTime = 0;
            return 0;
        }
        _shiverTime += dt;
        if (_shiverTime >= ShiverSeconds)
        {
            _shiverTime = -1;
            _shiverGap = 1.5f + GD.Randf();
            return 0;
        }
        return ShiverMetres * Mathf.Sin(Mathf.Tau * ShiverHertz * _shiverTime) * (1 - 0.5f * _shiverTime / ShiverSeconds);
    }

    /// <summary>A move along the screen's right, in the parent's space (the sprite is billboarded, so its own X is not it).</summary>
    private Vector3 SideOffset(float metres)
    {
        if (metres == 0) return Vector3.Zero;
        var right = GetViewport().GetCamera3D()?.GlobalBasis.X ?? Vector3.Right;
        if (GetParent() is Node3D parent) right = parent.GlobalBasis.Inverse() * right;
        return (right with { Y = 0 }) * metres;
    }
}
