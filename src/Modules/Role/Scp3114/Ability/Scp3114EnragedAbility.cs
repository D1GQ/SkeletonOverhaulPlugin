
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Subroutines;
using SkeletonOverhaul.Utilities;
using UnityEngine;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

/// <summary>
/// Implements the SCP-3114 enraged ability, allowing players to become enraged after taking damage and revealing themselves within a limited time window.
/// </summary>
internal sealed class Scp3114EnragedAbility : MonoBehaviour
{
    /// <summary>
    /// Tracks active enraged abilities associated with their respective players.
    /// </summary>
    private static readonly PlayerItemLookup<Scp3114EnragedAbility> AbilityLookup = new();

    /// <summary>
    /// Tracks the reveal window during which the player can activate the enraged ability.
    /// </summary>
    private readonly AbilityCooldown _revealWindow = new();

    /// <summary>
    /// Gets or sets the player who owns this ability instance.
    /// </summary>
    private Player _owner = null!;

    /// <summary>
    /// Gets whether the reveal window is currently open.
    /// </summary>
    private bool IsWindowOpen => !_revealWindow.IsReady;

    /// <summary>
    /// Gets whether the owner is currently enraged.
    /// </summary>
    private bool IsEnraged => IsActive(_owner);

    /// <summary>
    /// Initializes the enraged ability for an SCP-3114 player.
    /// </summary>
    /// <param name="owner">The player who owns the ability.</param>
    /// <param name="scp3114Role">The SCP-3114 role to which the ability component is attached.</param>
    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        var ability = scp3114Role.gameObject.GetOrAddComponent<Scp3114EnragedAbility>();
        ability._owner = owner;
        ability._revealWindow.Clear();
        AbilityLookup[owner] = ability;
    }

    /// <summary>
    /// Determines whether a player is currently affected by the enraged effect while playing as SCP-3114.
    /// </summary>
    /// <param name="player">The player whose enraged state is being checked.</param>
    /// <returns><see langword="true"/> if the player is SCP-3114 and has the Invigorated effect enabled; otherwise, <see langword="false"/>.</returns>
    internal static bool IsActive(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return false;

        if (player.TryGetEffect<Invigorated>(out var effect))
            return effect.IsEnabled;

        return false;
    }

    /// <summary>
    /// Opens a temporary reveal window when an SCP-3114 player takes damage.
    /// </summary>
    /// <param name="player">The player who took damage.</param>
    /// <param name="scp3114Role">The SCP-3114 role associated with the player.</param>
    internal static void OnTakenDamage(Player player, Scp3114Role scp3114Role)
    {
        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        if (ability.IsEnraged)
            return;

        ability._revealWindow.Trigger(5f);
        player.SendHint("Reveal to become enraged!".ToColor(Color.red), 5f);
    }

    /// <summary>
    /// Attempts to activate the enraged ability when an SCP-3114 player reveals themselves.
    /// </summary>
    /// <param name="player">The player attempting to activate the ability.</param>
    internal static void OnRevealed(Player player)
    {
        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        if (!ability.IsWindowOpen || ability.IsEnraged)
            return;

        ability.Activate();
    }

    /// <summary>
    /// Activates the enraged ability, applying its associated effects for the configured duration.
    /// </summary>
    private void Activate()
    {
        _revealWindow.Clear();

        float duration = SkeletonOverhaulPlugin.Instance.Config.EnragedAbilityDurationSeconds;
        _owner.EnableEffect<DamageReduction>(1, duration);
        _owner.EnableEffect<MovementBoost>(15, duration);
        _owner.EnableEffect<HeavyFooted>(25, duration);
        _owner.EnableEffect<Scp1344>(1, duration);
        _owner.EnableEffect<Invigorated>(255, duration);
    }

    private void Update()
    {
        if (!NetworkServer.active)
            return;

        if (_owner == null || _owner.RoleBase is not Scp3114Role)
            Destroy(this);
    }

    private void OnDestroy()
    {
        AbilityLookup.Remove(_owner);
    }
}
