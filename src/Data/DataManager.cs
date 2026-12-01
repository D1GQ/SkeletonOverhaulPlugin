
using LabApi.Loader;
using SkeletonOverhaul.Data.Json;

namespace SkeletonOverhaul.Data;

/// <summary>
/// Manages loading, saving, and accessing persisted Skeleton Overhaul data.
/// </summary>
internal static class DataManager
{
    /// <summary>
    /// Gets the root directory used to store plugin data.
    /// </summary>
    private static string RootDataPath => Path.GetDirectoryName(SkeletonOverhaulPlugin.Instance.GetConfigPath(SkeletonOverhaulPlugin.Instance.ConfigFileName));

    /// <summary>
    /// Gets the file path used to store Skeleton Overhaul data.
    /// </summary>
    private static string SkeletonOverhaulDataPath => Path.Combine(RootDataPath, "SkeletonOverhaulData.json");

    /// <summary>
    /// Gets the shared Skeleton Overhaul data instance.
    /// </summary>
    internal static readonly SkeletonOverhaulData SkeletonOverhaulData = new();

    /// <summary>
    /// Initializes the data manager and loads persisted data.
    /// </summary>
    internal static void Initialize()
    {
        LoadVanishData();
    }

    /// <summary>
    /// Loads Skeleton Overhaul data from disk, creating the data file if it does not exist.
    /// </summary>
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

    /// <summary>
    /// Serializes and saves the current Skeleton Overhaul data to disk.
    /// </summary>
    internal static void SaveSkeletonOverhaulData()
    {
        File.WriteAllText(SkeletonOverhaulDataPath, SkeletonOverhaulData.Serialize());
    }
}
