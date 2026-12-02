using HarmonyLib;
using MEC;
using PlayerRoles.PlayableScps.Scp049;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.PlayableScps.Subroutines;
using PlayerStatsSystem;
using SkeletonOverhaul.Enums;
using System.Reflection;
using System.Reflection.Emit;
using static PlayerRoles.PlayableScps.Scp3114.Scp3114DamageHandler;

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

    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.SpawnObject))]
    [HarmonyPostfix]
    private static void Scp3114Strangle_SpawnObject_Postfix(Scp3114Strangle __instance)
    {
        // Start with "no override" so the configured window duration is used.
        __instance._maxKeyHoldTime = float.MinValue;

        // In Always mode there is no window to wait for.
        if (SkeletonOverhaulPlugin.Instance.Config.StrangleWindowBehavior == StrangleWindowType.Always)
        {
            Timing.CallDelayed(0.5f, () =>
            {
                if (__instance == null)
                    return;

                __instance._rpcType = Scp3114Strangle.RpcType.StrangleTimer;
                __instance.ServerSendRpc(true);
            });
        }
    }

    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.CheckStrangleTimer))]
    [HarmonyPrefix]
    private static void Scp3114Strangle_CheckStrangleTimer_Prefix(Scp3114Strangle __instance)
    {
        if (SkeletonOverhaulPlugin.Instance.Config.StrangleWindowBehavior != StrangleWindowType.Always)
            return;

        if (!__instance._wasDisguised && __instance.CastRole.CurIdentity.Status == Scp3114Identity.DisguiseStatus.Active)
        {
            // Override duration = 0 so the timer is triggered with 0 seconds
            __instance._maxKeyHoldTime = 0f;
            __instance._rpcType = Scp3114Strangle.RpcType.StrangleTimer;
            __instance.ServerSendRpc(true);

            // Back to "no override" for later RPCs.
            __instance._maxKeyHoldTime = float.MinValue;
        }
    }

    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.OnAnyPlayerDied))]
    [HarmonyPostfix]
    private static void Scp3114Strangle_OnAnyPlayerDied_Postfix(Scp3114Strangle __instance, ReferenceHub deadPly, DamageHandlerBase handler)
    {
        // Only care about deaths caused by SCP-3114 damage handlers.
        if (handler is not Scp3114DamageHandler scp3114DamageHandler)
        {
            return;
        }

        // Ignore kills made by a different SCP-3114 player.
        if (scp3114DamageHandler.Attacker.Hub != __instance.Owner)
        {
            return;
        }

        switch (SkeletonOverhaulPlugin.Instance.Config.StrangleWindowBehavior)
        {
            case StrangleWindowType.ClearOnStrangleKill:
                {
                    // Only strangle kills close the window.
                    if (scp3114DamageHandler.Subtype == HandlerType.Strangulation)
                    {
                        // Override duration = 0 so the timer is triggered with 0 seconds
                        __instance._maxKeyHoldTime = 0f;
                        __instance._rpcType = Scp3114Strangle.RpcType.StrangleTimer;
                        __instance.ServerSendRpc(true);

                        // Back to "no override" for later RPCs.
                        __instance._maxKeyHoldTime = float.MinValue;
                    }
                }
                break;
            case StrangleWindowType.ClearOnAnyKill:
                {
                    // Override duration = 0 so the timer is triggered with 0 seconds
                    __instance._maxKeyHoldTime = 0f;
                    __instance._rpcType = Scp3114Strangle.RpcType.StrangleTimer;
                    __instance.ServerSendRpc(true);

                    // Back to "no override" for later RPCs.
                    __instance._maxKeyHoldTime = float.MinValue;
                }
                break;
        }
    }

    // Cache the original method.
    private static readonly MethodInfo TriggerRpcCooldownInstruction =
        AccessTools.Method(typeof(Scp3114Strangle), nameof(Scp3114Strangle.TriggerRpcCooldown));

    // Cache the replacement method.
    private static readonly MethodInfo TriggerRpcCooldownInjection =
        AccessTools.Method(typeof(Scp3114RolePatch), nameof(TriggerRpcCooldownInjected));

    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.ServerWriteRpc))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Scp3114Strangle_ServerWriteRpc_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Swap the vanilla TriggerRpcCooldown call for ours.
            if (instruction.Calls(TriggerRpcCooldownInstruction))
            {
                yield return new CodeInstruction(OpCodes.Call, TriggerRpcCooldownInjection);
                continue;
            }

            yield return instruction;
        }
    }

    private static void TriggerRpcCooldownInjected(Scp3114Strangle instance, Scp3114Strangle.RpcType rpcType)
    {
        if (rpcType == Scp3114Strangle.RpcType.StrangleTimer)
        {
            // An override was set by one of the patches above
            if (instance._maxKeyHoldTime != float.MinValue)
            {
                instance.StrangleTimer.Trigger(instance._maxKeyHoldTime);
                return;
            }

            // Always: start a window that effectively never ends.
            if (SkeletonOverhaulPlugin.Instance.Config.StrangleWindowBehavior == StrangleWindowType.Always)
            {
                instance.StrangleTimer.Trigger(float.MaxValue);
                return;
            }

            // use the configured duration.
            instance.StrangleTimer.Trigger(SkeletonOverhaulPlugin.Instance.Config.StrangleWindowSeconds);
            return;
        }

        instance.TriggerRpcCooldown(rpcType);
    }
}