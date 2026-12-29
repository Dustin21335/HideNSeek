using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Roles;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(ManualCameraRenderer))]
    internal static class ManualCameraRendererPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void UpdatePostfix(ManualCameraRenderer __instance)
        {
            if (!Plugin.ConfigSeekerDisableShipMonitor.Value || StartOfRound.Instance.inShipPhase || __instance != StartOfRound.Instance.mapScreen || __instance.overrideCameraForOtherUse) return;
            PlayerControllerB player = GameNetworkManager.Instance.localPlayerController;
            if (player == null || player.GetComponent<SeekerRole>() == null) return;
            __instance.mapCamera.enabled = false;
            __instance.headMountedCam.enabled = false;
        }
    }
}
