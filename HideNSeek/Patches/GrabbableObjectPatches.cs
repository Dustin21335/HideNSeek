using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(GrabbableObject))]
    internal static class GrabbableObjectPatches
    {
        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void UpdatePostfix(GrabbableObject __instance)
        {
            PlayerControllerB player = __instance.playerHeldBy;
            if (player == null || !__instance.IsOwner) return;
            Role role = player.GetComponent<Role>();
            if (role == null) return;
            if ((role is not SeekerRole || !Plugin.ConfigSeekerEnableUnlimitedBattery.Value) && (role is not HiderRole || !Plugin.ConfigHiderEnableUnlimitedBattery.Value)) return;
            if (!__instance.itemProperties.requiresBattery || __instance.insertedBattery == null) return;
            __instance.insertedBattery.charge = 1f;
            __instance.insertedBattery.empty = false;
        }
    }
}
