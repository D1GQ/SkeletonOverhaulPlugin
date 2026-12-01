using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles.PlayableScps.Scp3114;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

internal static class Scp3114BaseDisguise
{
    internal static readonly PlayerItemLookup<DateTime> LastTimeSpawnSet = new();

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

    internal static void ResendScp3114Disguise(Player scp3114, float delay = 0.1f)
    {
        Timing.CallDelayed(delay, () =>
        {
            if (scp3114.RoleBase is not Scp3114Role role)
                return;

            role._identity.ServerResendIdentity();
        });
    }
}
