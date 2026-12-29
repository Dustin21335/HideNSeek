using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Menus;
using HideNSeek.Roles.Core;
using System.Linq;
using TMPro;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(QuickMenuManager))]
    internal static class QuickMenuManagerPatches
    {
        [HarmonyPatch("Start"), HarmonyPostfix]
        private static void StartPostfix(QuickMenuManager __instance)
        {
            RolesMenu.Create(__instance);
            foreach (TextMeshProUGUI nameText in __instance.playerListSlots.Select(s => s.usernameHeader))
            {
                nameText.enableWordWrapping = false;
                nameText.fontSizeMin = 6f;
                nameText.fontSizeMax = nameText.fontSize;
                nameText.enableAutoSizing = true;
            }
        }

        [HarmonyPatch(nameof(QuickMenuManager.AddUserToPlayerList)), HarmonyPostfix]
        private static void AddUserToPlayerListPostfix(string playerName, int playerObjectId)
        {
            RolesMenu.CrewNames[playerObjectId] = playerName;
        }

        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void UpdatePostfix(QuickMenuManager __instance)
        {
            if (!__instance.isMenuOpen) return;
            for (int i = 0; i < __instance.playerListSlots.Length; i++)
            {
                if (!__instance.playerListSlots[i].isConnected) continue;
                PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[i];
                Role role = player.GetComponent<Role>();
                __instance.playerListSlots[i].usernameHeader.text = role == null ? RolesMenu.GetCrewName(player) : $"[{role.RoleName}] {RolesMenu.GetCrewName(player)}";
            }
        }

        [HarmonyPatch(nameof(QuickMenuManager.CloseQuickMenuPanels)), HarmonyPostfix]
        private static void CloseQuickMenuPanelsPostfix(QuickMenuManager __instance)
        {
            RolesMenu rolesMenu = __instance.menuContainer.GetComponentInChildren<RolesMenu>(true);
            if (rolesMenu != null) rolesMenu.gameObject.SetActive(false);
        }
    }
}
