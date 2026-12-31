using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Networking;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
// ReSharper disable InconsistentNaming
// ReSharper disable Unity.PerformanceCriticalCodeInvocation
// ReSharper disable Unity.PreferAddressByIdToGraphicsParams

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(StartOfRound))]
    internal static class StartOfRoundPatches
    {
        [HarmonyPatch(nameof(StartOfRound.OnClientConnect)), HarmonyPrefix]
        private static void OnClientConnectPrefix(StartOfRound __instance)
        {
            if (!__instance.IsServer) return;
            ConfigNetworking.SyncConfig();
            RoleNetworking.SyncRoles();
        }

        [HarmonyPatch(nameof(StartOfRound.OnPlayerDC)), HarmonyPostfix]
        private static void OnPlayerDCPostfix(StartOfRound __instance, int playerObjectNumber)
        {
            PlayerControllerB player = __instance.allPlayerScripts[playerObjectNumber];
            Role role = player.GetComponent<Role>();
            if (role == null || player.isPlayerControlled) return;
            if (__instance.IsServer && !__instance.inShipPhase) RoundUtils.CheckForWinner(player);
            Object.Destroy(role);
        }

        [HarmonyPatch(nameof(StartOfRound.BuyShipUnlockableServerRpc)), HarmonyPrefix]
        private static bool BuyShipUnlockableServerRpcPrefix()
        {
            return !Plugin.ConfigDisableDecorationPurchase.Value;
        }

        [HarmonyPatch(nameof(StartOfRound.StartGame)), HarmonyPrefix]
        private static bool StartGamePrefix(StartOfRound __instance)
        {
            string reasonKey = __instance.IsServer && __instance.inShipPhase ? RoundUtils.GetStartError() : "";
            if (reasonKey == "")
            {
                if (__instance.IsServer && __instance.inShipPhase && Plugin.ConfigEnableRandomRoles.Value) RoleNetworking.RandomizeRoles();
                return true;
            }
            HUDNetworking.DisplayTip(reasonKey);
            Object.FindObjectOfType<StartMatchLever>().CancelStartGameClientRpc();
            return false;
        }

        [HarmonyPatch(nameof(StartOfRound.EndGameServerRpc)), HarmonyPrefix]
        private static bool EndGameServerRpcPrefix()
        {
            return !RoundUtils.IsRoundOngoing();
        }

        [HarmonyPatch("PassTimeToNextDay"), HarmonyPrefix]
        private static void PassTimeToNextDayPrefix()
        {
            if (Plugin.ConfigDisableQuota.Value) TimeOfDay.Instance.timeUntilDeadline = TimeOfDay.Instance.totalTime * TimeOfDay.Instance.quotaVariables.deadlineDaysAmount;
        }

        [HarmonyPatch("ShipHasLeft"), HarmonyPostfix]
        private static void ShipHasLeftPostfix(StartOfRound __instance)
        {
            if (!__instance.IsServer) return;
            foreach (PlayerControllerB player in __instance.allPlayerScripts)
            {
                if (player != null && player.isPlayerControlled) player.DropAllHeldItemsAndSyncNonexact();
            }
            foreach (GrabbableObject item in Object.FindObjectsOfType<GrabbableObject>())
            {
                if (item?.NetworkObject == null) continue;
                if (item is FlashlightItem { usingPlayerHelmetLight: true, playerHeldBy: not null } flashlight)
                {
                    flashlight.playerHeldBy.helmetLight.enabled = false;
                    flashlight.playerHeldBy.pocketedFlashlight = null;
                    flashlight.usingPlayerHelmetLight = false;
                }
                if (item.NetworkObject.IsSpawned) item.NetworkObject.Despawn();
            }
        }

        [HarmonyPatch("SetPlanetsWeather"), HarmonyPostfix]
        private static void SetPlanetsWeatherPostfix(StartOfRound __instance)
        {
            if (!Plugin.ConfigDisableWeather.Value) return;
            foreach (SelectableLevel level in __instance.levels) level.currentWeather = LevelWeatherType.None;
        }

        [HarmonyPatch("ShipLeaveAutomatically"), HarmonyPrefix]
        private static bool ShipLeaveAutomaticallyPrefix(StartOfRound __instance)
        {
            if (__instance.allPlayersDead || __instance.shipIsLeaving || !Plugin.ConfigEnablePreventAutoLeave.Value) return true;
            if (!Plugin.ConfigEnableHidersWinAtMidnight.Value) return false;
            if (__instance.IsServer && RoundUtils.RoundActive) HUDNetworking.DisplayTip("HidersWin");
            RoundUtils.RoundActive = false;
            RoundUtils.TimeIsUp = true;
            return false;
        }

        [HarmonyPatch("ShipLeaveAutomatically"), HarmonyPostfix]
        private static void ShipLeaveAutomaticallyPostfix(StartOfRound __instance, bool __runOriginal)
        {
            if (!__runOriginal || !__instance.IsServer || __instance.allPlayersDead || __instance.shipIsLeaving) return;
            if (RoundUtils.RoundActive) HUDNetworking.DisplayTip("HidersWin");
            RoundUtils.RoundActive = false;
            if (Plugin.ConfigEnableTeleportPlayersToShipOnAutoLeave.Value) RoundUtils.TeleportPlayersToShip();
        }

        [HarmonyPatch("TeleportPlayerInShipIfOutOfRoomBounds"), HarmonyPrefix]
        private static bool TeleportPlayerInShipIfOutOfRoomBoundsPrefix()
        {
            return !GameNetworkManager.Instance.localPlayerController.isInsideFactory;
        }

        [HarmonyPatch(nameof(StartOfRound.openingDoorsSequence)), HarmonyPostfix]
        private static void OpeningDoorsSequencePostfix(StartOfRound __instance)
        {
            RoundUtils.TimeIsUp = false;
            __instance.StartCoroutine(LockShipDoors(__instance));
            __instance.StartCoroutine(StartSpectating());
            if (!__instance.IsServer) return;
            __instance.StartCoroutine(GiveItems(__instance));
            __instance.StartCoroutine(TeleportPlayers(__instance));
        }

        private static IEnumerator GiveItems(StartOfRound instance)
        {
            foreach (PlayerControllerB player in RoundUtils.GetAlivePlayers<Role>()) player.DropAllHeldItemsAndSyncNonexact();
            yield return new WaitUntil(() => instance.shipDoorsEnabled);
            foreach (PlayerControllerB player in RoundUtils.GetAlivePlayers<Role>())
            {
                Role role = player.GetComponent<Role>();
                foreach (Type itemType in role.GetAllowedItems().Keys.Where(role.ShouldSpawnWith))
                {
                    Item item = instance.allItemsList.itemsList.FirstOrDefault(i => i != null && i.spawnPrefab != null && i.spawnPrefab.GetComponent(itemType) != null);
                    if (item == null) continue;
                    for (int i = 0; i < role.GetItemLimit(itemType); i++) PlayerNetworking.GiveItem(player, item);
                }
            }
        }

        private static IEnumerator LockShipDoors(StartOfRound instance)
        {
            HangarShipDoor hangarShipDoor = Object.FindObjectOfType<HangarShipDoor>();
            if (Plugin.ConfigSeekerEnableLockInsideShip.Value && GameNetworkManager.Instance.localPlayerController.GetComponent<SeekerRole>() != null)
            {
                hangarShipDoor.enabled = false;
                hangarShipDoor.shipDoorsAnimator.enabled = false;
                yield return new WaitUntil(() => RoundUtils.AreSeekersReleased() || instance.shipIsLeaving);
                hangarShipDoor.enabled = true;
                hangarShipDoor.shipDoorsAnimator.enabled = true;
                hangarShipDoor.shipDoorsAnimator.SetBool("Closed", instance.shipIsLeaving || RoundUtils.ShouldLockShipDoors());
            }
            yield return new WaitUntil(() => instance.shipHasLanded || instance.shipIsLeaving);
            yield return new WaitUntil(() => instance.inShipPhase || RoundUtils.ShouldLockShipDoors());
            if (instance.inShipPhase) yield break;
            hangarShipDoor.PlayDoorAnimation(true);
            hangarShipDoor.SetDoorButtonsEnabled(false);
            hangarShipDoor.enabled = false;
            yield return new WaitUntil(() => instance.inShipPhase);
            hangarShipDoor.enabled = true;
        }

        private static IEnumerator StartSpectating()
        {
            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player.GetComponent<SpectatorRole>() == null) yield break;
            yield return new WaitUntil(player.AllowPlayerDeath);
            player.KillPlayer(Vector3.zero, false);
        }

        private static IEnumerator TeleportPlayers(StartOfRound instance)
        {
            yield return new WaitUntil(() => instance.shipDoorsEnabled);
            yield return null;
            RoundUtils.RoundActive = true;
            RoundUtils.CheckForWinner();
            if (!RoundUtils.RoundActive || RoundManager.FindMainEntranceScript() == null) yield break;
            if (Plugin.ConfigHiderEnableTeleportIntoFactory.Value)
            {
                foreach (PlayerControllerB hider in RoundUtils.GetAlivePlayers<HiderRole>())
                {
                    PlayerNetworking.TeleportPlayer(hider, true);
                    HUDNetworking.DisplayTip("FindHidingSpot", hider);
                }
            }
            while (!RoundUtils.AreSeekersReleased())
            {
                if (instance.shipIsLeaving) yield break;
                foreach (PlayerControllerB seeker in RoundUtils.GetAlivePlayers<SeekerRole>().Where(p => Plugin.ConfigSeekerEnableLockInsideShip.Value && !instance.shipBounds.bounds.Contains(p.transform.position))) PlayerNetworking.TeleportPlayer(seeker, false);
                yield return new WaitForSeconds(1f);
            }
            if (!Plugin.ConfigSeekerEnableTeleportIntoFactory.Value || !RoundUtils.RoundActive) yield break;
            foreach (PlayerControllerB seeker in RoundUtils.GetAlivePlayers<SeekerRole>()) PlayerNetworking.TeleportPlayer(seeker, true);
            if (Plugin.ConfigSeekerEnableAnnounceEntrance.Value) HUDNetworking.DisplayTip("SeekerEntered");
        }
    }
}
