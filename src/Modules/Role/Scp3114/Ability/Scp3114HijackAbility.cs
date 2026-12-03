using CustomPlayerEffects;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using InventorySystem.Items.Usables.Scp244.Hypothermia;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp3114Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Ragdolls;
using PlayerRoles.Subroutines;
using SkeletonOverhaul.Utilities;
using System.Collections;
using UnityEngine;
using UserSettings.ServerSpecific;
using static PlayerRoles.PlayableScps.Scp3114.Scp3114Identity;

namespace SkeletonOverhaul.Modules.Role.Scp3114.Ability;

/// <summary>
/// Implements the SCP-3114 hijack ability, which allows the SCP to strangle a target,
/// hold them for a short delay, then hijack them (disguise + inherit inventory/shield).
/// </summary>
internal sealed class Scp3114HijackAbility : Scp3114AbilityBase<Scp3114HijackAbility>
{
    /// <summary>
    /// Tracks the ability's cooldown.
    /// </summary>
    private readonly AbilityCooldown _cooldown = new();

    /// <summary>
    /// Tracks how long the current target has left in the holding phase.
    /// </summary>
    private readonly AbilityCooldown _targetDuration = new();

    /// <summary>
    /// Pickups holding the hijacked target's items (each pickup preserves the item's state and serial).
    /// </summary>
    private readonly List<ItemPickupBase> _stashedPickups = [];

    /// <summary>
    /// The hijacked target's reserve ammo, keyed by ammo type.
    /// </summary>
    private readonly Dictionary<ItemType, ushort> _stashedAmmo = [];

    /// <summary>
    /// The SCP-3114 strangle subroutine.
    /// </summary>
    private Scp3114Strangle _strangle = null!;

    /// <summary>
    /// The SCP-3114 dance subroutine.
    /// </summary>
    private Scp3114Dance _dance = null!;

    /// <summary>
    /// The current hijack target, if any. Kept set through the kill and coroutine so
    /// <see cref="OnPlayerDeath"/> and <see cref="OnRagdollSpawned"/> can still identify the victim.
    /// </summary>
    private Player? _target;

    /// <summary>
    /// The ragdoll belonging to the current hijack target, if any.
    /// </summary>
    private DynamicRagdoll? _targetRagdoll;

    /// <summary>
    /// Indicates whether the ability is waiting for its cooldown to finish.
    /// </summary>
    private bool _awaitingReady;

    /// <summary>
    /// Stores the last cooldown value sent to the owner to avoid repeatedly displaying the same hint.
    /// </summary>
    private float _lastSentCooldown = -1f;

    /// <summary>
    /// Indicates whether the hijack window is currently active.
    /// </summary>
    private bool _active;

    /// <summary>
    /// Indicates that <see cref="CompleteHijack"/> has already run for the current target,
    /// preventing re-entry while the hijack coroutine is waiting for the ragdoll.
    /// </summary>
    private bool _committed;

    /// <summary>
    /// Gets whether the ability is currently on cooldown.
    /// </summary>
    private bool OnCooldown => !_cooldown.IsReady;

    /// <summary>
    /// Initializes the hijack ability for an SCP-3114 player, if enabled in the config.
    /// </summary>
    /// <param name="owner">The player who owns the SCP-3114 role.</param>
    /// <param name="scp3114Role">The SCP-3114 role instance.</param>
    internal static void Setup(Player owner, Scp3114Role scp3114Role)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.HijackAbility)
            return;

        Create(owner, scp3114Role);
    }

    /// <summary>
    /// Handles activation requests from the player's configured ability keybind.
    /// </summary>
    /// <param name="player">The player who pressed the keybind.</param>
    /// <param name="key">The keybind setting that was pressed.</param>
    internal static void OnAbility(Player player, SSKeybindSetting key)
    {
        if (!SkeletonOverhaulPlugin.Instance.Config.HijackAbility)
            return;

        if (player.RoleBase is not Scp3114Role role)
            return;

        if (!TryGet(player, out var ability))
            return;

        if (ability._strangle.SyncTarget is { Target: not null })
            return;

        if (ability._dance.IsDancing)
            return;

        if (ability._target != null || ability._committed)
            return;

        if (ability._active)
        {
            ability.Cancel();
            return;
        }

        if (ability.OnCooldown)
        {
            player.SendHint($"Hijack on cooldown: {ability._cooldown.Remaining:0}s".ToColor(Color.red));
            return;
        }

        if (role.Disguised)
        {
            player.SendHint("Hijack cannot activate while disguised".ToColor(Color.red));
            return;
        }

        ability.Activate();
    }

    /// <inheritdoc/>
    protected override void OnSetup()
    {
        _cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.HijackAbilityCooldownSeconds);
        _awaitingReady = true;

        Scp3114Events.Disguised += OnScp3114Disguised;
        Scp3114Events.StrangleStarted += OnScp3114StrangleStarted;
        Scp3114Events.StrangleAborted += OnScp3114StrangleAborted;
        PlayerEvents.Death += OnPlayerDeath;
        PlayerEvents.Hurting += OnPlayerHurting;
        RagdollManager.OnRagdollSpawned += OnRagdollSpawned;

        if (ScpRole.SubroutineModule.TryGetSubroutine<Scp3114Strangle>(out var strangle))
        {
            _strangle = strangle;
        }

        if (ScpRole.SubroutineModule.TryGetSubroutine<Scp3114Dance>(out var dance))
        {
            _dance = dance;
        }
    }

    /// <inheritdoc/>
    protected override void OnCleanup()
    {
        Scp3114Events.Disguised -= OnScp3114Disguised;
        Scp3114Events.StrangleStarted -= OnScp3114StrangleStarted;
        Scp3114Events.StrangleAborted -= OnScp3114StrangleAborted;
        PlayerEvents.Death -= OnPlayerDeath;
        PlayerEvents.Hurting -= OnPlayerHurting;
        RagdollManager.OnRagdollSpawned -= OnRagdollSpawned;
        ClearStash();
        _target = null;
        _targetRagdoll = null;
        _committed = false;
    }

    /// <summary>
    /// Determines whether a player is currently in Hijack ability as SCP-3114.
    /// </summary>
    internal static bool IsActive(Player player)
    {
        if (player.Role != RoleTypeId.Scp3114)
            return false;

        if (!TryGet(player, out var ability))
            return false;

        return ability._active || ability._committed;
    }

    /// <summary>
    /// Cancels the hijack window if the owner becomes disguised through another means.
    /// </summary>
    /// <param name="ev">The disguise event arguments.</param>
    private void OnScp3114Disguised(Scp3114DisguisedEventArgs ev)
    {
        if (Owner != ev.Player)
            return;

        if (_committed)
            return;

        if (_active)
        {
            Cancel();
        }
    }

    /// <summary>
    /// Triggered when the strangle subroutine begins. Arms the holding timer only when the
    /// hijack ability is the one that initiated the strangle.
    /// </summary>
    /// <param name="ev">The strangle-started event arguments.</param>
    private void OnScp3114StrangleStarted(Scp3114StrangleStartedEventArgs ev)
    {
        if (ev.Player != Owner || !_active || ev.Target == null)
            return;

        _targetDuration.Trigger(SkeletonOverhaulPlugin.Instance.Config.HijackHoldTimeSeconds);
        _target = ev.Target;
    }

    /// <summary>
    /// Triggered when the strangle subroutine is aborted. Cancels the ability if still active.
    /// </summary>
    /// <param name="ev">The strangle-aborted event arguments.</param>
    private void OnScp3114StrangleAborted(Scp3114StrangleAbortedEventArgs ev)
    {
        if (Owner != ev.Player)
            return;

        if (_committed)
            return;

        if (_active)
        {
            Cancel();
        }
    }

    /// <summary>
    /// Blocks vanilla strangle damage on the held target until the hold finishes,
    /// so the target can't die before <see cref="CompleteHijack"/> runs.
    /// </summary>
    /// <param name="ev">The player hurting event arguments.</param>
    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (_target == null || _committed || ev.Player != _target)
            return;

        if (ev.DamageHandler is Scp3114DamageHandler)
        {
            ev.IsAllowed = false;
        }
    }

    /// <summary>
    /// Handles the death of a player, triggering the hijack if they were killed by this
    /// ability's committed strangulation.
    /// </summary>
    /// <param name="ev">The player death event arguments.</param>
    private void OnPlayerDeath(PlayerDeathEventArgs ev)
    {
        if (ev.DamageHandler is not Scp3114DamageHandler)
            return;

        if (!_committed || _target != ev.Player)
            return;

        HijackTarget(ev.Player, ev.OldPosition, ev.OldCameraRotation);
    }

    /// <summary>
    /// Captures the ragdoll belonging to the current hijack target when it spawns.
    /// </summary>
    /// <param name="ragdoll">The ragdoll that was spawned.</param>
    private void OnRagdollSpawned(BasicRagdoll ragdoll)
    {
        if (_target == null)
            return;

        if (ragdoll is not DynamicRagdoll dynamicRagdoll)
            return;

        if (_target.ReferenceHub == ragdoll.Info.OwnerHub)
        {
            _targetRagdoll = dynamicRagdoll;
        }
    }

    /// <inheritdoc/>
    protected override void OnTick()
    {
        if (_active)
        {
            TickActive();
            return;
        }

        if (!_awaitingReady)
            return;

        TickCooldown();
    }

    /// <summary>
    /// Handles per-tick logic while the ability is active (holding a target or waiting for one).
    /// </summary>
    private void TickActive()
    {
        if (_target != null)
        {
            if (_target.IsDestroyed)
            {
                Abort();
                return;
            }

            if (_committed)
                return;

            if (!_targetDuration.IsReady)
            {
                if (Owner.HumeShield < Owner.MaxHumeShield)
                {
                    Owner.HumeShield += SkeletonOverhaulPlugin.Instance.Config.HijackHoldHumeShieldGainPerTick;
                }
                else
                {
                    Owner.HumeShield = Owner.MaxHumeShield;
                }

                return;
            }

            CompleteHijack();
            return;
        }

        if (_strangle.StrangleTimer.IsReady)
            Cancel();
    }

    /// <summary>
    /// Kills the held target, stashes their inventory, and transfers shield.
    /// The victim is kept in <see cref="_target"/> so <see cref="OnPlayerDeath"/> and
    /// <see cref="OnRagdollSpawned"/> can still identify them while the hijack coroutine runs.
    /// </summary>
    private void CompleteHijack()
    {
        var victim = _target!;
        _committed = true;

        if (SkeletonOverhaulPlugin.Instance.Config.HijackLeaveBehindBones)
        {
            PlayRevealAnimation();
        }

        _strangle.ForceSetStrangleWindow(0f);
        StashInventory(victim);
        var multiplier = SkeletonOverhaulPlugin.Instance.Config.HijackMaxHumeShieldTakenFromTargetHealthMultiplier;
        var newHume = (victim.Health + victim.ArtificialHealth) * multiplier;
        Owner.MaxHumeShield += newHume;
        Owner.HumeShield += newHume / 2;
        victim.Damage(new Scp3114DamageHandler(Owner.ReferenceHub, float.MaxValue, Scp3114DamageHandler.HandlerType.Strangulation));
    }

    /// <summary>
    /// Aborts the ability without killing the target.
    /// </summary>
    private void Abort()
    {
        _committed = false;
        _target = null;
        _targetRagdoll = null;
        Cancel();
    }

    /// <summary>
    /// Handles the cooldown-ready hint and countdown display.
    /// </summary>
    private void TickCooldown()
    {
        if (!OnCooldown)
        {
            _awaitingReady = false;
            Owner.SendHint("Hijack Ready".ToColor(Color.green), 5f);
            _lastSentCooldown = -1f;
            return;
        }

        if (_cooldown.Remaining >= 5.5f)
            return;

        if (_cooldown.Remaining < 1f)
            return;

        if (_lastSentCooldown == Mathf.RoundToInt(_cooldown.Remaining))
            return;

        _lastSentCooldown = Mathf.RoundToInt(_cooldown.Remaining);
        Owner.SendHint($"Hijack on cooldown: {_cooldown.Remaining:0}s".ToColor(Color.red), 1.2f);
    }

    /// <summary>
    /// Drops the target's items into pickups (preserving their state), remembers them,
    /// and records and removes the target's reserve ammo.
    /// </summary>
    /// <param name="from">The player whose inventory is being stashed.</param>
    private void StashInventory(Player from)
    {
        Inventory src = from.Inventory;

        ClearStash();

        foreach (ushort serial in src.UserInventory.Items.Keys.ToList())
        {
            ItemPickupBase? pickup = src.ServerDropItem(serial);
            if (pickup != null)
            {
                _stashedPickups.Add(pickup);
            }
        }

        foreach (var kvp in src.UserInventory.ReserveAmmo)
        {
            _stashedAmmo[kvp.Key] = kvp.Value;
        }

        src.UserInventory.ReserveAmmo.Clear();
        src.SendAmmoNextFrame = true;
    }

    /// <summary>
    /// Gives the stashed items and ammo to the owner. Items that don't fit stay on the ground.
    /// </summary>
    private void GrantStashedInventory()
    {
        Inventory dst = Owner.Inventory;

        foreach (ItemPickupBase pickup in _stashedPickups)
        {
            if (pickup == null)
                continue;

            if (!ScpRole.CanPickupItem(pickup))
                continue;

            ItemBase? added = dst.ServerAddItem(pickup.ItemId.TypeId, ItemAddReason.PickedUp, pickup.Info.Serial, pickup);

            if (added != null)
            {
                pickup.DestroySelf();
            }
        }

        foreach (var kvp in _stashedAmmo)
        {
            dst.ServerAddAmmo(kvp.Key, kvp.Value);
        }

        ClearStash();
    }

    /// <summary>
    /// Clears all stashed pickups and ammo.
    /// </summary>
    private void ClearStash()
    {
        _stashedPickups.Clear();
        _stashedAmmo.Clear();
    }

    /// <summary>
    /// Plays the identity-change animation by briefly toggling the disguise status.
    /// </summary>
    private void PlayRevealAnimation()
    {
        ScpRole.CurIdentity.Ragdoll = null;
        ScpRole.CurIdentity.Status = DisguiseStatus.Active;
        ScpRole._identity.ServerResendIdentity();
        ScpRole.CurIdentity.Status = DisguiseStatus.None;
        ScpRole._identity.ServerResendIdentity();
    }

    /// <summary>
    /// Activates the hijack window and applies the associated status effects.
    /// </summary>
    private void Activate()
    {
        var config = SkeletonOverhaulPlugin.Instance.Config;

        Owner.EnableEffect<SilentWalk>(255, config.HijackAbilityDurationSeconds);
        Owner.EnableEffect<Hypothermia>(1, config.HijackAbilityDurationSeconds);
        Owner.EnableEffect<HeavyFooted>(255, config.HijackAbilityDurationSeconds);
        Owner.EnableEffect<Stained>(1, config.HijackAbilityDurationSeconds);
        _strangle.ForceSetStrangleWindow(config.HijackAbilityDurationSeconds);
        _cooldown.Trigger(float.MaxValue);
        _active = true;
        _awaitingReady = true;
    }

    /// <summary>
    /// Cancels the hijack window, removes its status effects, resets state, starts the cooldown,
    /// and stops any running coroutines. Used for aborts, not for the normal hijack completion.
    /// </summary>
    private void Cancel()
    {
        FinishAbility();
        StopAllCoroutines();
    }

    /// <summary>
    /// Resets the ability state and starts the cooldown without stopping coroutines.
    /// Used by the hijack coroutine so it can finish cleanly.
    /// </summary>
    private void FinishAbility()
    {
        Owner.DisableEffect<SilentWalk>();
        Owner.DisableEffect<Hypothermia>();
        Owner.DisableEffect<HeavyFooted>();
        Owner.DisableEffect<Stained>();
        _strangle.ForceSetStrangleWindow(0);

        _cooldown.Trigger(SkeletonOverhaulPlugin.Instance.Config.HijackAbilityCooldownSeconds);
        _awaitingReady = true;
        _active = false;
        _committed = false;
        _target = null;
        _targetRagdoll = null;
        _targetDuration.Clear();
    }

    /// <summary>
    /// Begins the hijack coroutine for the given target.
    /// </summary>
    /// <param name="target">The target being hijacked.</param>
    /// <param name="oldPos">The target's position at the time of death.</param>
    /// <param name="oldCamRot">The target's camera rotation at the time of death.</param>
    private void HijackTarget(Player target, Vector3 oldPos, Quaternion oldCamRot)
    {
        StartCoroutine(CoHijackTarget(target, oldPos, oldCamRot));
    }

    /// <summary>
    /// Coroutine that waits for the target's ragdoll to spawn, then converts it into the SCP's disguise
    /// and grants the stashed inventory.
    /// </summary>
    /// <param name="target">The target being hijacked.</param>
    /// <param name="oldPos">The target's position at the time of death.</param>
    /// <param name="oldCamRot">The target's camera rotation at the time of death.</param>
    private IEnumerator CoHijackTarget(Player target, Vector3 oldPos, Quaternion oldCamRot)
    {
        while (_targetRagdoll == null)
        {
            yield return null;
        }

        if (_targetRagdoll.Info.OwnerHub != target.ReferenceHub)
        {
            ClearStash();
            FinishAbility();
            yield break;
        }

        ScpRole.CurIdentity.Ragdoll = _targetRagdoll;
        ScpRole.CurIdentity.Status = DisguiseStatus.Active;
        ScpRole._identity.ServerResendIdentity();
        GrantStashedInventory();
        Owner.Position = oldPos;
        Owner.Rotation = oldCamRot;
        if (SkeletonOverhaulPlugin.Instance.Config.HijackLeaveBehindBones)
        {
            Scp3114RagdollToBonesConverter.ServerConvertNew(ScpRole, _targetRagdoll);
        }
        else
        {
            var ragdoll = Ragdoll.Get(_targetRagdoll);
            if (ragdoll != null)
            {
                ragdoll.Freeze();
                ragdoll.Position = Vector3.zero;
                ragdoll.Scale = Vector3.zero;
            }
        }

        FinishAbility();
    }
}