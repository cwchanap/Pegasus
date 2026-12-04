using System.Collections.Generic;
using Godot;

namespace Pegasus.Core;

/// <summary>
/// Art that may not exist yet, found by file name, the way AudioService finds a cue's file: a
/// missing file is just null, so the game runs without it (portraits, blinks, story stills).
/// </summary>
public static class OptionalArt
{
    private static readonly Dictionary<string, Texture2D?> Cache = new();

    /// <summary>The texture at <paramref name="path"/>, or null if there is no file there.</summary>
    public static Texture2D? At(string path)
    {
        if (!Cache.TryGetValue(path, out var texture))
            Cache[path] = texture = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        return texture;
    }

    /// <summary><c>res://a/b.png</c> and <c>_blink</c> give <c>res://a/b_blink.png</c>; null if that file is missing.</summary>
    public static Texture2D? Beside(Texture2D? image, string suffix)
    {
        var path = image?.ResourcePath;
        if (string.IsNullOrEmpty(path)) return null;
        var dot = path.LastIndexOf('.');
        return dot < 0 ? null : At(path[..dot] + suffix + path[dot..]);
    }
}
