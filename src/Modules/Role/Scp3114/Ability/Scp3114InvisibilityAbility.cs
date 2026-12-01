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

internal class Scp3114InvisibilityAbility : MonoBehaviour
{
    private static readonly PlayerItemLookup<Scp3114InvisibilityAbility> AbilityLookup = new();
    private readonly AbilityCooldown _cooldown = new();

    private Player _owner = null!;
    private Scp3114Role _role = null!;
    private Scp3114Slap _slap = null!;
    private bool _awaitingReady;

    private bool OnCooldown => !_cooldown.IsReady;
    private bool IsInvisible => IsActive(_owner);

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

    internal static void OnPlayerHurting(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return;

        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        ability.Cancel();
    }

    private void OnEffectDisabled(StatusEffectBase effect)
    {
        if (effect is not FogControl || _owner.IsDestroyed || effect.Hub != _owner.ReferenceHub)
            return;

        ForceCancel(true);
    }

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

    private void Cancel()
    {
        if (!IsInvisible)
            return;

        ForceCancel(true);
    }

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