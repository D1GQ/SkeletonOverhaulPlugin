using InventorySystem;
using LabApi.Events.Handlers;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

/// <summary>
/// Handles the creation, initialization, and cleanup of SCP-3114 spawn disguises.
/// </summary>
internal static class Scp3114SpawnDisguise
{
    /// <summary>
    /// A unique nickname suffix used to identify ragdolls created as initial spawn disguises.
    /// </summary>
    internal const string SPAWN_DISGUISE_RAGDOLL_POSTFIX = "<size=0>INITIAL-DISGUISE</size>";

    /// <summary>
    /// Subscribes to the events required to create and finalize spawn disguises.
    /// </summary>
    internal static void Initialize()
    {
        PlayerEvents.Left += OnPlayerLeft; ;
        PlayerEvents.Spawning += OnPlayerSpawning;
        PlayerEvents.ChangingRole += OnPlayerChangingRole;
        PlayerEvents.ChangedRole += OnPlayerChangedRole;
        Scp3114Events.Revealed += OnScp3114Revealed;
    }

    /// <summary>
    /// Unsubscribes from the events registered by <see cref="Initialize"/>.
    /// </summary>
    internal static void Uninitialize()
    {
        PlayerEvents.Left -= OnPlayerLeft; ;
        PlayerEvents.Spawning -= OnPlayerSpawning;
        PlayerEvents.ChangingRole -= OnPlayerChangingRole;
        PlayerEvents.ChangedRole -= OnPlayerChangedRole;
        Scp3114Events.Revealed -= OnScp3114Revealed;
    }

    /// <summary>
    /// Destroys the spawn disguise ragdoll when a player playing as SCP-3114 leaves the server.
    /// </summary>
    /// <param name="ev">The player left event arguments.</param>
    private static void OnPlayerLeft(LabApi.Events.Arguments.PlayerEvents.PlayerLeftEventArgs ev)
    {
        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        DisposeRagdoll(role);
    }

    /// <summary>
    /// Creates a spawn disguise for a spawning SCP-3114 player and, when the role uses spawnpoints,
    /// overrides the spawn position to the disguised role's spawn point.
    /// </summary>
    /// <param name="ev">The player spawning event arguments.</param>
    private static void OnPlayerSpawning(LabApi.Events.Arguments.PlayerEvents.PlayerSpawningEventArgs ev)
    {
        if (ev.Role is not Scp3114Role role)
            return;

        var spawnPoint = TrySpawnDisguise(ev.Player, role);
        if (spawnPoint != null && ev.Role._spawnFlags.HasFlag(RoleSpawnFlags.UseSpawnpoint))
        {
            ev.SetSpawnpoint(Vector3.zero, spawnPoint.Value.rot);

            Timing.CallDelayed(0.1f, () =>
            {
                if (role == null)
                    return;

                ev.Player.Position = spawnPoint.Value.pos;
                role.FpcModule.MouseLook.CurrentHorizontal = spawnPoint.Value.rot;
            });
        }
    }

    /// <summary>
    /// Destroys the spawn disguise ragdoll when a player is changing away from the SCP-3114 role.
    /// </summary>
    /// <param name="ev">The player changing role event arguments.</param>
    private static void OnPlayerChangingRole(LabApi.Events.Arguments.PlayerEvents.PlayerChangingRoleEventArgs ev)
    {
        if (ev.OldRole is not Scp3114Role role)
            return;

        DisposeRagdoll(role);
    }


    /// <summary>
    /// Finalizes the spawn disguise once the player has fully changed to SCP-3114.
    /// </summary>
    /// <param name="ev">The player changed role event arguments.</param>
    private static void OnPlayerChangedRole(LabApi.Events.Arguments.PlayerEvents.PlayerChangedRoleEventArgs ev)
    {
        if (ev.NewRole is not Scp3114Role role)
            return;

        FinalizeSpawnDisguise(ev.Player, role);
    }

    /// <summary>
    /// Destroys the spawn disguise ragdoll once SCP-3114 reveals itself.
    /// </summary>
    /// <param name="ev">The SCP-3114 revealed event arguments.</param>
    private static void OnScp3114Revealed(LabApi.Events.Arguments.Scp3114Events.Scp3114RevealedEventArgs ev)
    {
        if (ev.Player.RoleBase is not Scp3114Role role)
            return;

        DisposeRagdoll(role);
    }

    /// <summary>
    /// Attempts to create an initial disguise for an SCP-3114 player and determine a spawn position.
    /// </summary>
    /// <param name="player">The SCP-3114 player receiving the disguise.</param>
    /// <param name="scp3114Role">The SCP-3114 role whose identity will be assigned the disguise.</param>
    /// <returns>A tuple containing the spawn position and rotation if successful; otherwise, <see langword="null"/>.</returns>
    private static (Vector3 pos, float rot)? TrySpawnDisguise(Player player, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.StartDisguised)
            return null;

        if (Random.Range(0f, 100f) >= SkeletonOverhaulPlugin.Instance.Config.StartDisguisedChancePercent)
            return null;

        RoleTypeId roleTypeId = Random.value > 0.5 ? RoleTypeId.ClassD : RoleTypeId.Scientist;

        if (!roleTypeId.TryGetRandomSpawnPoint(out Vector3 position, out float rotation))
            return null;

        Ragdoll? body = Ragdoll.SpawnRagdoll(roleTypeId, Vector3.zero, Quaternion.Euler(0f, rotation, 0f),
            new Scp3114DamageHandler { StartingRagdoll = true }, player.Nickname + SPAWN_DISGUISE_RAGDOLL_POSTFIX, Vector3.zero);

        if (body == null)
            return null;

        body.Freeze();
        scp3114Role.CurIdentity.Ragdoll = body.Base;
        scp3114Role.CurIdentity.Status = Scp3114Identity.DisguiseStatus.Active;
        scp3114Role._identity.RemainingDuration.Trigger(SkeletonOverhaulPlugin.Instance.Config.StartDisguiseDurationSeconds);

        return (position, rotation);
    }

    /// <summary>
    /// Performs delayed initialization of an SCP-3114 spawn disguise, resending its identity
    /// and granting the disguised role's loadout.
    /// </summary>
    /// <param name="player">The SCP-3114 player whose spawn disguise is being initialized.</param>
    /// <param name="scp3114Role">The SCP-3114 role containing the current disguise identity.</param>
    private static void FinalizeSpawnDisguise(Player player, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.StartDisguised)
            return;

        Scp3114BaseDisguise.ResendScp3114Disguise(player);

        if (scp3114Role.CurIdentity.Ragdoll != null &&
            scp3114Role.CurIdentity.Ragdoll.Info.RoleType.TryGetRoleTemplate(out PlayerRoleBase template))
        {
            InventoryItemProvider.ServerGrantLoadout(player.ReferenceHub, template);
        }
    }

    /// <summary>
    /// Destroys the ragdoll associated with an SCP-3114 spawn disguise, if one exists.
    /// </summary>
    /// <param name="scp3114Role">The SCP-3114 role whose spawn disguise ragdoll should be destroyed.</param>
    private static void DisposeRagdoll(Scp3114Role scp3114Role)
    {
        var ragdoll = scp3114Role.CurIdentity.Ragdoll;
        if (ragdoll != null && ragdoll.Info.Nickname.Contains(SPAWN_DISGUISE_RAGDOLL_POSTFIX))
        {
            scp3114Role.Disguised = false;
            scp3114Role.CurIdentity.Ragdoll = null;
            NetworkServer.Destroy(ragdoll.gameObject);
            scp3114Role._identity.ServerResendIdentity();
        }
    }
}
