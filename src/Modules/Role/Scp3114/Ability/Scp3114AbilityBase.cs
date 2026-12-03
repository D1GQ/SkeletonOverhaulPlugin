using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using UnityEngine;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

/// <summary>
/// Base class for server side custom SCP-3114 abilities that live as a component.
/// </summary>
/// <typeparam name="T">The concrete ability type. Each closed type gets its own static lookup.</typeparam>
internal abstract class Scp3114AbilityBase<T> : MonoBehaviour where T : Scp3114AbilityBase<T>
{
    /// <summary>
    /// Maps players to their active ability instance.
    /// </summary>
    private static readonly PlayerItemLookup<T> AbilityLookup = new();

    /// <summary>
    /// Gets the player who owns this ability instance.
    /// </summary>
    protected Player Owner { get; private set; } = null!;

    /// <summary>
    /// Gets the SCP-3114 role this ability is attached to.
    /// </summary>
    protected Scp3114Role ScpRole { get; private set; } = null!;

    /// <summary>
    /// Attempts to get the ability instance of a player.
    /// </summary>
    internal static bool TryGet(Player player, out T ability)
    {
        return AbilityLookup.TryGet(player, out ability);
    }

    /// <summary>
    /// Creates the ability on the role's GameObject, replacing any previous instance of the same player.
    /// </summary>
    /// <returns>The new ability instance.</returns>
    protected static T Create(Player owner, Scp3114Role scpRole)
    {
        if (AbilityLookup.TryGet(owner, out var oldAbility))
        {
            DestroyImmediate(oldAbility);
            AbilityLookup.Remove(owner);
        }

        var ability = scpRole.gameObject.AddComponent<T>();
        ability.Owner = owner;
        ability.ScpRole = scpRole;
        ability.OnSetup();

        AbilityLookup[owner] = ability;
        return ability;
    }

    /// <summary>
    /// Called once right after the component is created and <see cref="Owner"/>/<see cref="ScpRole"/> are assigned.
    /// Subscribe to events and initialize cooldowns here.
    /// </summary>
    protected virtual void OnSetup() { }

    /// <summary>
    /// Called every frame on the server while the owner is still SCP-3114.
    /// </summary>
    protected virtual void OnTick() { }

    /// <summary>
    /// Called when the component is destroyed. Unsubscribe from events here.
    /// </summary>
    protected virtual void OnCleanup() { }

    private void Update()
    {
        if (!NetworkServer.active)
            return;

        // The owner left or is no longer SCP-3114, this ability has no reason to exist anymore.
        if (Owner == null || Owner.Role != RoleTypeId.Scp3114)
        {
            Destroy(this);
            return;
        }

        OnTick();
    }

    private void OnDestroy()
    {
        OnCleanup();

        if (Owner == null)
            return;

        if (AbilityLookup.TryGet(Owner, out var current) && ReferenceEquals(current, this))
        {
            AbilityLookup.Remove(Owner);
        }
    }
}