using InventorySystem;
using LabApi.Features.Extensions;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

internal static class Scp3114SpawnDisguise
{
    internal const string SPAWN_DISGUISE_RAGDOLL_POSTFIX = "<size=0>INITIAL-DISGUISE</size>";

    internal static (Vector3 pos, float rot)? TrySpawnDisguise(Player player, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.StartDisguised)
            return null;

        if (Random.Range(0f, 100f) >= SkeletonOverhaulPlugin.Instance.Config.StartDisguisedChancePercent)
            return null;

        RoleTypeId roleTypeId = Random.value > 0.5 ? RoleTypeId.ClassD : RoleTypeId.Scientist;

        Ragdoll? body = Ragdoll.SpawnRagdoll(roleTypeId, Vector3.zero, player.Rotation, new Scp3114DamageHandler { StartingRagdoll = true }, player.Nickname + SPAWN_DISGUISE_RAGDOLL_POSTFIX);
        if (body == null)
            return null;

        body.Freeze();
        scp3114Role.CurIdentity.Ragdoll = body.Base;
        scp3114Role.CurIdentity.Status = Scp3114Identity.DisguiseStatus.Active;
        scp3114Role._identity.RemainingDuration.Trigger(SkeletonOverhaulPlugin.Instance.Config.StartDisguiseDurationSeconds);

        if (roleTypeId.TryGetRandomSpawnPoint(out Vector3 position, out float rotation))
        {
            return (position, rotation);
        }

        return null;
    }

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

    internal static void DisposeRagdoll(Scp3114Role scp3114Role)
    {
        var ragdoll = scp3114Role.CurIdentity.Ragdoll;
        if (ragdoll != null && ragdoll.Info.Nickname.Contains(SPAWN_DISGUISE_RAGDOLL_POSTFIX))
        {
            NetworkServer.Destroy(ragdoll.gameObject);
        }
    }
}
