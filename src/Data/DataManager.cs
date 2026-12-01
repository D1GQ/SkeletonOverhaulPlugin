using LabApi.Loader;
using SkeletonOverhaul.Data.Json;

namespace SkeletonOverhaul.Data;

internal static class DataManager
{
    private static string RootDataPath => Path.GetDirectoryName(SkeletonOverhaulPlugin.Instance.GetConfigPath(SkeletonOverhaulPlugin.Instance.ConfigFileName));

    private static string SkeletonOverhaulDataPath => Path.Combine(RootDataPath, "SkeletonOverhaulData.json");

    internal static readonly SkeletonOverhaulData SkeletonOverhaulData = new();

    internal static void Initialize()
    {
        LoadVanishData();
    }

    internal static void LoadVanishData()
    {
        if (!Directory.Exists(RootDataPath))
        {
            Directory.CreateDirectory(RootDataPath);
        }

        if (File.Exists(SkeletonOverhaulDataPath))
        {
            string vanishDataJson = File.ReadAllText(SkeletonOverhaulDataPath);
            if (vanishDataJson != string.Empty)
            {
                SkeletonOverhaulData.Deserialize(vanishDataJson);
            }
            else
            {
                File.WriteAllText(SkeletonOverhaulDataPath, SkeletonOverhaulData.Serialize());
            }
        }
        else
        {
            File.WriteAllText(SkeletonOverhaulDataPath, SkeletonOverhaulData.Serialize());
        }
    }

    internal static void SaveSkeletonOverhaulData()
    {
        File.WriteAllText(SkeletonOverhaulDataPath, SkeletonOverhaulData.Serialize());
    }
}