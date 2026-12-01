
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp3114Events;
using LabApi.Events.CustomHandlers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Modules.Role.Scp3114;
using SkeletonOverhaul.Modules.Role.Scp3114.Ability;
using SkeletonOverhaul.Utilities;
using UnityEngine;
using VoiceChat;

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

    public override void OnPlayerSpawned(PlayerSpawnedEventArgs ev)
    {
        Scp3114BaseDisguise.LastTimeSpawnSet[ev.Player] = DateTime.UtcNow;
    }

    public override void OnPlayerSpawning(PlayerSpawningEventArgs ev)
    {
        if (ev.Role is not Scp3114Role role)
            return;

        var spawnPoint = Scp3114SpawnDisguise.TrySpawnDisguise(ev.Player, role);
        if (spawnPoint != null && ev.Role._spawnFlags.HasFlag(RoleSpawnFlags.UseSpawnpoint))
        {
            ev.SetSpawnpoint(spawnPoint.Value.pos, spawnPoint.Value.rot);
        }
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

        Scp3114InvisibilityAbility.Setup(ev.Player, role);
        Scp3114SpawnDisguise.LateUpdateSpawnDisguise(ev.Player, role);
    }

    public override void OnPlayerReceivingVoiceMessage(PlayerReceivingVoiceMessageEventArgs ev)
    {
        if (ev.Sender.Role != RoleTypeId.Scp3114)
            return;

        if (ev.Player.IsHuman)
        {
            if (ev.Sender.ReferenceHub.GetDisguiseFlags().HasAnyFlag(SkeletonOverhaulPlugin.Instance.Config.AllowToCommunicateWithHumansWhen))
            {
                ev.Message.Channel = VoiceChatChannel.Proximity;
            }
        }
    }

    public override void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        if (role.Disguised)
        {
            if (ev.Player.ReferenceHub.GetDisguiseFlags().HasAnyFlag(SkeletonOverhaulPlugin.Instance.Config.TakeDamageFromDisguisedFactionWhen))
            {
                if (ev.Attacker != null && ev.Attacker.Faction == role.CurIdentity.Ragdoll.Info.RoleType.GetFaction())
                {
                    ev.IsAllowed = false;
                    return;
                }
            }

            if (ev.Player.ReferenceHub.GetDisguiseFlags().HasAnyFlag(SkeletonOverhaulPlugin.Instance.Config.AllowEnragedAbilityWhen))
            {
                Scp3114EnragedAbility.OnTakenDamage(ev.Player, role);
            }
        }
        else
        {
            Scp3114InvisibilityAbility.OnPlayerHurting(ev.Player);
        }
    }

    public override void OnScp3114Disguising(Scp3114DisguisingEventArgs ev)
    {
        if (Scp3114InvisibilityAbility.IsActive(ev.Player))
        {
            ev.IsAllowed = false;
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

        Scp3114EnragedAbility.OnRevealed(ev.Player);
        Scp3114SpawnDisguise.DisposeRagdoll(role);
        if (role.SubroutineModule.TryGetSubroutine<Scp3114Disguise>(out var scp3114Disguise) &&
            SkeletonOverhaulPlugin.Instance.Config.RagdollCooldownAfterDisguiseSeconds > 0f)
        {
            scp3114Disguise.Cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.RagdollCooldownAfterDisguiseSeconds);
            scp3114Disguise.ServerSendRpc(true);
        }
    }


    public override void OnPlayerValidatedVisibility(PlayerValidatedVisibilityEventArgs ev)
    {
        if (ev.Target.RoleBase is not Scp3114Role role)
            return;

        if (!role.Disguised)
        {
            if (Scp3114InvisibilityAbility.IsActive(ev.Target) && ev.Target.Faction != ev.Player.Faction && ev.Player.IsAlive)
            {
                ev.IsVisible = false;
            }

            return;
        }

        if (!Scp3114BaseDisguise.LastTimeSpawnSet.TryGet(ev.Player, out var lastRoleSetTime))
            return;

        // Hide player when setting up Disguise
        if (DateTime.UtcNow < lastRoleSetTime.AddSeconds(0.5f))
        {
            ev.IsVisible = false;
        }
    }
}
