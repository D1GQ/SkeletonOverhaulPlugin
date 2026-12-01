using HarmonyLib;
using InventorySystem;
using InventorySystem.Items;
using PlayerRoles.PlayableScps.Scp3114;
using Random = UnityEngine.Random;

namespace SkeletonOverhaul.Patches.Server.RoleSystem.Scps.Scp3114;

[HarmonyPatch]
internal static class Scp3114InventoryPatch
{
    [HarmonyPatch(typeof(Scp3114Inventory), nameof(Scp3114Inventory.OnStatusChanged))]
    [HarmonyPrefix]
    private static bool Scp3114Inventory_OnStatusChanged_Prefix(Scp3114Inventory __instance)
    {
        // Allow the original method to execute when item destruction is disabled.
        if (!SkeletonOverhaulPlugin.Instance.Config.DestroyItemsOnReveal)
            return true;

        // Ensure the SCP-3114 has a valid owner with an initialized inventory.
        if (!__instance.Role.TryGetOwner(out var hub) || hub.inventory == null)
            return true;

        Inventory inventory = hub.inventory;

        var items = new List<ItemBase>(inventory.UserInventory.Items.Values);
        foreach (ItemBase item in items)
        {
            if (item == null)
                continue;

            // Randomly destroy the item or drop it.
            if (ShouldDestroy(SkeletonOverhaulPlugin.Instance.Config.ItemDestroyChancePercent))
                inventory.ServerRemoveItem(item.ItemSerial, null);
            else
                inventory.ServerDropItem(item.ItemSerial);
        }

        var ammoTypes = new List<ItemType>(inventory.UserInventory.ReserveAmmo.Keys);
        foreach (ItemType ammoType in ammoTypes)
        {
            // Skip ammunition types that no longer exist or have no reserved ammunition.
            if (!inventory.UserInventory.ReserveAmmo.TryGetValue(ammoType, out ushort amount) || amount == 0)
                continue;

            // Randomly destroy the ammunition or drop it.
            if (ShouldDestroy(SkeletonOverhaulPlugin.Instance.Config.ItemDestroyChancePercent))
            {
                // Remove all stored ammunition of this type and synchronize the change with clients.
                inventory.UserInventory.ReserveAmmo[ammoType] = 0;
            }
            else
            {
                // Drop the stored ammunition without applying minimum ammunition restrictions.
                inventory.ServerDropAmmo(ammoType, amount, checkMinimals: false);
            }
        }
        inventory.SendAmmoNextFrame = true;

        // Clear the current inventory time instance after processing its contents.
        inventory.CurInstance = null;

        return false;
    }

    private static bool ShouldDestroy(float chancePercent)
    {
        return Random.Range(0f, 100f) < chancePercent;
    }
}