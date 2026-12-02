using PlayerRoles;
using SkeletonOverhaul.Enums;
using System.ComponentModel;

namespace SkeletonOverhaul;

internal partial class SkeletonOverhaulPlugin
{
    public sealed class SkeletonOverhaulConfig
    {
        private const string DISGUISE_FLAGS_HELP = "Possible values: None, Skeleton, Disguise, SpawnDisguise, All.";
        private const string ASSIGNED_WITH_HELP = "Possible values: Scp079, Scp049, Scp939, Scp106, Scp173, Scp096.";
        private const string STRANGLE_BEHAVIOR_HELP = "Possible values: Normal, ClearOnStrangleKill, ClearOnAnyKill, Always.";

        [Description("Whether SCP-3114 is enabled at all. When false, SCP-3114 is never assigned or set up.")]
        public bool Scp3114Enabled { get; set; } = true;

        [Description("Roles SCP-3114 can be assigned alongside. " + ASSIGNED_WITH_HELP)]
        public RoleTypeId[] Scp3114CanBeAssignedWith { get; set; } =
            [RoleTypeId.Scp079, RoleTypeId.Scp049, RoleTypeId.Scp939,
            RoleTypeId.Scp106, RoleTypeId.Scp173, RoleTypeId.Scp096];

        [Description("Whether SCP-3114 spawns already wearing a disguise.")]
        public bool StartDisguised { get; set; } = true;

        [Description("Chance (0-100) that the spawn disguise is applied. Only used if StartDisguised is enabled.")]
        public float StartDisguisedChancePercent { get; set; } = 100f;

        [Description("How long, in seconds, the spawn disguise lasts.")]
        public float StartDisguiseDurationSeconds { get; set; } = 150f;

        [Description("How many seconds must remain on the spawn disguise before SCP-3114 can reveal.")]
        public float StartDisguiseRevealUnlockRemainingSeconds { get; set; } = 90f;

        [Description("Whether SCP-3114 can use the Hijack ability.")]
        public bool HijackAbility { get; set; } = true;

        [Description("Whether hijacking leaves the target's body behind as bones. When false, the target's ragdoll is removed.")]
        public bool HijackLeaveBehindBones { get; set; } = true;

        [Description("How long, in seconds, SCP-3114 holds the target before killing and hijacking them.")]
        public float HijackHoldTimeSeconds { get; set; } = 1.5f;

        [Description("Hume shield SCP-3114 gains per tick while holding a target.")]
        public float HijackHoldHumeShieldGainPerTick { get; set; } = 1.5f;

        [Description("Fraction (0-1) of the target's health plus artificial health added to SCP-3114's max hume shield on a successful hijack.")]
        public float HijackMaxHumeShieldTakenFromTargetHealthMultiplier { get; set; } = 0.5f;

        [Description("How long, in seconds, the Hijack window stays open. SCP-3114 must start strangling a target before it expires.")]
        public float HijackAbilityDurationSeconds { get; set; } = 15f;

        [Description("Cooldown, in seconds, before Hijack can be used again.")]
        public float HijackAbilityCooldownSeconds { get; set; } = 130f;

        [Description("Disguise states in which taking damage and then revealing triggers the enraged ability. " + DISGUISE_FLAGS_HELP)]
        public DisguiseStateFlags AllowEnragedAbilityWhen { get; set; } = DisguiseStateFlags.SpawnDisguise;

        [Description("How long, in seconds, the enraged ability lasts.")]
        public float EnragedAbilityDurationSeconds { get; set; } = 15f;

        [Description("Disguise states in which SCP-3114 takes damage from members of the faction it is disguised as. " + DISGUISE_FLAGS_HELP)]
        public DisguiseStateFlags TakeDamageFromDisguisedFactionWhen { get; set; } = DisguiseStateFlags.All;

        [Description("Disguise states in which SCP-3114's door access is restricted. " + DISGUISE_FLAGS_HELP)]
        public DisguiseStateFlags RestrictDoorAccessWhen { get; set; } = DisguiseStateFlags.SpawnDisguise;

        [Description("How long, in seconds, a normal disguise lasts.")]
        public float DisguiseDurationSeconds { get; set; } = 150f;

        [Description("Whether the ragdoll is hidden when SCP-3114 disguises as it. When false, the ragdoll is converted to bones like vanilla.")]
        public bool HideRagdollOnDisguised { get; set; } = false;

        [Description("Ragdoll disguise cooldown, in seconds, applied when a disguise attempt is cancelled.")]
        public float RagdollCooldownOnCancelSeconds { get; set; } = 5f;

        [Description("Ragdoll disguise cooldown, in seconds, applied after a disguise ends.")]
        public float RagdollCooldownAfterDisguiseSeconds { get; set; } = 0f;

        [Description("How the strangle window behaves. " + STRANGLE_BEHAVIOR_HELP)]
        public StrangleWindowType StrangleWindowBehavior { get; set; } = StrangleWindowType.Normal;

        [Description("How long, in seconds, SCP-3114 can strangle after revealing.")]
        public float StrangleWindowSeconds { get; set; } = 12f;

        [Description("Strangle cooldown, in seconds, applied after killing a target.")]
        public float StrangleCooldownOnKillSeconds { get; set; } = 5f;

        [Description("Strangle cooldown, in seconds, applied after the player releases the strangle.")]
        public float StrangleCooldownOnReleaseSeconds { get; set; } = 1f;

        [Description("Strangle cooldown, in seconds, applied after the strangle is interrupted.")]
        public float StrangleCooldownOnInterruptedSeconds { get; set; } = 3f;

        [Description("Damage dealt by SCP-3114's primary slap attack.")]
        public float SlapDamageDealt { get; set; } = 20f;

        [Description("Whether items held by the disguise are destroyed when SCP-3114 reveals.")]
        public bool DestroyItemsOnReveal { get; set; } = true;

        [Description("Chance (0-100) that each item is destroyed on reveal. Only used if DestroyItemsOnReveal is enabled.")]
        public float ItemDestroyChancePercent { get; set; } = 50f;
    }
}