# SkeletonOverhaul

## About

SkeletonOverhaul is a gameplay rework for SCP-3114 that expands its abilities, introduces new mechanics, and improves existing gameplay systems.

## Rework & Features

- **Role Configuration**: Allows servers to enable or disable SCP-3114 entirely.
- **Spawn Compatibility**: Allows servers to configure which SCPs can be assigned alongside SCP-3114.
- **Spawn Preference Integration**: Integrates SCP-3114 into the existing SCP spawn preference system.
- **Invisibility Ability**: Allows SCP-3114 to become invisible, providing new opportunities to evade and surprise other players.
- **Enraged Ability**: Allows SCP-3114 to enter an enraged state when taking damage while in a spawn disguised, enhancing its combat capabilities.
- **Spawn Disguise**: Allows SCP-3114 to spawn disguised as Class-D or Scient.

## Installation

This plugin requires:

- [LabAPI](https://github.com/northwood-studios/LabAPI)
- [0Harmony v2.2.2](https://github.com/pardeike/Harmony/releases/tag/v2.2.2.0)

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
| `Scp3114Enabled` | Whether SCP-3114 is enabled at all. When false, SCP-3114 will never be assigned or set up. |
| `Scp3114CanBeAssignedWith` | Roles SCP-3114 can be assigned alongside/with. |
| `StartDisguised` | Whether SCP-3114 spawns already wearing a disguise. |
| `StartDisguisedChancePercent` | Chance (0-100) that the spawn disguise is applied. |
| `StartDisguiseDurationSeconds` | How long, in seconds, the spawn disguise lasts. |
| `StartDisguiseRevealUnlockRemainingSeconds` | SCP-3114 can't reveal during the spawn disguise until this many seconds remain on it. |
| `InvisibilityAbility` | Enables the invisibility ability, activated with the SCP-3114 keybind in the server-specific settings. |
| `InvisibilityAbilityDurationSeconds` | How long, in seconds, the invisibility lasts. |
| `InvisibilityAbilityCooldownSeconds` | Cooldown, in seconds, before invisibility can be used again. It starts when the invisibility ends. |
| `AllowEnragedAbilityWhen` | Disguise states in which taking damage and then revealing triggers the enraged ability. |
| `EnragedAbilityDurationSeconds` | How long, in seconds, the enraged ability lasts. |
| `TakeDamageFromDisguisedFactionWhen` | Disguise states in which SCP-3114 takes damage from members of the same faction it is disguised as. |
| `RestrictDoorAccessWhen` | Disguise states in which SCP door access is restricted. |
| `DisguiseDurationSeconds` | How long, in seconds, a normal disguise lasts. |
| `HideRagdollOnDisguised` | Whether the ragdoll is hidden when SCP-3114 disguises as it, leaving no body behind. When false, the ragdoll is converted to bones like vanilla. |
| `RagdollCooldownOnCancelSeconds` | Ragdoll disguise cooldown, in seconds, applied when a disguise attempt is cancelled. |
| `RagdollCooldownAfterDisguiseSeconds` | Ragdoll disguise cooldown, in seconds, applied after a disguise ends. |
| `StrangleWindowBehavior` | Controls how the SCP-3114 strangle window behaves.
| `StrangleWindowSeconds` | How long, in seconds, SCP-3114 can strangle after revealing. |
| `StrangleCooldownOnKillSeconds` | Strangle cooldown, in seconds, after killing a target. |
| `StrangleCooldownOnReleaseSeconds` | Strangle cooldown, in seconds, after the player releases the strangle. |
| `StrangleCooldownOnInterruptedSeconds` | Strangle cooldown, in seconds, after the strangle is interrupted. |
| `SlapDamageDealt` | Amount of damage dealt by SCP-3114's primary slap attack. |
| `DestroyItemsOnReveal` | Whether items held by the disguise are destroyed when SCP-3114 reveals. |
| `ItemDestroyChancePercent` | Chance (0-100) that each item is destroyed on reveal. Only used if `DestroyItemsOnReveal` is enabled. |
