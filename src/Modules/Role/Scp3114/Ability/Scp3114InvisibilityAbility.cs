using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Subroutines;
using SkeletonOverhaul.Utilities;
using UnityEngine;
using UserSettings.ServerSpecific;
using static PlayerRoles.PlayableScps.Scp3114.Scp3114Identity;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

/// <summary>
/// Manages SCP-3114's invisibility ability, including activation, cancellation, cooldowns, and visibility related effects.
/// </summary>
internal sealed class Scp3114InvisibilityAbility : MonoBehaviour
{
    /// <summary>
    /// Maps players to their active invisibility ability instances.
    /// </summary>
    private static readonly PlayerItemLookup<Scp3114InvisibilityAbility> AbilityLookup = new();

    /// <summary>
    /// Tracks the ability's cooldown.
    /// </summary>
    private readonly AbilityCooldown _cooldown = new();

    /// <summary>
    /// The player who owns this ability.
    /// </summary>
    private Player _owner = null!;

    /// <summary>
    /// The SCP-3114 role associated with this ability.
    /// </summary>
    private Scp3114Role _role = null!;

    /// <summary>
    /// The SCP-3114 slap subroutine used to cancel invisibility when triggered.
    /// </summary>
    private Scp3114Slap _slap = null!;

    /// <summary>
    /// Indicates whether the ability is waiting for its cooldown to finish.
    /// </summary>
    private bool _awaitingReady;

    /// <summary>
    /// Gets whether the ability is currently on cooldown.
    /// </summary>
    private bool OnCooldown => !_cooldown.IsReady;

    /// <summary>
    /// Gets whether the owner is currently invisible.
    /// </summary>
    private bool IsInvisible => IsActive(_owner);

    /// <summary>
    /// Initializes the invisibility ability for an SCP-3114 player.
    /// </summary>
    /// <param name="owner">The player who owns the ability.</param>
    /// <param name="scp3114Role">The SCP-3114 role instance.</param>
    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbility)
            return;

        var ability = scp3114Role.gameObject.GetOrAddComponent<Scp3114InvisibilityAbility>();
        ability._owner = owner;
        ability._role = scp3114Role;

        ability.ForceCancel(false);
        ability._cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbilityCooldownSeconds / 2);
        AbilityLookup[owner] = ability;

        if (scp3114Role.SubroutineModule.TryGetSubroutine<Scp3114Slap>(out var slap))
        {
            ability._slap = slap;
            slap.OnTriggered += ability.Cancel;
        }

        StatusEffectBase.OnDisabled += ability.OnEffectDisabled;
    }

    /// <summary>
    /// Checks whether the specified player is currently invisible.
    /// </summary>
    /// <param name="player">The player to check.</param>
    /// <returns><see langword="true"/> if the player is an invisible SCP-3114; otherwise, <see langword="false"/>.</returns>
    internal static bool IsActive(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return false;

        if (player.TryGetEffect<FogControl>(out var effect))
        {
            return effect.IsEnabled;
        }

        return false;
    }

    /// <summary>
    /// Cancels the invisibility ability when its owner is hurt.
    /// </summary>
    /// <param name="player">The player who was hurt.</param>
    internal static void OnPlayerHurting(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return;

        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        ability.Cancel();
    }

    /// <summary>
    /// Handles the disabling of a status effect on the ability's owner.
    /// Cancels invisibility when the owner's FogControl effect is disabled.
    /// </summary>
    /// <param name="effect">The status effect that was disabled.</param>
    private void OnEffectDisabled(StatusEffectBase effect)
    {
        if (effect is not FogControl || _owner.IsDestroyed || effect.Hub != _owner.ReferenceHub)
            return;

        ForceCancel(true);
    }

    /// <summary>
    /// Handles activation requests from the player's configured ability keybind.
    /// Checks the player's role, disguise state, and ability cooldown before activating invisibility.
    /// </summary>
    /// <param name="player">The player requesting activation.</param>
    /// <param name="key">The server-specific keybind setting associated with the request.</param>
    internal static void OnAbility(Player player, SSKeybindSetting key)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbility)
            return;

        if (player.RoleBase is not Scp3114Role role)
            return;

        if (role.Disguised)
        {
            player.SendHint("Invisibility cannot activate while disguised".ToColor(Color.red));
            return;
        }

        if (role.CurIdentity.Status == DisguiseStatus.Equipping)
        {
            return;
        }

        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        if (ability.IsInvisible)
            return;

        if (ability.OnCooldown)
        {
            player.SendHint($"Invisibility on cooldown: {ability._cooldown.Remaining:0}s".ToColor(Color.red));
            return;
        }

        ability.Activate();
    }

    /// <summary>
    /// Activates invisibility, applies the associated status effects, and obscures nearby enemies who can see the owner.
    /// </summary>
    private void Activate()
    {
        var config = SkeletonOverhaulPlugin.Instance.Config;

        _owner.EnableEffect<Slowness>(60, config.InvisibilityAbilityDurationSeconds);
        _owner.EnableEffect<FogControl>(255, config.InvisibilityAbilityDurationSeconds);
        _owner.EnableEffect<Blurred>(1, 0.1f, true);
        _cooldown.Trigger(float.MaxValue);
        _awaitingReady = true;

        var maxDistance = 30f;
        var players = Player.GetAll();
        foreach (Player player in players)
        {
            if (player == _owner || !player.IsAlive)
                continue;

            if (player.Faction == _owner.Faction)
                continue;

            if (!HitboxIdentity.IsEnemy(_owner.ReferenceHub, player.ReferenceHub))
                continue;

            if (SkeletonOverhaulUtils.CanSee(_owner.ReferenceHub, player.ReferenceHub, maxDistance))
            {
                player.EnableEffect<Blurred>(1, 0.2f, true);
            }
        }
    }

    /// <summary>
    /// Cancels invisibility if the owner is currently invisible.
    /// </summary>
    private void Cancel()
    {
        if (!IsInvisible)
            return;

        ForceCancel(true);
    }

    /// <summary>
    /// Immediately removes invisibility effects and resets the cooldown.
    /// Optionally plays the reveal animation by updating the owner's disguise identity.
    /// </summary>
    /// <param name="playRevealAnimation">Whether to play the reveal animation.</param>
    private void ForceCancel(bool playRevealAnimation)
    {
        _owner.DisableEffect<Slowness>();
        _owner.DisableEffect<FogControl>();
        _cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbilityCooldownSeconds);
        _awaitingReady = true;

        if (playRevealAnimation)
        {
            _role.CurIdentity.Ragdoll = null;
            _role.CurIdentity.Status = DisguiseStatus.Active;
            _role._identity.ServerResendIdentity();
            _role.CurIdentity.Status = DisguiseStatus.None;
            _role._identity.ServerResendIdentity();
        }
    }

    /// <summary>
    /// Stores the last cooldown value sent to the owner to avoid repeatedly displaying the same hint.
    /// </summary>
    private float _lastSentCooldown = -1f;

    private void Update()
    {
        if (!NetworkServer.active)
            return;

        if (_owner == null || _owner.RoleBase is not Scp3114Role)
        {
            Destroy(this);
            return;
        }

        if (IsInvisible)
        {
            var ownerPos = _owner.Position;
            var players = Player.GetAll();
            foreach (Player player in players)
            {
                if (player == _owner || !player.IsAlive)
                    continue;

                if (player.Faction == _owner.Faction)
                    continue;

                if (Vector3.Distance(ownerPos, player.Position) > 5f)
                    continue;

                if (player.TryGetEffect<Deafened>(out var effect) && effect.Duration < 0.25f)
                {
                    player.EnableEffect(effect, 1, 1.5f, true);
                }
            }
        }

        if (_awaitingReady)
        {
            if (!OnCooldown)
            {
                _awaitingReady = false;
                _owner.SendHint("Invisibility Ready".ToColor(Color.green), 5f);
                _lastSentCooldown = -1f;
            }
            else if (_cooldown.Remaining < 5.5f && _lastSentCooldown != Mathf.RoundToInt(_cooldown.Remaining))
            {
                if (_cooldown.Remaining < 1f)
                    return;

                _lastSentCooldown = Mathf.RoundToInt(_cooldown.Remaining);
                _owner.SendHint($"Invisibility on cooldown: {_cooldown.Remaining:0}s".ToColor(Color.red), 1.2f);
            }
        }
    }

    private void OnDestroy()
    {
        _slap.OnTriggered -= Cancel;
        StatusEffectBase.OnDisabled -= OnEffectDisabled;
        AbilityLookup.Remove(_owner);
    }
}