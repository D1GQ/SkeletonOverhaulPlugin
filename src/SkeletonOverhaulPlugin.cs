using HarmonyLib;
using LabApi.Events.CustomHandlers;
using LabApi.Features;
using LabApi.Loader.Features.Plugins;
using SkeletonOverhaul.Data;
using SkeletonOverhaul.Modules;
using SkeletonOverhaul.Modules.Role.Scp3114;
using static SkeletonOverhaul.SkeletonOverhaulPlugin;

namespace SkeletonOverhaul;

internal partial class SkeletonOverhaulPlugin : Plugin<SkeletonOverhaulConfig>
{
    public override string Name => PluginInfo.PluginName;

    public override string Description => PluginInfo.PluginDescription;

    public override string Author => PluginInfo.PluginAuthor;

    public override Version Version => new(PluginInfo.PluginVersion);

    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);

    internal static SkeletonOverhaulPlugin Instance { get; private set; } = null!;
    internal static Harmony Harmony { get; private set; } = null!;
    private static readonly GlobalEventsHandler EventsHandler = new();

    public override void Enable()
    {
        Instance = this;
        DataManager.Initialize();
        Harmony = new(PluginInfo.PluginGuid);
        Harmony.PatchAll();
        CustomHandlersManager.RegisterEventsHandler(EventsHandler);
        Scp3114ServerSettings.Initialize();
        Scp3114SpawnDisguise.Initialize();
    }

    public override void Disable()
    {
        if (Harmony != null)
        {
            Harmony.UnpatchAll();
            Harmony = null!;
        }
        CustomHandlersManager.UnregisterEventsHandler(EventsHandler);
        Scp3114ServerSettings.Uninitialize();
        Scp3114SpawnDisguise.Uninitialize();

        Instance = null!;
    }
}
