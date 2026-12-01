using HarmonyLib;
using PlayerRoles;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.RoleAssign;
using SkeletonOverhaul.Data;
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

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.GetCombinedPreferencePoints))]
    [HarmonyPrefix]
    private static bool ScpSpawner_GetCombinedPreferencePoints_Prefix(ReferenceHub ply, RoleTypeId scp, List<RoleTypeId> otherScps, ref int __result)
    {
        // Ignore preference points for SCPs that do not respect player preferences.
        if (PlayerRoleLoader.AllRoles[scp] is not ISpawnableScp { RespectPreferences: true })
        {
            __result = 0;
            return false;
        }

        // Calculate the selected SCP's preference and subtract the preferences
        // for all other SCPs already selected for this round.
        int points = GetPreference(ply, scp);
        foreach (RoleTypeId other in otherScps)
            points -= GetPreference(ply, other);

        __result = points;
        return false;
    }

    private static int GetPreference(ReferenceHub ply, RoleTypeId scp)
    {
        // Retrieve SCP-3114's preference from the plugin's custom player data.
        if (scp == RoleTypeId.Scp3114)
            return DataManager.SkeletonOverhaulData.GetUserScp3114Preference(ply);

        // Return zero when the player has no client connection or no saved preferences.
        if (ply.connectionToClient == null ||
            !ScpSpawnPreferences.Preferences.TryGetValue(ply.connectionToClient.connectionId, out var prefs))
            return 0;

        // Retrieve the player's preference for the specified SCP, defaulting to zero.
        return prefs.Preferences.TryGetValue(scp, out int value) ? value : 0;
    }

    // Cache the original GetSpawnChance method used by the SCP selection process.
    private static readonly MethodInfo GetSpawnChanceInstruction =
        AccessTools.Method(typeof(ISpawnableScp), nameof(ISpawnableScp.GetSpawnChance), [typeof(List<RoleTypeId>)]);

    // Cache the replacement method that applies the configured SCP combination restrictions.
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