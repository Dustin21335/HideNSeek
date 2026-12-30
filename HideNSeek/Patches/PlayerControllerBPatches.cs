using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Networking;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(PlayerControllerB))]
    internal static class PlayerControllerBPatches
    {
        [HarmonyPatch(nameof(PlayerControllerB.ConnectClientToPlayerObject)), HarmonyPostfix]
        private static void ConnectClientToPlayerObjectPostfix(PlayerControllerB __instance)
        {
            HUDManager.Instance.InvokeRepeating(nameof(HUDManager.UpdateWeightCounter), 0f, 0.5f);
            __instance.StartCoroutine(ShowRoleSelectionHelp(__instance));
        }

        private static IEnumerator ShowRoleSelectionHelp(PlayerControllerB player)
        {
            yield return new WaitForSeconds(4f);
            yield return new WaitUntil(() => !player.quickMenuManager.isMenuOpen);
            if (Plugin.ConfigShowRoleSelectionHelpMessage.Value && player.GetComponent<Role>() == null) HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate(Plugin.ConfigEnableRandomRoles.Value ? "RolesAreRandom" : "RoleSelectionHelp"));
        }

        [HarmonyPatch("BeginGrabObject"), HarmonyPrefix]
        private static bool BeginGrabObjectPrefix(PlayerControllerB __instance, int ___interactableObjectsMask, out float __state)
        {
            __state = __instance.grabDistance;
            Role role = __instance.GetComponent<Role>();
            if (role == null) return true;
            if (Plugin.ConfigHiderEnableFarLadderReach.Value && role is HiderRole && Physics.Raycast(__instance.gameplayCamera.transform.position, __instance.gameplayCamera.transform.forward, out RaycastHit ladderHit, Plugin.ConfigHiderFarLadderReach.Value, ___interactableObjectsMask) && ladderHit.collider.GetComponent<ExtensionLadderItem>() != null) __instance.grabDistance = Plugin.ConfigHiderFarLadderReach.Value;
            if (!Physics.Raycast(__instance.gameplayCamera.transform.position, __instance.gameplayCamera.transform.forward, out RaycastHit hit, __instance.grabDistance, ___interactableObjectsMask)) return true;
            GrabbableObject grabbableObject = hit.collider.GetComponent<GrabbableObject>();
            return grabbableObject == null || role.CanGrab(grabbableObject);
        }

        [HarmonyPatch("BeginGrabObject"), HarmonyPostfix]
        private static void BeginGrabObjectPostfix(PlayerControllerB __instance, float __state)
        {
            __instance.grabDistance = __state;
        }

        [HarmonyPatch("GrabObjectServerRpc"), HarmonyPrefix]
        private static void GrabObjectServerRpcPrefix(PlayerControllerB __instance, ref NetworkObjectReference grabbedObject)
        {
            if (!RpcUtils.IsExecuting(__instance) || !grabbedObject.TryGet(out NetworkObject networkObject)) return;
            Role role = __instance.GetComponent<Role>();
            if (role != null && role.CanGrab(networkObject.GetComponentInChildren<GrabbableObject>())) return;
            grabbedObject = default;
            if (role == null) HUDNetworking.DisplayTip(Plugin.ConfigEnableRandomRoles.Value ? "RolesAreRandom" : "PickRoleToGrab", __instance);
        }

        [HarmonyPatch("DiscardHeldObject"), HarmonyPrefix]
        private static bool DiscardHeldObjectPrefix(PlayerControllerB __instance)
        {
            Role role = __instance.GetComponent<Role>();
            GrabbableObject grabbableObject = __instance.currentlyHeldObjectServer;
            if (role == null || grabbableObject == null || grabbableObject is ExtensionLadderItem) return true;
            return !role.ShouldSpawnWith(grabbableObject.GetType());
        }

        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void UpdatePostfix(PlayerControllerB __instance)
        {
            if (!__instance.IsOwner || !__instance.isPlayerControlled) return;
            Role role = __instance.GetComponent<Role>();
            if ((role is HiderRole && Plugin.ConfigHiderEnableUnlimitedStamina.Value) || (role is SeekerRole && Plugin.ConfigSeekerEnableUnlimitedStamina.Value)) __instance.sprintMeter = 1f;
        }

        [HarmonyPatch(nameof(PlayerControllerB.ShowNameBillboard)), HarmonyPrefix]
        private static bool ShowNameBillboardPrefix(PlayerControllerB __instance)
        {
            return __instance.GetComponent<Role>() switch
            {
                SeekerRole => Plugin.ConfigSeekerEnableNameTag.Value,
                HiderRole => Plugin.ConfigHiderEnableNameTag.Value,
                _ => true
            };
        }

        [HarmonyPatch(nameof(PlayerControllerB.ShowNameBillboard)), HarmonyPostfix]
        private static void ShowNameBillboardPostfix(PlayerControllerB __instance)
        {
            Role role = __instance.GetComponent<Role>();
            __instance.usernameBillboardText.text = role != null && Plugin.ConfigEnableNameTagRoles.Value ? $"{role.Tag} {__instance.playerUsername}" : __instance.playerUsername;
        }

        [HarmonyPatch("KillPlayerServerRpc"), HarmonyPrefix]
        private static void KillPlayerServerRpcPrefix(PlayerControllerB __instance, out bool __state)
        {
            __state = RpcUtils.IsExecuting(__instance);
        }

        [HarmonyPatch("KillPlayerServerRpc"), HarmonyPostfix]
        private static void KillPlayerServerRpcPostfix(PlayerControllerB __instance, bool __state)
        {
            Role role = __instance.GetComponent<Role>();
            if (!__state || role is not (HiderRole or SeekerRole)) return;
            bool isHider = role is HiderRole;
            if (isHider ? Plugin.ConfigHiderEnableAnnounceDeath.Value : Plugin.ConfigSeekerEnableAnnounceDeath.Value) HUDNetworking.DisplayTip(isHider ? "HiderDied" : "SeekerDied");
            RoundUtils.CheckForWinner(__instance);
        }
    }
}
