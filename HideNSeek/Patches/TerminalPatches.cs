using HarmonyLib;
using HideNSeek.Utils;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(Terminal))]
    internal static class TerminalPatches
    {
        [HarmonyPatch("LoadNewNodeIfAffordable"), HarmonyPrefix]
        private static bool LoadNewNodeIfAffordablePrefix(Terminal __instance, TerminalNode node, out int __state)
        {
            __state = node.itemCost;
            if ((node.buyItemIndex != -1 && Plugin.ConfigDisableItemPurchase.Value) || (node.buyVehicleIndex != -1 && Plugin.ConfigDisableVehiclePurchase.Value) || (node.shipUnlockableID != -1 && Plugin.ConfigDisableDecorationPurchase.Value))
            {
                TerminalNode disabledNode = ScriptableObject.CreateInstance<TerminalNode>();
                disabledNode.displayText = $"{TranslationUtils.Translate("CantBuy")}\n\n";
                disabledNode.clearPreviousText = true;
                disabledNode.terminalOptions = [];
                __instance.LoadNewNode(disabledNode);
                return false;
            }
            if (node.buyRerouteToMoon != -1 && node.buyRerouteToMoon != -2 && Plugin.ConfigEnableFreeMoons.Value) node.itemCost = 0;
            return true;
        }

        [HarmonyPatch("LoadNewNodeIfAffordable"), HarmonyPostfix]
        private static void LoadNewNodeIfAffordablePostfix(TerminalNode node, int __state)
        {
            node.itemCost = __state;
        }

        [HarmonyPatch(nameof(Terminal.LoadNewNode)), HarmonyPrefix]
        private static void LoadNewNodePrefix(TerminalNode node, ref int ___totalCostOfItems)
        {
            if (node.buyRerouteToMoon == -2 && Plugin.ConfigEnableFreeMoons.Value) ___totalCostOfItems = 0;
        }

        [HarmonyPatch(nameof(Terminal.BuyItemsServerRpc)), HarmonyPrefix]
        private static bool BuyItemsServerRpcPrefix()
        {
            return !Plugin.ConfigDisableItemPurchase.Value;
        }

        [HarmonyPatch(nameof(Terminal.BuyVehicleServerRpc)), HarmonyPrefix]
        private static bool BuyVehicleServerRpcPrefix()
        {
            return !Plugin.ConfigDisableVehiclePurchase.Value;
        }
    }
}
