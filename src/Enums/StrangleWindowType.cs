namespace SkeletonOverhaul.Enums;

/// <summary>
/// Defines how the SCP-3114 strangle window behaves.
/// </summary>
internal enum StrangleWindowType
{
    /// <summary>
    /// Vanilla behavior: the window lasts for the configured duration after revealing.
    /// </summary>
    Normal,

    /// <summary>
    /// Clears the window when SCP-3114 kills a player by strangling.
    /// </summary>
    ClearOnStrangleKill,

    /// <summary>
    /// Clears the window when SCP-3114 kills a player by any means, including strangling.
    /// </summary>
    ClearOnAnyKill,

    /// <summary>
    /// Removes the window entirely, allowing SCP-3114 to strangle at any time, including while disguised.
    /// </summary>
    Always,
}