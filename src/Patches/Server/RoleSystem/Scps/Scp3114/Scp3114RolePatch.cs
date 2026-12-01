using HarmonyLib;
using PlayerRoles.PlayableScps.Scp049;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.PlayableScps.Subroutines;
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
        // Override the default disguise duration with the configured value.
        __instance._identity._disguiseDurationSeconds = SkeletonOverhaulPlugin.Instance.Config.DisguiseDurationSeconds;

        // Override the strangle cooldowns when the strangle subroutine is available.
        if (__instance.SubroutineModule.TryGetSubroutine<Scp3114Strangle>(out var scp3114Strangle))
        {
            scp3114Strangle._onKillCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnKillSeconds;
            scp3114Strangle._onReleaseCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnReleaseSeconds;
            scp3114Strangle._onInterruptedCooldown = SkeletonOverhaulPlugin.Instance.Config.StrangleCooldownOnInterruptedSeconds;
        }
    }

    // Cache the original Duration getter used by the disguise progress method.
    private static readonly MethodInfo DurationGetterInstruction =
        AccessTools.PropertyGetter(typeof(RagdollAbilityBase<Scp3114Role>), "Duration");

    // Cache the replacement method that supplies the configured cooldown duration.
    private static readonly MethodInfo DurationGetterInjection =
        AccessTools.Method(typeof(Scp3114RolePatch), nameof(GetDuration));

    [HarmonyPatch(typeof(Scp3114Disguise), nameof(Scp3114Disguise.OnProgressSet))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Scp3114Disguise_OnProgressSet_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Replace calls to the original Duration getter with the custom duration method.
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

    // Cache the original DamageAmount getter.
    private static readonly MethodInfo DamageAmountGetterInstruction =
        AccessTools.PropertyGetter(typeof(ScpAttackAbilityBase<Scp3114Role>), nameof(ScpAttackAbilityBase<Scp3114Role>.DamageAmount));

    // Cache the replacement method.
    private static readonly MethodInfo DamageAmountGetterInjection =
        AccessTools.Method(typeof(Scp3114RolePatch), nameof(GetSlapDamage));

    [HarmonyPatch(typeof(Scp3114Slap), nameof(Scp3114Slap.DamagePlayers))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Scp3114Slap_DamagePlayers_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Replace the original DamageAmount getter with the configured damage value.
            if (instruction.Calls(DamageAmountGetterInstruction))
            {
                yield return new CodeInstruction(OpCodes.Call, DamageAmountGetterInjection);
                continue;
            }

            yield return instruction;
        }
    }

    private static float GetSlapDamage(Scp3114Slap instance)
    {
        return SkeletonOverhaulPlugin.Instance.Config.SlapDamageDealt;
    }
}