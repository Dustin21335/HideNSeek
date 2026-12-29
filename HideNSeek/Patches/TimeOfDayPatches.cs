using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(TimeOfDay))]
    internal static class TimeOfDayPatches
    {
        [HarmonyPatch("DecideRandomDayEvents"), HarmonyPostfix]
        private static void DecideRandomDayEventsPostfix(TimeOfDay __instance)
        {
            if (Plugin.ConfigDisableWeather.Value) __instance.meteorShowerAtTime = -1f;
        }

        [HarmonyPatch("MoveGlobalTime"), HarmonyPrefix]
        private static void MoveGlobalTimePrefix(TimeOfDay __instance)
        {
            PlayerControllerB player = GameNetworkManager.Instance?.localPlayerController;
            if (player == null) return;
            Role role = player.GetComponent<Role>();
            if (role == null) return;
            if ((role is SeekerRole && Plugin.ConfigSeekerEnableRealtimeClock.Value) || (role is HiderRole && Plugin.ConfigHiderEnableRealtimeClock.Value)) HUDManager.Instance.SetClock(__instance.normalizedTimeOfDay, __instance.numberOfHours);
        }

        [HarmonyPatch(nameof(TimeOfDay.VoteShipToLeaveEarly)), HarmonyPrefix]
        private static bool VoteShipToLeaveEarlyPrefix()
        {
            return RoundUtils.CanVoteToLeaveEarly();
        }

        [HarmonyPatch("SetShipLeaveEarlyServerRpc"), HarmonyPrefix]
        private static bool SetShipLeaveEarlyServerRpcPrefix()
        {
            return !Plugin.ConfigDisableEarlyVoteLeave.Value;
        }
    }
}
