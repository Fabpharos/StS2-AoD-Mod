using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace AngelsOfDelusion;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "AngelsOfDelusion";

    public static Logger Logger { get; } = new Logger(ModId, LogType.Generic);

    public static void Initialize()
    {
        new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly());
        Logger.Info("Angels of Delusion loaded. Art folder: " + AngelArt.ArtDir);
    }
}
