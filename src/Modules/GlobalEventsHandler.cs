
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp3114Events;
using LabApi.Events.CustomHandlers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Modules.Role.Scp3114;
using SkeletonOverhaul.Modules.Role.Scp3114.Ability;
using SkeletonOverhaul.Utilities;
using UnityEngine;

namespace SkeletonOverhaul.Modules;

internal sealed class GlobalEventsHandler : CustomEventsHandler
{
    public override void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
        Scp3114ServerSettings.SyncSetting(ev.Player);
    }

    public override void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
        PlayerItemLookup.InvokePlayerLeft(ev.Player);

        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        Scp3114SpawnDisguise.DisposeRagdoll(role);
    }

    public override void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
    {
        if (ev.OldRole is not Scp3114Role role)
            return;

        Scp3114SpawnDisguise.DisposeRagdoll(role);
    }

    public override void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
    {
        if (ev.NewRole is not Scp3114Role role)
            return;

        Scp3114HijackAbility.Setup(ev.Player, role);
        Scp3114EnragedAbility.Setup(ev.Player, role);
        ev.Player.SendBroadcast("<b>Scp-3114 Rework Provided By: ".ToColor(Color.red)
            + $"{SkeletonOverhaulPlugin.PluginInfo.PluginName} v{SkeletonOverhaulPlugin.PluginInfo.PluginVersion}".ToColor(Color.gray) + "</b>", 10, shouldClearPrevious: true);
    }

    public override void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        if (role.Disguised)
        {
            if (!ev.Player.ReferenceHub.GetDisguiseFlags().HasAnyFlag(SkeletonOverhaulPlugin.Instance.Config.TakeDamageFromDisguisedFactionWhen))
            {
                if (ev.Attacker != null && ev.Attacker.Faction == role.CurIdentity.Ragdoll.Info.RoleType.GetFaction())
                {
                    ev.IsAllowed = false;
                    return;
                }
            }
        }
    }

    public override void OnScp3114Revealing(Scp3114RevealingEventArgs ev)
    {
        if (ev.Forced)
            return;

        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        var requiredRemaining = SkeletonOverhaulPlugin.Instance.Config.StartDisguiseRevealUnlockRemainingSeconds;

        var remaining = role._identity.RemainingDuration.Remaining;
        if (ev.Player.ReferenceHub.GetDisguiseFlags().HasFlag(Enums.DisguiseStateFlags.SpawnDisguise) && remaining > requiredRemaining)
        {
            if (ev.Player.Health != ev.Player.MaxHealth || ev.Player.HumeShield != ev.Player.MaxHumeShield)
                return;

            float timeLeft = remaining - requiredRemaining;
            ev.Player.SendHint($"You can reveal yourself in: {timeLeft:0}s".ToColor(Color.red), 3f);
            ev.IsAllowed = false;
        }
    }

    public override void OnScp3114Revealed(Scp3114RevealedEventArgs ev)
    {
        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        Scp3114SpawnDisguise.DisposeRagdoll(role);
        if (role.SubroutineModule.TryGetSubroutine<Scp3114Disguise>(out var scp3114Disguise) &&
            SkeletonOverhaulPlugin.Instance.Config.RagdollCooldownAfterDisguiseSeconds > 0f)
        {
            scp3114Disguise.Cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.RagdollCooldownAfterDisguiseSeconds);
            scp3114Disguise.ServerSendRpc(true);
        }
    }
}
