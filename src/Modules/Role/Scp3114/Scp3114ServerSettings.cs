using LabApi.Features.Wrappers;
using SkeletonOverhaul.Data;
using SkeletonOverhaul.Modules.Role.Scp3114.Ability;
using UnityEngine;
using UserSettings.ServerSpecific;

namespace SkeletonOverhaul.Modules.Role.Scp3114;

internal static class Scp3114ServerSettings
{
    private const int SCP3114_SPAWN_PREFERENCE_ID = 311403;
    private const int INVISIBILITY_ABILITY_KEY_ID = 311404;

    private static SSGroupHeader PreferenceGroupHeader = null!;
    private static SSSliderSetting Scp3114PreferenceSlider = null!;
    private static SSGroupHeader AbilityGroupHeader = null!;
    private static SSKeybindSetting AbilityKeybind = null!;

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

    public static void Uninitialize()
    {
        ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnValueReceived;
        ServerSpecificSettingsSync.DefinedSettings =
            [.. (ServerSpecificSettingsSync.DefinedSettings ?? []).Where(s =>
                s != Scp3114PreferenceSlider && s != PreferenceGroupHeader &&
                s != AbilityKeybind && s != AbilityGroupHeader)];

        ServerSpecificSettingsSync.SendToAll();
    }

    internal static void SyncSetting(Player player)
    {
        int saved = DataManager.SkeletonOverhaulData.GetUserScp3114Preference(player.ReferenceHub);

        var perPlayer = new SSSliderSetting(SCP3114_SPAWN_PREFERENCE_ID, "SCP-3114", -5, 5, saved, true, valueToStringFormat: "0");

        var list = (ServerSpecificSettingsSync.DefinedSettings ?? [])
            .Select(s => s.SettingId == SCP3114_SPAWN_PREFERENCE_ID ? perPlayer : s)
            .ToArray();

        ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub, list);
    }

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