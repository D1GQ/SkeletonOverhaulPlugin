using CustomPlayerEffects;
using LabApi.Features.Wrappers;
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
internal sealed class Scp3114InvisibilityAbility : Scp3114AbilityBase<Scp3114InvisibilityAbility>
{
    /// <summary>
    /// Tracks the ability's cooldown.
    /// </summary>
    private readonly AbilityCooldown _cooldown = new();

    /// <summary>
    /// The SCP-3114 slap subroutine.
    /// </summary>
    private Scp3114Slap _slap = null!;

    /// <summary>
    /// The SCP-3114 strangle subroutine.
    /// </summary>
    private Scp3114Strangle _strangle = null!;

    /// <summary>
    /// The SCP-3114 dance subroutine.
    /// </summary>
    private Scp3114Dance _dance = null!;

    /// <summary>
    /// Indicates whether the ability is waiting for its cooldown to finish.
    /// </summary>
    private bool _awaitingReady;

    /// <summary>
    /// Stores the last cooldown value sent to the owner to avoid repeatedly displaying the same hint.
    /// </summary>
    private float _lastSentCooldown = -1f;

    /// <summary>
    /// Gets whether the ability is currently on cooldown.
    /// </summary>
    private bool OnCooldown => !_cooldown.IsReady;

    /// <summary>
    /// Gets whether the owner is currently invisible.
    /// </summary>
    private bool IsInvisible => IsActive(Owner);

    /// <summary>
    /// Initializes the invisibility ability for an SCP-3114 player.
    /// </summary>
    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbility)
            return;

        Create(owner, scp3114Role);
    }

    /// <inheritdoc/>
    protected override void OnSetup()
    {
        ForceCancel(false);
        _cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbilityCooldownSeconds / 2);

        if (ScpRole.SubroutineModule.TryGetSubroutine<Scp3114Slap>(out var slap))
        {
            _slap = slap;
            slap.OnTriggered += Cancel;
        }

        if (ScpRole.SubroutineModule.TryGetSubroutine<Scp3114Strangle>(out var strangle))
        {
            _strangle = strangle;
            _strangle.ServerOnBegin += Cancel;
        }

        if (ScpRole.SubroutineModule.TryGetSubroutine<Scp3114Dance>(out var dance))
        {
            _dance = dance;
        }

        StatusEffectBase.OnDisabled += OnEffectDisabled;
    }

    /// <inheritdoc/>
    protected override void OnCleanup()
    {
        _slap.OnTriggered -= Cancel;
        _strangle.ServerOnBegin -= Cancel;
        StatusEffectBase.OnDisabled -= OnEffectDisabled;
    }

    /// <summary>
    /// Checks whether the specified player is currently invisible.
    /// </summary>
    internal static bool IsActive(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return false;

        if (player.TryGetEffect<FogControl>(out var effect))
            return effect.IsEnabled;

        return false;
    }

    /// <summary>
    /// Cancels the invisibility ability when its owner is hurt.
    /// </summary>
    internal static void OnPlayerHurting(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return;

        if (!TryGet(player, out var ability))
            return;

        ability.Cancel();
    }

    /// <summary>
    /// Cancels invisibility when the owner's FogControl effect is disabled.
    /// </summary>
    private void OnEffectDisabled(StatusEffectBase effect)
    {
        if (effect is not FogControl || Owner.IsDestroyed || effect.Hub != Owner.ReferenceHub)
            return;

        ForceCancel(true);
    }

    /// <summary>
    /// Handles activation requests from the player's configured ability keybind.
    /// </summary>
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
            return;

        if (role.SubroutineModule.TryGetSubroutine<Scp3114Strangle>(out var scp3114Strangle)
            && scp3114Strangle.SyncTarget is { Target: not null })
        {
            return;
        }

        if (!TryGet(player, out var ability))
            return;

        if (ability._strangle.SyncTarget is { Target: not null })
        {
            return;
        }

        if (ability._dance.IsDancing)
        {
            return;
        }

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

        Owner.EnableEffect<Slowness>(60, config.InvisibilityAbilityDurationSeconds);
        Owner.EnableEffect<FogControl>(255, config.InvisibilityAbilityDurationSeconds);
        Owner.EnableEffect<Blurred>(1, 0.1f, true);
        _cooldown.Trigger(float.MaxValue);
        _awaitingReady = true;

        var maxDistance = 30f;
        var players = Player.GetAll();
        foreach (Player player in players)
        {
            if (player == Owner || !player.IsAlive)
                continue;

            if (player.Faction == Owner.Faction)
                continue;

            if (!HitboxIdentity.IsEnemy(Owner.ReferenceHub, player.ReferenceHub))
                continue;

            if (SkeletonOverhaulUtils.CanSee(Owner.ReferenceHub, player.ReferenceHub, maxDistance))
                player.EnableEffect<Blurred>(1, 0.2f, true);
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
    private void ForceCancel(bool playRevealAnimation)
    {
        Owner.DisableEffect<Slowness>();
        Owner.DisableEffect<FogControl>();
        _cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbilityCooldownSeconds);
        _awaitingReady = true;

        if (playRevealAnimation)
        {
            ScpRole.CurIdentity.Ragdoll = null;
            ScpRole.CurIdentity.Status = DisguiseStatus.Active;
            ScpRole._identity.ServerResendIdentity();
            ScpRole.CurIdentity.Status = DisguiseStatus.None;
            ScpRole._identity.ServerResendIdentity();
        }
    }

    /// <inheritdoc/>
    protected override void OnTick()
    {
        if (IsInvisible)
        {
            var ownerPos = Owner.Position;
            var players = Player.GetAll();
            foreach (Player player in players)
            {
                if (player == Owner || !player.IsAlive)
                    continue;

                if (player.Faction == Owner.Faction)
                    continue;

                if (Vector3.Distance(ownerPos, player.Position) > 5f)
                    continue;

                if (player.TryGetEffect<Deafened>(out var effect) && effect.Duration < 0.25f)
                    player.EnableEffect(effect, 1, 1.5f, true);
            }
        }

        if (!_awaitingReady)
            return;

        if (!OnCooldown)
        {
            _awaitingReady = false;
            Owner.SendHint("Invisibility Ready".ToColor(Color.green), 5f);
            _lastSentCooldown = -1f;
        }
        else if (_cooldown.Remaining < 5.5f && _lastSentCooldown != Mathf.RoundToInt(_cooldown.Remaining))
        {
            if (_cooldown.Remaining < 1f)
                return;

            _lastSentCooldown = Mathf.RoundToInt(_cooldown.Remaining);
            Owner.SendHint($"Invisibility on cooldown: {_cooldown.Remaining:0}s".ToColor(Color.red), 1.2f);
        }
    }
}