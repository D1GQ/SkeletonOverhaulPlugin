using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Subroutines;
using SkeletonOverhaul.Utilities;
using UnityEngine;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

internal class Scp3114EnragedAbility : MonoBehaviour
{
    private static readonly PlayerItemLookup<Scp3114EnragedAbility> AbilityLookup = new();
    private readonly AbilityCooldown _revealWindow = new();

    private Player _owner = null!;

    private bool IsWindowOpen => !_revealWindow.IsReady;
    private bool IsEnraged => IsActive(_owner);

    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        var ability = scp3114Role.gameObject.GetOrAddComponent<Scp3114EnragedAbility>();
        ability._owner = owner;
        ability._revealWindow.Clear();
        AbilityLookup[owner] = ability;
    }

    internal static bool IsActive(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return false;

        if (player.TryGetEffect<Invigorated>(out var effect))
            return effect.IsEnabled;

        return false;
    }

    internal static void OnTakenDamage(Player player, Scp3114Role scp3114Role)
    {
        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        if (ability.IsEnraged)
            return;

        ability._revealWindow.Trigger(5f);
        player.SendHint("Reveal to become enraged!".ToColor(Color.red), 5f);
    }

    internal static void OnRevealed(Player player)
    {
        if (!AbilityLookup.TryGet(player, out var ability))
            return;

        if (!ability.IsWindowOpen || ability.IsEnraged)
            return;

        ability.Activate();
    }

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