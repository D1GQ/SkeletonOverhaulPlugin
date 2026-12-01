using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Enums;
using SkeletonOverhaul.Modules.Role.Scp3114;
using UnityEngine;

namespace SkeletonOverhaul.Utilities;

internal static class SkeletonOverhaulUtils
{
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

        if (!VisionInformation.GetVisionInformation(observer, observerCam, targetPos, ModelWidth, maxDistance, false, false, 0, true).IsLooking)
            return false;

        Vector3 right = observerCam.TransformDirection(Vector3.right);

        foreach (Vector2 offset in BodyPoints)
        {
            Vector3 point = targetPos + offset.x * widthMultiplier * right + Vector3.up * offset.y;

            if (!Physics.Linecast(point, observerPos, VisionInformation.VisionLayerMask) &&
                !Physics.Linecast(targetPos, point, VisionInformation.VisionLayerMask))
                return true;
        }

        return false;
    }

    internal static DisguiseStateFlags GetDisguiseFlags(this ReferenceHub hub)
    {
        if (hub.roleManager.CurrentRole is not Scp3114Role role)
            return DisguiseStateFlags.Skeleton;

        if (!role.Disguised)
            return DisguiseStateFlags.Skeleton;

        if (role.CurIdentity.Ragdoll == null)
            return DisguiseStateFlags.Skeleton;

        if (role.CurIdentity.Ragdoll.Info.Nickname.Contains(Scp3114SpawnDisguise.SPAWN_DISGUISE_RAGDOLL_POSTFIX))
        {
            return DisguiseStateFlags.SpawnDisguise;
        }

        return DisguiseStateFlags.Disguise;
    }

    internal static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
    {
        if (gameObject.TryGetComponent<T>(out var component))
            return component;

        return gameObject.AddComponent<T>();
    }
}
