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
    private static bool OnStatusChanged_Prefix(Scp3114Inventory __instance)
    {
        var config = SkeletonOverhaulPlugin.Instance.Config;

        if (!config.DestroyItemsOnReveal)
            return true;

        if (!__instance.Role.TryGetOwner(out var hub) || hub.inventory == null)
            return true;

        Inventory inventory = hub.inventory;

        var items = new List<ItemBase>(inventory.UserInventory.Items.Values);
        foreach (ItemBase item in items)
        {
            if (item == null)
                continue;

            if (ShouldDestroy(config.ItemDestroyChancePercent))
                inventory.ServerRemoveItem(item.ItemSerial, item.PickupDropModel);
            else
                inventory.ServerDropItem(item.ItemSerial);
        }

        var ammoTypes = new List<ItemType>(inventory.UserInventory.ReserveAmmo.Keys);
        foreach (ItemType ammoType in ammoTypes)
        {
            if (!inventory.UserInventory.ReserveAmmo.TryGetValue(ammoType, out ushort amount) || amount == 0)
                continue;

            if (ShouldDestroy(config.ItemDestroyChancePercent))
            {
                inventory.UserInventory.ReserveAmmo[ammoType] = 0;
                inventory.SendAmmoNextFrame = true;
            }
            else
            {
                inventory.ServerDropAmmo(ammoType, amount, checkMinimals: false);
            }
        }

        inventory.CurInstance = null;

        return false;
    }

    private static bool ShouldDestroy(float chancePercent)
    {
        return Random.Range(0f, 100f) < chancePercent;
    }
}