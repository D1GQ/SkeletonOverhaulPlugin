
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles.PlayableScps.Scp3114;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

/// <summary>
/// Provides shared functionality for managing and resending SCP-3114 disguises.
/// </summary>
internal static class Scp3114BaseDisguise
{
    /// <summary>
    /// Tracks the last time each player had their spawn set.
    /// </summary>
    internal static readonly PlayerItemLookup<DateTime> LastTimeSpawnSet = new();

    /// <summary>
    /// Resends the disguise identity of all players currently in the round.
    /// </summary>
    /// <param name="delay">The delay in seconds before each player's disguise identity is resent. Defaults to <c>0.1</c>.</param>
    internal static void ResendScp3114Disguise(float delay = 0.1f)
    {
        if (!Round.IsRoundStarted)
            return;

        var players = Player.GetAll();
        foreach (var player in players)
        {
            ResendScp3114Disguise(player, delay);
        }
    }

    /// <summary>
    /// Resends the disguise identity of a specific SCP-3114 player after a delay.
    /// </summary>
    /// <param name="scp3114">The SCP-3114 player whose disguise identity should be resent.</param>
    /// <param name="delay">The delay in seconds before the disguise identity is resent. Defaults to <c>0.1</c>.</param>
    internal static void ResendScp3114Disguise(Player scp3114, float delay = 0.1f)
    {
        Timing.CallDelayed(delay, () =>
        {
            if (scp3114.IsDestroyed)
                return;

            if (scp3114.RoleBase is not Scp3114Role role)
                return;

            role._identity.ServerResendIdentity();
        });
    }
}
