using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Enums;
using SkeletonOverhaul.Modules.Role.Scp3114;

namespace SkeletonOverhaul.Utilities;

/// <summary>
/// Provides utility methods for Skeleton Overhaul functionality.
/// </summary>
internal static class SkeletonOverhaulUtils
{
    /// <summary>
    /// Gets the disguise state flags representing the current state of an SCP-3114 player.
    /// </summary>
    /// <param name="hub">The player whose disguise state is being checked.</param>
    /// <returns>The player's current <see cref="DisguiseStateFlags"/>.</returns>
    internal static DisguiseStateFlags GetDisguiseFlags(this ReferenceHub hub)
    {
        if (hub.roleManager.CurrentRole is not Scp3114Role role)
            return DisguiseStateFlags.None;

        if (!role.Disguised)
            return DisguiseStateFlags.Skeleton;

        if (role.CurIdentity.Ragdoll == null)
            return DisguiseStateFlags.Skeleton;

        if (role.CurIdentity.Ragdoll.Info.Nickname.Contains(Scp3114SpawnDisguise.SPAWN_DISGUISE_RAGDOLL_POSTFIX))
        {
            return DisguiseStateFlags.SpawnDisguise;
        }

        return DisguiseStateFlags.Disguise;
    }

    /// <summary>
    /// Determines whether any of the specified flags are present.
    /// </summary>
    /// <param name="value">The current flags.</param>
    /// <param name="flags">The flags to check for.</param>
    /// <returns>
    /// <see langword="true"/> if at least one specified flag is present; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public static bool HasAnyFlag(this Enum value, Enum flags)
    {
        return (Convert.ToUInt64(value) & Convert.ToUInt64(flags)) != 0;
    }

    public static void ForceSetStrangleWindow(this Scp3114Strangle strangle, float window)
    {
        strangle._maxKeyHoldTime = window;
        strangle._rpcType = Scp3114Strangle.RpcType.StrangleTimer;
        strangle.ServerSendRpc(true);
        strangle._maxKeyHoldTime = float.MinValue;
    }
}
