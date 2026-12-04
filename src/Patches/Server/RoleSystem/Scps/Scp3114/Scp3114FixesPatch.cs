using CustomPlayerEffects;
using HarmonyLib;
using MEC;
using Mirror;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Ragdolls;
using System.Reflection;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114FixesPatch
{
    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.ServerUpdateTarget))]
    [HarmonyPrefix]
    private static bool Scp3114Strangle_ServerUpdateTarget_Prefix(Scp3114Strangle __instance)
    {
        if (__instance.SyncTarget == null)
            return false;

        ReferenceHub target = __instance.SyncTarget.Value.Target;

        // Target is alive and still has an FPC role: let vanilla run.
        if (target != null && target.roleManager.CurrentRole is IFpcRole)
            return true;

        // Otherwise release the target properly instead of throwing every frame.
        ReleaseTarget(__instance);
        return false;
    }

    private static void ReleaseTarget(Scp3114Strangle strangle)
    {
        strangle._syncTarget = null;
        strangle._rpcType = Scp3114Strangle.RpcType.OutOfRange;
        strangle.ServerSendRpc(true);
    }

    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.SyncTarget), MethodType.Setter)]
    [HarmonyPostfix]
    private static void Scp3114Strangle_SyncTarget_Postfix(Scp3114Strangle __instance, Scp3114Strangle.StrangleTarget? value)
    {
        // Only interesting on the server, when a target was being SET not cleared, and the setter did
        // not actually store it _syncTarget still null, a LabApi handler cancelled StrangleStarting.
        if (!NetworkServer.active || value == null || __instance._syncTarget != null)
            return;

        ReferenceHub victim = value.Value.Target;
        if (victim == null)
            return;

        // ProcessAttackRequest enables the Strangled effect on the victim before SyncTarget is assigned.
        // If a LabApi handler cancels StrangleStarting the setter returns early and the effect stays on forever.
        victim.playerEffectsController.DisableEffect<Strangled>();
    }

    [HarmonyPatch(typeof(Scp3114History), nameof(Scp3114History.OnStatusChanged))]
    [HarmonyPrefix]
    private static bool Scp3114History_OnStatusChanged_Prefix(Scp3114History __instance)
    {
        return IsHistoryValid(__instance);
    }

    private static bool IsHistoryValid(Scp3114History history)
    {
        int index = history._historyIndex;
        var all = Scp3114History.RoundOverallHistory;
        return index >= 0 && index < all.Count && all[index].History != null;
    }

    [HarmonyPatch(typeof(Scp3114History), nameof(Scp3114History.ResetObject))]
    [HarmonyFinalizer]
    private static Exception? Scp3114History_ResetObject_Finalizer(Scp3114History __instance, Exception __exception)
    {
        if (__exception == null)
            return null;

        try
        {
            __instance.CastRole.CurIdentity.OnStatusChanged -= __instance.OnStatusChanged;
        }
        catch { }

        return null;
    }

    // The vanilla handler sends the RPC the moment the hub is added. That RPC contains a NetworkBehaviour
    // reference to the stolen ragdoll, the client may not have spawned it yet, so it reads null while the
    // status is Active (skeleton visible / broken disguise model).
    // We replace the immediate send with a delayed one that waits until the client is ready.
    [HarmonyPatch(typeof(Scp3114Identity), nameof(Scp3114Identity.OnPlayerAdded))]
    [HarmonyPrefix]
    private static bool Scp3114Identity_OnPlayerAdded_Prefix(Scp3114Identity __instance, ReferenceHub player)
    {
        if (NetworkServer.active)
            Timing.RunCoroutine(CoSendIdentityWhenReady(__instance, player), __instance.Role.gameObject);

        // never run the vanilla immediate send
        return false;
    }

    private static IEnumerator<float> CoSendIdentityWhenReady(Scp3114Identity identity, ReferenceHub hub)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            yield return Timing.WaitForSeconds(0.5f);

            // Either side was destroyed while we waited.
            if (identity == null || hub == null)
                yield break;

            // The role was pooled/reset or lost its owner.
            if (identity.Role == null || identity.Role.Pooled || !identity.Role.TryGetOwner(out _))
                yield break;

            // Ready = connection ready AND the stolen ragdoll is spawned, so the client can resolve it.
            NetworkConnectionToClient? conn = hub.connectionToClient;
            BasicRagdoll? ragdoll = identity.CurIdentity.Ragdoll;
            if (conn == null || !conn.isReady || (ragdoll != null && ragdoll.netId == 0))
                continue;

            identity.ServerSendRpc(hub);
            yield break;
        }
    }

    // _prevUnitIds is only ever added to. Clear it when the ability is reset so a
    // pooled role instance does not carry entries over to the next player.
    [HarmonyPatch(typeof(Scp3114Disguise), nameof(Scp3114Disguise.ResetObject))]
    [HarmonyPostfix]
    private static void Scp3114Disguise_ResetObject_Postfix(Scp3114Disguise __instance)
    {
        __instance._prevUnitIds.Clear();
    }

    // Also prune during the round, every time a ragdoll is created, drop entries whose ragdoll was destroyed.
    [HarmonyPatch(typeof(Scp3114Disguise), nameof(Scp3114Disguise.ServerOnRagdollCreated))]
    [HarmonyPostfix]
    private static void Scp3114Disguise_ServerOnRagdollCreated_Postfix(Scp3114Disguise __instance)
    {
        var dead = new List<BasicRagdoll>();
        foreach (BasicRagdoll key in __instance._prevUnitIds.Keys)
        {
            if (key == null)
                dead.Add(key!);
        }

        foreach (BasicRagdoll key in dead)
            __instance._prevUnitIds.Remove(key);
    }

    // Mirror disconnects the sender when an exception escapes a Cmd handler. The ServerProcessCmd methods
    // below are those handlers, so we wrap them with a finalizer that swallows the exception.
    [HarmonyPatch]
    internal static class Scp3114CommandFinalizerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Scp3114Strangle), nameof(Scp3114Strangle.ServerProcessCmd));
            yield return AccessTools.Method(typeof(Scp3114Dance), nameof(Scp3114Dance.ServerProcessCmd));
            yield return AccessTools.Method(typeof(Scp3114Reveal), nameof(Scp3114Reveal.ServerProcessCmd));
        }

        [HarmonyFinalizer]
        private static Exception? Finalizer(PlayerRoles.Subroutines.SubroutineBase __instance, MethodBase __originalMethod, Exception __exception)
        {
            if (__exception == null)
                return null;

            // A throw mid strangle can leave a half set target. Reset it so the state stays consistent.
            if (__instance is Scp3114Strangle strangle)
            {
                try
                {
                    strangle.SyncTarget = null;

                    if (strangle._syncTarget != null)
                        strangle._syncTarget = null; // force it if a LabApi handler cancelled the abort
                }
                catch { }
            }

            return null;
        }
    }
}