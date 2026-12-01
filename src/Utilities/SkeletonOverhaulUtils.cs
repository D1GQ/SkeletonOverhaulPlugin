
using PlayerRoles.PlayableScps;
using PlayerRoles.PlayableScps.Scp3114;
using SkeletonOverhaul.Enums;
using SkeletonOverhaul.Modules.Role.Scp3114;
using UnityEngine;

namespace SkeletonOverhaul.Utilities;

/// <summary>
/// Provides utility methods for Skeleton Overhaul functionality.
/// </summary>
internal static class SkeletonOverhaulUtils
{
    /// <summary>
    /// Defines the width of the player model used for visibility checks.
    /// </summary>
    private const float ModelWidth = 0.6f;

    /// <summary>
    /// Defines sample points around the target's body used for line-of-sight checks.
    /// </summary>
    private static readonly Vector2[] BodyPoints =
    [
        new(0f, 0f),
        new(0f, -0.5f),
        new(-0.25f, -0.5f),
        new(0.25f, -0.5f),
        new(0f, -1f),
    ];

    /// <summary>
    /// Determines whether an observer can see a target within a specified distance.
    /// </summary>
    /// <param name="observer">The player attempting to see the target.</param>
    /// <param name="target">The player being checked for visibility.</param>
    /// <param name="maxDistance">The maximum distance at which the target can be seen. Defaults to <c>30</c>.</param>
    /// <param name="widthMultiplier">The multiplier applied to the target's horizontal visibility bounds. Defaults to <c>1</c>.</param>
    /// <returns><see langword="true"/> if the target is visible to the observer; otherwise, <see langword="false"/>.</returns>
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

    /// <summary>
    /// Gets the disguise state flags representing the current state of an SCP-3114 player.
    /// </summary>
    /// <param name="hub">The player whose disguise state is being checked.</param>
    /// <returns>The player's current <see cref="DisguiseStateFlags"/>.</returns>
    internal static DisguiseStateFlags GetDisguiseFlags(this ReferenceHub hub)
    {
        if (hub.roleManager.CurrentRole is not Scp3114Role role)
            return DisguiseStateFlags.None;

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

    /// <summary>
    /// Gets an existing component of the specified type or adds one if it does not exist.
    /// </summary>
    /// <typeparam name="T">The type of component to retrieve or add.</typeparam>
    /// <param name="gameObject">The GameObject to search for or attach the component to.</param>
    /// <returns>The existing or newly added component.</returns>
    internal static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component
    {
        if (gameObject.TryGetComponent<T>(out var component))
            return component;

        return gameObject.AddComponent<T>();
    }

    /// <summary>
    /// Determines whether any of the specified flags are present.
    /// </summary>
    /// <param name="value">The current flags.</param>
    /// <param name="flags">The flags to check for.</param>
    /// <returns>
    /// <see langword="true"/> if at least one specified flag is present; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    public static bool HasAnyFlag(this Enum value, Enum flags)
    {
        return (Convert.ToUInt64(value) & Convert.ToUInt64(flags)) != 0;
    }
}
