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
        __result = SkeletonOverhaulPlugin.Instance.Config.Scp3114Enabled;
    }

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.GetCombinedPreferencePoints))]
    [HarmonyPrefix]
    private static bool ScpSpawner_GetCombinedPreferencePoints_Prefix(ReferenceHub ply, RoleTypeId scp, List<RoleTypeId> otherScps, ref int __result)
    {
        if (PlayerRoleLoader.AllRoles[scp] is not ISpawnableScp { RespectPreferences: true })
        {
            __result = 0;
            return false;
        }

        int points = GetPreference(ply, scp);
        foreach (RoleTypeId other in otherScps)
            points -= GetPreference(ply, other);

        __result = points;
        return false;
    }

    private static int GetPreference(ReferenceHub ply, RoleTypeId scp)
    {
        if (scp == RoleTypeId.Scp3114)
            return DataManager.SkeletonOverhaulData.GetUserScp3114Preference(ply);

        if (ply.connectionToClient == null ||
            !ScpSpawnPreferences.Preferences.TryGetValue(ply.connectionToClient.connectionId, out var prefs))
            return 0;

        return prefs.Preferences.TryGetValue(scp, out int value) ? value : 0;
    }

    private static readonly MethodInfo GetSpawnChanceInstruction =
        AccessTools.Method(typeof(ISpawnableScp), nameof(ISpawnableScp.GetSpawnChance), [typeof(List<RoleTypeId>)]);

    private static readonly MethodInfo GetSpawnChanceInjection =
        AccessTools.Method(typeof(Scp3114RoleAssignmentPatch), nameof(GetSpawnChance));

    [HarmonyPatch(typeof(ScpSpawner), nameof(ScpSpawner.NextScp), MethodType.Getter)]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ScpSpawner_NextScp_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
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
        if (instance is not FpcStandardScp scp)
            return instance.GetSpawnChance(alreadySpawned);

        var allowed = SkeletonOverhaulPlugin.Instance.Config.Scp3114CanBeAssignedWith;
        if (allowed is null || allowed.Length == 0)
            return instance.GetSpawnChance(alreadySpawned);

        if (scp.RoleTypeId == RoleTypeId.Scp3114)
        {
            foreach (RoleTypeId other in alreadySpawned)
            {
                if (other == RoleTypeId.Scp3114)
                    continue;

                if (!allowed.Contains(other))
                    return 0f;
            }
        }
        else if (alreadySpawned.Contains(RoleTypeId.Scp3114))
        {
            if (!allowed.Contains(scp.RoleTypeId))
                return 0f;
        }

        return instance.GetSpawnChance(alreadySpawned);
    }
}