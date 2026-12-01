
using InventorySystem;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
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
    /// Attempts to create an initial disguise for an SCP-3114 player and determine a spawn position.
    /// </summary>
    /// <param name="player">The SCP-3114 player receiving the disguise.</param>
    /// <param name="scp3114Role">The SCP-3114 role whose identity will be assigned the disguise.</param>
    /// <returns>A tuple containing the spawn position and rotation if successful; otherwise, <see langword="null"/>.</returns>
    internal static (Vector3 pos, float rot)? TrySpawnDisguise(Player player, Scp3114Role scp3114Role)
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
    internal static void LateUpdateSpawnDisguise(Player player, Scp3114Role scp3114Role)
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
    internal static void DisposeRagdoll(Scp3114Role scp3114Role)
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
