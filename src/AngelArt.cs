using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AngelsOfDelusion;

/// <summary>
/// Loads the combat sprites straight from PNG files next to the mod DLL, so art can be
/// swapped without a Godot export / .pck. Drop your files into mods/AngelsOfDelusion/art/:
///   angel_front.png  - the Angel the player controls (front, takes enemy hits)
///   angel_middle.png - second Angel (pet, own HP)
///   angel_back.png   - third Angel (pet, own HP)
/// Missing files fall back to angel_placeholder.png.
/// </summary>
public static class AngelArt
{
    public const string Front = "angel_front.png";
    public const string Middle = "angel_middle.png";
    public const string Back = "angel_back.png";
    private const string Placeholder = "angel_placeholder.png";

    /// <summary>Sprites taller than this get scaled down to roughly vanilla character height.</summary>
    private const float TargetHeight = 300f;

    public static string ArtDir =>
        Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".", "art");

    private static readonly Dictionary<string, Texture2D?> Cache = new();

    public static Texture2D? Load(string fileName)
    {
        if (Cache.TryGetValue(fileName, out var cached)) return cached;

        Texture2D? tex = TryLoad(Path.Combine(ArtDir, fileName))
                         ?? TryLoad(Path.Combine(ArtDir, Placeholder));
        if (tex == null) MainFile.Logger.Error($"No sprite for {fileName} (looked in {ArtDir})");
        Cache[fileName] = tex;
        return tex;
    }

    private static Texture2D? TryLoad(string path)
    {
        if (!File.Exists(path)) return null;
        var image = Image.LoadFromFile(path);
        if (image == null || image.IsEmpty()) return null;
        if (image.GetHeight() > TargetHeight * 1.5f)
        {
            float s = TargetHeight / image.GetHeight();
            image.Resize((int)(image.GetWidth() * s), (int)TargetHeight, Image.Interpolation.Lanczos);
        }
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Builds an NCreatureVisuals (bounds, intent marker, etc.) around a flat sprite.</summary>
    public static NCreatureVisuals? CreateVisuals(string fileName)
    {
        var tex = Load(fileName);
        return tex == null ? null : NodeFactory<NCreatureVisuals>.CreateFromResource(tex);
    }
}
