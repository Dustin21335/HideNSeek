using HarmonyLib;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(ExtensionLadderItem))]
    internal static class ExtensionLadderItemPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("StartLadderAnimation"), HarmonyPostfix]
        private static void StartLadderAnimationPostfix(ExtensionLadderItem __instance)
        {
            Role role = GameNetworkManager.Instance.localPlayerController.GetComponent<Role>();
            if (role == null) return;
            bool disableKillZone = role switch
            {
                SeekerRole => Plugin.ConfigSeekerDisableLadderKillZone.Value,
                HiderRole => Plugin.ConfigHiderDisableLadderKillZone.Value,
                _ => false
            };
            __instance.killTrigger.gameObject.SetActive(!disableKillZone);
        }
    }
}
