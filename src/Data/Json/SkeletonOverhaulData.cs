using Vanish.Data.Json;

namespace SkeletonOverhaul.Data.Json;

internal sealed class SkeletonOverhaulData : JsonObject
{
    public Dictionary<string, int> UserPreferences { get; set; } = [];

    internal int GetUserScp3114Preference(ReferenceHub hub)
    {
        if (UserPreferences.TryGetValue(hub.authManager.UserId, out var preference))
        {
            return preference;
        }

        return 0;
    }

    internal void SetUserScp3114Preference(ReferenceHub hub, int value)
    {
        UserPreferences[hub.authManager.UserId ?? string.Empty] = value;
    }
}