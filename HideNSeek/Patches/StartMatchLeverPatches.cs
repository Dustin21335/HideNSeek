using HarmonyLib;
using HideNSeek.Roles;
using HideNSeek.Utils;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(StartMatchLever))]
    internal static class StartMatchLeverPatches
    {
        [HarmonyPatch(nameof(StartMatchLever.LeverAnimation)), HarmonyPrefix]
        private static bool LeverAnimationPrefix()
        {
            string reasonKey = "";
            if (StartOfRound.Instance.inShipPhase) reasonKey = RoundUtils.GetStartError();
            else if (RoundUtils.IsRoundOngoing()) reasonKey = TranslationUtils.Translate("CantLeave", TranslationUtils.Translate(RoundUtils.IsRoleAlive<SeekerRole>() ? "Seekers" : "Hiders"));
            if (reasonKey != "") HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate(reasonKey));
            return reasonKey == "";
        }

        [HarmonyPatch(nameof(StartMatchLever.EndGame)), HarmonyPrefix]
        private static bool EndGamePrefix()
        {
            return !RoundUtils.IsRoundOngoing();
        }

        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("CancelStartGame"), HarmonyPostfix]
        private static void CancelStartGamePostfix(StartMatchLever __instance)
        {
            if (__instance.IsServer || GameNetworkManager.Instance.gameHasStarted) __instance.triggerScript.interactable = true;
        }
    }
}