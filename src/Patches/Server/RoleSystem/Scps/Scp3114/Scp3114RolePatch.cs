using HarmonyLib;
using PlayerRoles.PlayableScps.Scp049;
using PlayerRoles.PlayableScps.Scp3114;
using System.Reflection;
using System.Reflection.Emit;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114RolePatch
{
    [HarmonyPatch(typeof(Scp3114Role), nameof(Scp3114Role.Awake))]
    [HarmonyPostfix]
    private static void Scp3114Role_Awake_Postfix(Scp3114Role __instance)
    {
        __instance._identity._disguiseDurationSeconds = SkeletonOverhaulPlugin.Instance.Config.DisguiseDurationSeconds;

        if (__instance.SubroutineModule.TryGetSubroutine<Scp3114Strangle>(out var scp3114Strangle))
        {
            scp3114Strangle._onKillCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnKillSeconds;
            scp3114Strangle._onReleaseCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnReleaseSeconds;
            scp3114Strangle._onInterruptedCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnInterruptedSeconds;
        }
    }

    private static readonly MethodInfo DurationGetterInstruction =
        AccessTools.PropertyGetter(typeof(RagdollAbilityBase<Scp3114Role>), "Duration");

    private static readonly MethodInfo DurationGetterInjection =
        AccessTools.Method(typeof(Scp3114RolePatch), nameof(GetDuration));

    [HarmonyPatch(typeof(Scp3114Disguise), nameof(Scp3114Disguise.OnProgressSet))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Scp3114Disguise_OnProgressSet_Transpiler(
        IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(DurationGetterInstruction))
            {
                yield return new CodeInstruction(OpCodes.Call, DurationGetterInjection);
                continue;
            }

            yield return instruction;
        }
    }

    private static float GetDuration(Scp3114Disguise instance)
    {
        return SkeletonOverhaulPlugin.Instance.Config.RagdollCooldownOnCancelSeconds;
    }
}
