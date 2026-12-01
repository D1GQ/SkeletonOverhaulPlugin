using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Utilities;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114DoorPermissionPatch
{
    [HarmonyPatch(typeof(Scp3114Role), nameof(Scp3114Role.GetPermissions))]
    [HarmonyPostfix]
    private static void Scp3114Role_EnableSpawning_Postfix(Scp3114Role __instance, ref DoorPermissionFlags __result)
    {
        if (__instance.Disguised && __instance.TryGetOwner(out var hub) && Player.TryGet(hub.gameObject, out var player))
        {
            if (!SkeletonOverhaulPlugin.Instance.Config.RestrictDoorAccessWhen.HasFlag(hub.GetDisguiseFlags()))
                return;

            if (player.CurrentItem == null || player.CurrentItem.Base is not IDoorPermissionProvider)
            {
                __result = DoorPermissionFlags.None;
            }
        }
    }
}
