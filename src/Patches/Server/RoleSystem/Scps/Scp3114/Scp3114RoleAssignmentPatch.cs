using HarmonyLib;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.RoleAssign;
using SkeletonOverhaul.Modules.Role.Scp3114;
using System.Reflection;
using System.Reflection.Emit;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114RoleAssignmentPatch
{
    [HarmonyPatch(typeof(Scp3114Role), nameof(Scp3114Role.EnableSpawning), MethodType.Getter)]
    [HarmonyPostfix]
    private static void Scp3114Role_EnableSpawning_Postfix(ref bool __result)
    {
        // Override whether SCP-3114 can be assigned based on the plugin configuration.
        __result = SkeletonOverhaulPlugin.Instance.Config.Scp3114Enabled;
    }

    // Delegate to vanilla's compiler-generated GetSyncedPreference local function.
    private static Func<ReferenceHub, RoleTypeId, int>? _vanillaGetSyncedPreference;

    // Cache the replacement method.
    private static readonly MethodInfo GetSyncedPreferenceInjection =
        AccessTools.Method(typeof(Scp3114RoleAssignmentPatch), nameof(GetSyncedPreference));

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.GetCombinedPreferencePoints))]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ScpSpawner_GetCombinedPreferencePoints_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Replace calls to vanilla's preference lookup with the wrapper below.
            if (IsSyncedPreferenceCall(instruction, out MethodInfo vanilla))
            {
                // Capture the vanilla method as a delegate the first time it is found,
                // so the wrapper can fall back to it for every role except SCP-3114.
                if (_vanillaGetSyncedPreference == null)
                {
                    _vanillaGetSyncedPreference =
                        (Func<ReferenceHub, RoleTypeId, int>)Delegate.CreateDelegate(typeof(Func<ReferenceHub, RoleTypeId, int>), vanilla);
                }

                yield return new CodeInstruction(OpCodes.Call, GetSyncedPreferenceInjection)
                {
                    labels = instruction.labels,
                    blocks = instruction.blocks,
                };

                continue;
            }

            yield return instruction;
        }
    }

    /// <summary>
    /// Determines whether an IL instruction is a call to vanilla's compiler-generated
    /// <c>GetSyncedPreference</c> local function inside <c>ScpSpawner.GetCombinedPreferencePoints</c>.
    /// </summary>
    /// <param name="instruction">The IL instruction to inspect.</param>
    /// <param name="method"> When this method returns <see langword="true"/>, the matched vanilla method; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the instruction calls the vanilla preference lookup; otherwise <see langword="false"/>.</returns>
    private static bool IsSyncedPreferenceCall(CodeInstruction instruction, out MethodInfo method)
    {
        if (instruction.opcode == OpCodes.Call &&
            instruction.operand is MethodInfo candidate &&
            candidate.Name.Contains("GetSyncedPreference"))
        {
            method = candidate;
            return true;
        }

        method = null!;
        return false;
    }

    private static int GetSyncedPreference(ReferenceHub ply, RoleTypeId scp)
    {
        // Only SCP-3114 reads from the plugin's data; everything else stays vanilla.
        if (scp == RoleTypeId.Scp3114)
        {
            if (Player.TryGet(ply.gameObject, out var player) &&
                Scp3114ServerSettings.Scp3114Preference.TryGet(player, out var pref))
            {
                return pref;
            }
            else
            {
                return 0;
            }
        }

        // Defer to the game's own lookup for all other SCPs.
        return _vanillaGetSyncedPreference!(ply, scp);
    }

    // Cache the original method.
    private static readonly MethodInfo GetSpawnChanceInstruction =
        AccessTools.Method(typeof(ISpawnableScp), nameof(ISpawnableScp.GetSpawnChance), [typeof(List<RoleTypeId>)]);

    // Cache the replacement method.
    private static readonly MethodInfo GetSpawnChanceInjection =
        AccessTools.Method(typeof(Scp3114RoleAssignmentPatch), nameof(GetSpawnChance));

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.NextScp), MethodType.Getter)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ScpSpawner_NextScp_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            // Replace calls to GetSpawnChance with the custom implementation.
            if (instruction.Calls(GetSpawnChanceInstruction))
            {
                yield return new CodeInstruction(OpCodes.Call, GetSpawnChanceInjection)
                {
                    labels = instruction.labels,
                    blocks = instruction.blocks,
                };
                continue;
            }
            yield return instruction;
        }
    }

    private static float GetSpawnChance(ISpawnableScp instance, List<RoleTypeId> alreadySpawned)
    {
        // Only apply the custom combination restrictions to standard SCP roles.
        if (instance is not FpcStandardScp scp)
            return instance.GetSpawnChance(alreadySpawned);

        // Retrieve the configured SCPs that can be assigned alongside SCP-3114.
        var allowed = SkeletonOverhaulPlugin.Instance.Config.Scp3114CanBeAssignedWith;
        if (allowed is null || allowed.Length == 0)
            return instance.GetSpawnChance(alreadySpawned);

        // When assigning SCP-3114, ensure every other selected SCP is allowed.
        if (scp.RoleTypeId == RoleTypeId.Scp3114)
        {
            foreach (RoleTypeId other in alreadySpawned)
            {
                // Ignore SCP-3114 itself when checking the other selected SCPs.
                if (other == RoleTypeId.Scp3114)
                    continue;

                // Disallow SCP-3114 if an already selected SCP is not in the allowed list.
                if (!allowed.Contains(other))
                    return 0f;
            }
        }
        // When another SCP is being assigned, check whether SCP-3114 was already selected.
        else if (alreadySpawned.Contains(RoleTypeId.Scp3114))
        {
            // Disallow the current SCP if it is not configured to spawn alongside SCP-3114.
            if (!allowed.Contains(scp.RoleTypeId))
                return 0f;
        }

        return instance.GetSpawnChance(alreadySpawned);
    }
}