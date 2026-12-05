namespace AngelsOfDelusion.Extensions;

/// <summary>Paths to assets packed into the mod's .pck (the AngelsOfDelusion/ folder).</summary>
public static class ModAssets
{
    public const string Root = "res://AngelsOfDelusion";

    public static string Image(string path) => $"{Root}/images/{path}";
    public static string Scene(string path) => $"{Root}/scenes/{path}";
}
