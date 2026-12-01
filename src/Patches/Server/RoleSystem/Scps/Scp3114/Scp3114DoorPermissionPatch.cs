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
    private static void Scp3114Role_GetPermissions_Postfix(Scp3114Role __instance, ref DoorPermissionFlags __result)
    {
        // Only apply the restriction when the SCP-3114 is disguised and its owner can be resolved.
        if (__instance.Disguised && __instance.TryGetOwner(out var hub) && Player.TryGet(hub.gameObject, out var player))
        {
            // Check whether the current disguise type is configured to have its door access restricted.
            if (!hub.GetDisguiseFlags().HasAnyFlag(SkeletonOverhaulPlugin.Instance.Config.RestrictDoorAccessWhen))
                return;

            // Check whether the player is holding an item that provides door permissions.
            // If not, revoke all door permissions granted by the original method.
            if (player.CurrentItem == null || player.CurrentItem.Base is not IDoorPermissionProvider)
            {
                __result = DoorPermissionFlags.None;
            }
        }
    }
}