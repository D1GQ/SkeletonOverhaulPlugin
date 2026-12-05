# SkeletonOverhaul

## About

SkeletonOverhaul is a gameplay rework for SCP-3114 that expands its abilities, introduces new mechanics, and improves existing gameplay systems.

## Rework & Features

- **Role Configuration**: Allows servers to enable or disable SCP-3114 entirely.
- **Spawn Compatibility**: Allows servers to configure which SCPs can be assigned alongside SCP-3114.
- **Spawn Preference Integration**: Integrates SCP-3114 into the existing SCP spawn preference system.
- **Hijack Ability**: Allows SCP-3114 to strangle a target, kill them after a short hold, and take their identity, items, and ammo, gaining hume shield based on the target's health. Activated with the SCP-3114 keybind in the server-specific settings.
- **Enraged Ability**: Allows SCP-3114 to enter an enraged state when taking damage while in a spawn disguise, enhancing its combat capabilities.
- **Spawn Disguise**: Allows SCP-3114 to spawn disguised as Class-D or Scientist.

## Installation

This plugin requires:

- [LabAPI](https://github.com/northwood-studios/LabAPI)
- [0Harmony v2.2.2+](https://github.com/pardeike/Harmony/releases/tag/v2.2.2.0)

1. Download the latest SkeletonOverhaul release from the releases page.
2. Download the required `0Harmony.dll` separately.
3. Place `SkeletonOverhaul.dll` and `0Harmony.dll` in your LabAPI plugins directory:
   - **Linux:** `/home/NAME/.config/SCP Secret Laboratory/LabAPI/plugins/`
   - **Windows:** `AppData\Roaming\SCP Secret Laboratory\LabAPI\plugins\`
4. Restart your server.

Inside the `plugins` directory, use the `global` folder to load the plugin on every server, or the folder named after your server port (for example, `7777`) to load it on that server only.

## Configuration

SkeletonOverhaul provides configuration options for customizing its features.

The configuration file is generated automatically when the plugin is first loaded.

Available settings include:

| Setting | Description |
|---------|-------------|
| `Scp3114Enabled` | Whether SCP-3114 is enabled at all. When false, SCP-3114 is never assigned or set up. |
| `Scp3114CanBeAssignedWith` | Roles SCP-3114 can be assigned alongside. Possible values: `Scp079`, `Scp049`, `Scp939`, `Scp106`, `Scp173`, `Scp096`. |
| `StartDisguised` | Whether SCP-3114 spawns already wearing a disguise. |
| `StartDisguisedChancePercent` | Chance (0-100) that the spawn disguise is applied. Only used if `StartDisguised` is enabled. |
| `StartDisguiseDurationSeconds` | How long, in seconds, the spawn disguise lasts. |
| `StartDisguiseRevealUnlockRemainingSeconds` | How many seconds must remain on the spawn disguise before SCP-3114 can reveal. |
| `HijackAbility` | Whether SCP-3114 can use the Hijack ability. |
| `HijackLeaveBehindBones` | Whether hijacking leaves the target's body behind as bones. When false, the target's ragdoll is removed. |
| `HijackHoldTimeSeconds` | How long, in seconds, SCP-3114 holds the target before killing and hijacking them. |
| `HijackHoldHumeShieldGainPerTick` | Hume shield SCP-3114 gains per tick while holding a target. |
| `HijackMaxHumeShieldTakenFromTargetHealthMultiplier` | Fraction (0-1) of the target's health plus artificial health added to SCP-3114's max hume shield on a successful hijack. |
| `HijackAbilityDurationSeconds` | How long, in seconds, the Hijack window stays open. SCP-3114 must start strangling a target before it expires. |
| `HijackAbilityCooldownSeconds` | Cooldown, in seconds, before Hijack can be used again. |
| `AllowEnragedAbilityWhen` | Disguise states in which taking damage and then revealing triggers the enraged ability. Possible values: `None`, `Skeleton`, `Disguise`, `SpawnDisguise`, `All`. |
| `EnragedAbilityDurationSeconds` | How long, in seconds, the enraged ability lasts. |
| `TakeDamageFromDisguisedFactionWhen` | Disguise states in which SCP-3114 takes damage from members of the faction it is disguised as. Possible values: `None`, `Skeleton`, `Disguise`, `SpawnDisguise`, `All`. |
| `RestrictDoorAccessWhen` | Disguise states in which SCP-3114's door access is restricted. Possible values: `None`, `Skeleton`, `Disguise`, `SpawnDisguise`, `All`. |
| `DisguiseDurationSeconds` | How long, in seconds, a normal disguise lasts. |
| `HideRagdollOnDisguised` | Whether the ragdoll is hidden when SCP-3114 disguises as it. When false, the ragdoll is converted to bones like vanilla. |
| `RagdollCooldownOnCancelSeconds` | Ragdoll disguise cooldown, in seconds, applied when a disguise attempt is cancelled. |
| `RagdollCooldownAfterDisguiseSeconds` | Ragdoll disguise cooldown, in seconds, applied after a disguise ends. |
| `StrangleWindowBehavior` | How the strangle window behaves. Possible values: `Normal`, `ClearOnStrangleKill`, `ClearOnAnyKill`, `Always`. |
| `StrangleWindowSeconds` | How long, in seconds, SCP-3114 can strangle after revealing. |
| `StrangleCooldownOnKillSeconds` | Strangle cooldown, in seconds, applied after killing a target. |
| `StrangleCooldownOnReleaseSeconds` | Strangle cooldown, in seconds, applied after the player releases the strangle. |
| `StrangleCooldownOnInterruptedSeconds` | Strangle cooldown, in seconds, applied after the strangle is interrupted. |
| `SlapDamageDealt` | Damage dealt by SCP-3114's primary slap attack. |
| `DestroyItemsOnReveal` | Whether items held by the disguise are destroyed when SCP-3114 reveals. |
| `ItemDestroyChancePercent` | Chance (0-100) that each item is destroyed on reveal. Only used if `DestroyItemsOnReveal` is enabled. |
