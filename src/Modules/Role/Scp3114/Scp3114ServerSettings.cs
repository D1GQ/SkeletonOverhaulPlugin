
using LabApi.Features.Wrappers;
using SkeletonOverhaul.Data;
using SkeletonOverhaul.Modules.Role.Scp3114.Ability;
using UnityEngine;
using UserSettings.ServerSpecific;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

/// <summary>
/// Manages server-specific settings for SCP-3114, including spawn preferences and ability keybinds.
/// </summary>
internal static class Scp3114ServerSettings
{
    /// <summary>
    /// The setting ID assigned to the SCP-3114 spawn preference slider.
    /// </summary>
    private const int SCP3114_SPAWN_PREFERENCE_ID = 311403;

    /// <summary>
    /// The setting ID assigned to the invisibility ability keybind.
    /// </summary>
    private const int INVISIBILITY_ABILITY_KEY_ID = 311404;

    /// <summary>
    /// Gets or sets the header for SCP spawn preference settings.
    /// </summary>
    private static SSGroupHeader PreferenceGroupHeader = null!;

    /// <summary>
    /// Gets or sets the SCP-3114 spawn preference slider.
    /// </summary>
    private static SSSliderSetting Scp3114PreferenceSlider = null!;

    /// <summary>
    /// Gets or sets the header for SCP-3114 ability settings.
    /// </summary>
    private static SSGroupHeader AbilityGroupHeader = null!;

    /// <summary>
    /// Gets or sets the invisibility ability keybind setting.
    /// </summary>
    private static SSKeybindSetting AbilityKeybind = null!;

    /// <summary>
    /// Initializes SCP-3114 server-specific settings and registers the setting value event handler.
    /// </summary>
    public static void Initialize()
    {
        if (SkeletonOverhaulPlugin.Instance.Config.Scp3114Enabled)
        {
            PreferenceGroupHeader = new SSGroupHeader("SCP SPAWN PREFERENCES");
            Scp3114PreferenceSlider = new SSSliderSetting(SCP3114_SPAWN_PREFERENCE_ID, "SCP-3114", -5, 5, 0f, true, valueToStringFormat: "0");

            if (SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbility)
            {
                AbilityGroupHeader = new SSGroupHeader("SCP-3114 ABILITIES");
                AbilityKeybind = new SSKeybindSetting(INVISIBILITY_ABILITY_KEY_ID, "Invisibility Ability", KeyCode.X, preventInteractionOnGui: true,
                    hint: "Activates the custom SCP-3114 invisibility ability while playing as SCP-3114.");
            }

            var existing = ServerSpecificSettingsSync.DefinedSettings ?? [];
            if (SkeletonOverhaulPlugin.Instance.Config.InvisibilityAbility)
            {
                ServerSpecificSettingsSync.DefinedSettings =
                    [.. existing, PreferenceGroupHeader, Scp3114PreferenceSlider, AbilityGroupHeader, AbilityKeybind];
            }
            else
            {
                ServerSpecificSettingsSync.DefinedSettings =
                    [.. existing, PreferenceGroupHeader, Scp3114PreferenceSlider];
            }
        }

        ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnValueReceived;
        ServerSpecificSettingsSync.SendToAll();
    }

    /// <summary>
    /// Unregisters the setting value event handler, removes the plugin's settings, and synchronizes the changes.
    /// </summary>
    public static void Uninitialize()
    {
        ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnValueReceived;
        ServerSpecificSettingsSync.DefinedSettings =
            [.. (ServerSpecificSettingsSync.DefinedSettings ?? []).Where(s =>
                s != Scp3114PreferenceSlider && s != PreferenceGroupHeader &&
                s != AbilityKeybind && s != AbilityGroupHeader)];

        ServerSpecificSettingsSync.SendToAll();
    }

    /// <summary>
    /// Synchronizes the SCP-3114 spawn preference setting with a specific player using their saved preference.
    /// </summary>
    /// <param name="player">The player whose settings should be synchronized.</param>
    internal static void SyncSetting(Player player)
    {
        int saved = DataManager.SkeletonOverhaulData.GetUserScp3114Preference(player.ReferenceHub);

        var perPlayer = new SSSliderSetting(SCP3114_SPAWN_PREFERENCE_ID, "SCP-3114", -5, 5, saved, true, valueToStringFormat: "0");

        var list = (ServerSpecificSettingsSync.DefinedSettings ?? [])
            .Select(s => s.SettingId == SCP3114_SPAWN_PREFERENCE_ID ? perPlayer : s)
            .ToArray();

        ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub, list);
    }

    /// <summary>
    /// Handles incoming server-specific setting value changes.
    /// </summary>
    /// <param name="hub">The player whose setting value changed.</param>
    /// <param name="setting">The setting containing the updated value.</param>
    private static void OnValueReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
    {
        switch (setting)
        {
            case SSSliderSetting slider when slider.SettingId == SCP3114_SPAWN_PREFERENCE_ID:
                OnPreferenceChanged(hub, slider);
                break;

            case SSKeybindSetting key when key.SettingId == INVISIBILITY_ABILITY_KEY_ID:
                OnAbilityKey(hub, key);
                break;
        }
    }

    /// <summary>
    /// Handles changes to a player's SCP-3114 spawn preference and saves the updated value.
    /// </summary>
    /// <param name="hub">The player whose preference changed.</param>
    /// <param name="slider">The slider containing the updated preference value.</param>
    private static void OnPreferenceChanged(ReferenceHub hub, SSSliderSetting slider)
    {
        if (slider.SyncDragging)
            return;

        int value = slider.SyncIntValue;
        if (value == DataManager.SkeletonOverhaulData.GetUserScp3114Preference(hub))
            return;

        DataManager.SkeletonOverhaulData.SetUserScp3114Preference(hub, value);
        DataManager.SaveSkeletonOverhaulData();
    }

    /// <summary>
    /// Handles activation of the SCP-3114 invisibility ability through its configured keybind.
    /// </summary>
    /// <param name="hub">The player who activated the keybind.</param>
    /// <param name="key">The keybind setting containing the input state.</param>
    private static void OnAbilityKey(ReferenceHub hub, SSKeybindSetting key)
    {
        if (!key.SyncIsPressed)
            return;

        Player player = Player.Get(hub);
        if (player != null)
        {
            Scp3114InvisibilityAbility.OnAbility(player, key);
        }
    }
}
