using HarmonyLib;
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp3114;
using UnityEngine;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114StranglePatch
{
    [HarmonyPatch(typeof(Scp3114Strangle), nameof(Scp3114Strangle.ServerUpdateTarget))]
    [HarmonyPostfix]
    private static void Scp3114Strangle_ServerUpdateTarget_Postfix(Scp3114Strangle __instance)
    {
        if (!CanSee(__instance.Owner, __instance.SyncTarget!.Value.Target))
        {
            __instance.SyncTarget = null;
            __instance._rpcType = Scp3114Strangle.RpcType.OutOfRange;
            __instance.ServerSendRpc(true);
        }
    }

    private const float ModelWidth = 0.6f;

    private static readonly Vector2[] BodyPoints =
    [
        new(0f, 0f),
        new(0f, -0.5f),
        new(-0.25f, -0.5f),
        new(0.25f, -0.5f),
        new(0f, -1f),
    ];

    internal static bool CanSee(ReferenceHub observer, ReferenceHub target, float maxDistance = 30f, float widthMultiplier = 1f)
    {
        if (observer == target)
            return false;

        Transform observerCam = observer.PlayerCameraReference;
        Vector3 observerPos = observerCam.position;
        Vector3 targetPos = target.PlayerCameraReference.position;

        if ((targetPos - observerPos).sqrMagnitude > maxDistance * maxDistance)
            return false;

        if (!VisionInformation.GetVisionInformation(observer, observerCam, targetPos,
                ModelWidth, maxDistance, false, false, 0, true).IsLooking)
            return false;

        int mask = VisionInformation.VisionLayerMask;
        Vector3 right = default;
        bool hasRight = false;

        Vector2[] points = BodyPoints;
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 o = points[i];

            if (o.x == 0f && o.y == 0f)
            {
                if (!Physics.Linecast(targetPos, observerPos, mask, QueryTriggerInteraction.Ignore))
                    return true;

                continue;
            }

            if (!hasRight)
            {
                right = observerCam.right;
                hasRight = true;
            }

            Vector3 point = targetPos + o.x * widthMultiplier * right + Vector3.up * o.y;

            if (Physics.Linecast(point, observerPos, mask, QueryTriggerInteraction.Ignore))
                continue;

            if (!Physics.Linecast(targetPos, point, mask, QueryTriggerInteraction.Ignore))
                return true;
        }

        return false;
    }
}