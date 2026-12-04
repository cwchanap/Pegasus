using Godot;
using Pegasus.Core;

namespace Pegasus.Dialogue;

/// <summary>
/// Who someone is in dialogue and in the world. Saved as a .tres under
/// content/characters/. A Yarn line "Aoi: ..." finds the profile whose DisplayName is "Aoi".
/// Portraits are found by file name beside it, <c>content/characters/{Id}_portrait_{mood}.png</c>
/// (neutral, smile, worried), so art can land before or after the code: a missing mood shows
/// neutral, and with no neutral either the speaker gets a name plate only.
/// </summary>
[GlobalClass]
public partial class CharacterProfile : Resource
{
    /// <summary>Key in GameState.Bonds and in conditions (bond:aoi).</summary>
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    /// <summary>Shown beside the name, e.g. "Folklore club".</summary>
    [Export] public string Subtitle { get; set; } = "";
    [Export] public Color Color { get; set; } = new(0.98f, 0.36f, 0.24f);
    /// <summary>Billboard sprite in 3D scenes, facing front (people stand still in their places).</summary>
    [Export] public Texture2D? Sprite { get; set; }
    /// <summary>Show bond pips in the name plate.</summary>
    [Export] public bool HasBond { get; set; } = true;

    /// <summary>
    /// The same portrait with its eyes shut, if one is drawn: found by name beside it
    /// (<c>aoi_portrait_smile.png</c> gives <c>aoi_portrait_smile_blink.png</c>). A portrait whose
    /// eyes are already closed has none, and never blinks.
    /// </summary>
    public static Texture2D? BlinkOf(Texture2D? portrait) => OptionalArt.Beside(portrait, "_blink");

    public Texture2D? PortraitFor(Mood mood) =>
        (mood == Mood.Neutral ? null : PortraitNamed(mood.ToString().ToLowerInvariant())) ?? PortraitNamed("neutral");

    private Texture2D? PortraitNamed(string mood) => OptionalArt.At($"res://content/characters/{Id}_portrait_{mood}.png");
}
