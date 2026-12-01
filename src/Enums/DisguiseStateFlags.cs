
namespace SkeletonOverhaul.Enums;

/// <summary>
/// Defines bitwise flags representing the possible disguise states.
/// </summary>
[Flags]
internal enum DisguiseStateFlags
{
    /// <summary>
    /// No disguise states are active.
    /// </summary>
    None = 0,

    /// <summary>
    /// Indicates that the player is in skeleton form.
    /// </summary>
    Skeleton = 1 << 0,

    /// <summary>
    /// Indicates that the player has an active disguise.
    /// </summary>
    Disguise = 1 << 1,

    /// <summary>
    /// Indicates that the player has a disguise applied upon spawning.
    /// </summary>
    SpawnDisguise = 1 << 2,

    /// <summary>
    /// Includes all available disguise states.
    /// </summary>
    All = Skeleton | Disguise | SpawnDisguise
}
