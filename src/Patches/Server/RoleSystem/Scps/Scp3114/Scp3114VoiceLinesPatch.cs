using HarmonyLib;
using LabApi.Features.Wrappers;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Modules.Role.Scp3114.Ability;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal class Scp3114VoiceLinesPatch
{
    [HarmonyPatch(typeof(Scp3114VoiceLines), nameof(Scp3114VoiceLines.ServerPlayConditionally))]
    [HarmonyPrefix]
    private static bool Scp3114VoiceLines_ServerPlayConditionally_Prefix(Scp3114VoiceLines __instance)
    {
        var player = Player.Get(__instance.Owner);
        if (player == null)
            return true;

        // Prevent voice lines from playing while SCP-3114 is disguised.
        if (__instance.CastRole.Disguised)
        {
            return false;
        }

        // Prevent voice lines from playing while the invisibility ability is active.
        if (Scp3114InvisibilityAbility.IsActive(player))
        {
            return false;
        }

        return true;
    }
}