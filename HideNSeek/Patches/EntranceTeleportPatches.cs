using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Networking;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(EntranceTeleport))]
    internal static class EntranceTeleportPatches
    {
        [HarmonyPatch(nameof(EntranceTeleport.TeleportPlayer)), HarmonyPrefix]
        private static bool TeleportPlayerPrefix(EntranceTeleport __instance)
        {
            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player == null) return true;
            if (!IsAllowedToUse(__instance, player))
            {
                HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate(__instance.isEntranceToBuilding ? "CantUseEntrance" : "CantUseExit"));
                return false;
            }
            if (__instance.isEntranceToBuilding && player.GetComponent<HiderRole>() != null) HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate("FindHidingSpot"));
            return true;
        }

        [HarmonyPatch(nameof(EntranceTeleport.TeleportPlayerServerRpc)), HarmonyPrefix]
        private static bool TeleportPlayerServerRpcPrefix(EntranceTeleport __instance, int playerObj)
        {
            if (!RpcUtils.IsExecuting(__instance)) return true;
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerObj];
            if (!IsAllowedToUse(__instance, player))
            {
                PlayerNetworking.TeleportPlayer(player, !__instance.isEntranceToBuilding);
                return false;
            }
            if (__instance.isEntranceToBuilding && player.GetComponent<SeekerRole>() != null && Plugin.ConfigSeekerEnableAnnounceEntrance.Value) HUDNetworking.DisplayTip("SeekerEntered");
            return true;
        }

        private static bool IsAllowedToUse(EntranceTeleport entrance, PlayerControllerB player)
        {
            if (!RoundUtils.IsRoundOngoing()) return true;
            return player.GetComponent<Role>() switch
            {
                SeekerRole => entrance.isEntranceToBuilding ? Plugin.ConfigSeekerEnableCanEnterFactory.Value : Plugin.ConfigSeekerEnableCanExitFactory.Value,
                HiderRole => entrance.isEntranceToBuilding ? Plugin.ConfigHiderEnableCanEnterFactory.Value : Plugin.ConfigHiderEnableCanExitFactory.Value,
                _ => true
            };
        }
    }
}
