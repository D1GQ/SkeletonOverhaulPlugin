using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Subroutines;
using SkeletonOverhaul.Utilities;
using UnityEngine;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

/// <summary>
/// Implements the SCP-3114 enraged ability, allowing players to become enraged after taking damage and revealing themselves within a limited time window.
/// </summary>
internal sealed class Scp3114EnragedAbility : Scp3114AbilityBase<Scp3114EnragedAbility>
{
    /// <summary>
    /// Tracks the reveal window during which the player can activate the enraged ability.
    /// </summary>
    private readonly AbilityCooldown _revealWindow = new();

    /// <summary>
    /// Gets whether the reveal window is currently open.
    /// </summary>
    private bool IsWindowOpen => !_revealWindow.IsReady;

    /// <summary>
    /// Gets whether the owner is currently enraged.
    /// </summary>
    private bool IsEnraged => IsActive(Owner);

    /// <summary>
    /// Initializes the enraged ability for an SCP-3114 player.
    /// </summary>
    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        Create(owner, scp3114Role);
    }

    /// <inheritdoc/>
    protected override void OnSetup()
    {
        _revealWindow.Clear();
    }

    /// <summary>
    /// Determines whether a player is currently affected by the enraged effect while playing as SCP-3114.
    /// </summary>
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
    internal static void OnTakenDamage(Player player, Scp3114Role scp3114Role)
    {
        if (!TryGet(player, out var ability))
            return;

        if (ability.IsEnraged)
            return;

        ability._revealWindow.Trigger(5f);
        player.SendHint("Reveal to become enraged!".ToColor(Color.red), 5f);
    }

    /// <summary>
    /// Attempts to activate the enraged ability when an SCP-3114 player reveals themselves.
    /// </summary>
    internal static void OnRevealed(Player player)
    {
        if (!TryGet(player, out var ability))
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
        Owner.EnableEffect<DamageReduction>(1, duration);
        Owner.EnableEffect<MovementBoost>(15, duration);
        Owner.EnableEffect<HeavyFooted>(25, duration);
        Owner.EnableEffect<Scp1344>(1, duration);
        Owner.EnableEffect<Invigorated>(255, duration);
    }
}