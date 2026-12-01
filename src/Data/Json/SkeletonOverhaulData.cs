
namespace SkeletonOverhaul.Data.Json;

/// <summary>
/// Stores persisted Skeleton Overhaul data, including individual user preferences.
/// </summary>
internal sealed class SkeletonOverhaulData : JsonObject
{
    /// <summary>
    /// Gets or sets the preferences assigned to each user, indexed by user ID.
    /// </summary>
    public Dictionary<string, int> UserPreferences { get; set; } = [];

    /// <summary>
    /// Gets the SCP-3114 preference configured for a user.
    /// </summary>
    /// <param name="hub">The reference hub of the user to query.</param>
    /// <returns>The user's SCP-3114 preference, or <c>0</c> if no preference is set.</returns>
    internal int GetUserScp3114Preference(ReferenceHub hub)
    {
        if (UserPreferences.TryGetValue(hub.authManager.UserId, out var preference))
        {
            return preference;
        }

        return 0;
    }

    /// <summary>
    /// Sets the SCP-3114 preference for a user.
    /// </summary>
    /// <param name="hub">The reference hub of the user to update.</param>
    /// <param name="value">The SCP-3114 preference to assign.</param>
    internal void SetUserScp3114Preference(ReferenceHub hub, int value)
    {
        UserPreferences[hub.authManager.UserId ?? string.Empty] = value;
    }
}
