using HarmonyLib;
using LabApi.Features.Wrappers;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Ragdolls;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114DisguisePatch
{
    // Cache the original method.
    private static readonly MethodInfo ServerConvertNewInstruction =
        AccessTools.Method(typeof(Scp3114RagdollToBonesConverter), nameof(Scp3114RagdollToBonesConverter.ServerConvertNew));

    // Cache the replacement method.
    private static readonly MethodInfo ServerConvertNewInjection =
        AccessTools.Method(typeof(Scp3114DisguisePatch), nameof(ServerConvertNewInjected));

    [HarmonyPatch(typeof(Scp3114Disguise), nameof(Scp3114Disguise.ServerComplete))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Scp3114Disguise_ServerComplete_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Replace only the bones conversion call.
            if (instruction.Calls(ServerConvertNewInstruction))
            {
                yield return new CodeInstruction(OpCodes.Call, ServerConvertNewInjection);
                continue;
            }

            yield return instruction;
        }
    }

    private static void ServerConvertNewInjected(Scp3114Role role, DynamicRagdoll ragdoll)
    {
        if (SkeletonOverhaulPlugin.Instance.Config.HideRagdollOnDisguised)
        {
            // We cannot destroy it due to SCP-3114 disguise relying on a reference to the ragdoll, so just hide it.
            Ragdoll rd = Ragdoll.Get(ragdoll);
            if (rd != null)
            {
                rd.Freeze();
                rd.Position = Vector3.zero;
                rd.Scale = Vector3.zero;
                return;
            }
        }

        Scp3114RagdollToBonesConverter.ServerConvertNew(role, ragdoll);
    }
}