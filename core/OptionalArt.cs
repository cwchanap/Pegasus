using System.Collections.Generic;
using Godot;

namespace Pegasus.Core;

/// <summary>
/// Art that may not exist yet, found by file name next to an image that does, the way AudioService
/// finds a cue's file: a missing file is just null, so the game runs without it.
/// </summary>
public static class OptionalArt
{
    private static readonly Dictionary<string, Texture2D?> Cache = new();

    /// <summary><c>res://a/b.png</c> and <c>_blink</c> give <c>res://a/b_blink.png</c>; null if that file is missing.</summary>
    public static Texture2D? Beside(Texture2D? image, string suffix)
    {
        var path = image?.ResourcePath;
        if (string.IsNullOrEmpty(path)) return null;
        var dot = path.LastIndexOf('.');
        if (dot < 0) return null;
        var next = path[..dot] + suffix + path[dot..];
        if (!Cache.TryGetValue(next, out var texture))
            Cache[next] = texture = ResourceLoader.Exists(next) ? ResourceLoader.Load<Texture2D>(next) : null;
        return texture;
    }
}
