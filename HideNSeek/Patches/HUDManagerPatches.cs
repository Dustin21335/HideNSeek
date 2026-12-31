using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(HUDManager))]
    internal static class HUDManagerPatches
    {
        private static readonly AccessTools.FieldRef<HUDManager, Coroutine> TipsPanelCoroutine = AccessTools.FieldRefAccess<HUDManager, Coroutine>("tipsPanelCoroutine");
        private static readonly List<(string Header, string Body, bool IsWarning)> WaitingTips = [];
        private static string _currentTip;
        private static bool _displayingTip;

        [HarmonyPatch("Awake"), HarmonyPostfix]
        private static void AwakePostfix(HUDManager __instance)
        {
            WaitingTips.Clear();
            _currentTip = null;
            __instance.StartCoroutine(DisplayTips(__instance));
        }

        [HarmonyPatch(nameof(HUDManager.DisplayTip)), HarmonyPrefix]
        private static bool DisplayTipPrefix(string headerText, string bodyText, bool isWarning, bool useSave)
        {
            if (useSave || _displayingTip) return true;
            WaitingTips.RemoveAll(t => t.Body == bodyText);
            if (WaitingTips.Count > 0 || _currentTip != bodyText) WaitingTips.Add((headerText, bodyText, isWarning));
            return false;
        }

        private static IEnumerator DisplayTips(HUDManager instance)
        {
            while (instance != null)
            {
                yield return new WaitUntil(() => WaitingTips.Count > 0 && TipsPanelCoroutine(instance) == null);
                (string header, string body, bool isWarning) = WaitingTips[0];
                WaitingTips.RemoveAt(0);
                _currentTip = body;
                _displayingTip = true;
                instance.DisplayTip(header, body, isWarning);
                _displayingTip = false;
                PlayerControllerB player = GameNetworkManager.Instance?.localPlayerController;
                bool isDead = player != null && player.isPlayerDead;
                if (isDead)
                {
                    instance.spectatorTipText.text = body;
                    instance.spectatorTipText.enabled = true;
                }
                yield return new WaitForSeconds(5f);
                if (isDead) instance.spectatorTipText.enabled = false;
                _currentTip = null;
            }
        }

        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void UpdatePostfix(HUDManager __instance)
        {
            PlayerControllerB player = GameNetworkManager.Instance?.localPlayerController;
            if (player == null || !player.isPlayerDead || TimeOfDay.Instance.shipLeavingAlertCalled || !ShouldHideVoteText()) return;
            __instance.holdButtonToEndGameEarlyText.text = "";
            __instance.holdButtonToEndGameEarlyVotesText.text = "";
            __instance.holdButtonToEndGameEarlyMeter.gameObject.SetActive(false);
        }

        [HarmonyPatch("DisplaySpectatorVoteTip"), HarmonyPrefix]
        private static bool DisplaySpectatorVoteTipPrefix()
        {
            return !ShouldHideVoteText();
        }

        private static bool ShouldHideVoteText()
        {
            return Plugin.ConfigDisableEarlyVoteLeaveText.Value && !RoundUtils.CanVoteToLeaveEarly();
        }

        [HarmonyPatch(nameof(HUDManager.DisplayDaysLeft)), HarmonyPrefix]
        private static bool DisplayDaysLeftPrefix()
        {
            return !Plugin.ConfigDisableQuota.Value;
        }

        [HarmonyPatch(nameof(HUDManager.SetClockVisible)), HarmonyPrefix]
        private static void SetClockVisiblePrefix(ref bool visible)
        {
            PlayerControllerB player = GameNetworkManager.Instance?.localPlayerController;
            if (player == null) return;
            Role role = player.GetComponent<Role>();
            if (role == null) return;
            if ((role is SeekerRole && Plugin.ConfigSeekerEnableAlwaysShowClock.Value) || (role is HiderRole && Plugin.ConfigHiderEnableAlwaysShowClock.Value)) visible = true;
        }

        [HarmonyPatch(nameof(HUDManager.UpdateWeightCounter)), HarmonyPostfix]
        private static void UpdateWeightCounterPostfix(HUDManager __instance)
        {
            Role role = GameNetworkManager.Instance.localPlayerController?.GetComponent<Role>();
            if (role == null) return;
            if (role is SpectatorRole)
            {
                __instance.weightCounter.text = role.RoleName;
                return;
            }
            bool isHider = role is HiderRole;
            bool showRole = isHider ? Plugin.ConfigHiderEnableRoleHUD.Value : Plugin.ConfigSeekerEnableRoleHUD.Value;
            bool showSeekersLeft = isHider ? Plugin.ConfigHiderEnableSeekersLeftHUD.Value : Plugin.ConfigSeekerEnableSeekersLeftHUD.Value;
            bool showHidersLeft = isHider ? Plugin.ConfigHiderEnableHidersLeftHUD.Value : Plugin.ConfigSeekerEnableHidersLeftHUD.Value;
            bool showNextTaunt = isHider ? Plugin.ConfigHiderEnableNextTauntHUD.Value : Plugin.ConfigSeekerEnableNextTauntHUD.Value;
            List<string> lines = [];
            if (showSeekersLeft) lines.Add(RoundUtils.GetPlayersLeft<SeekerRole>(Plugin.ConfigSeekerHUDColor, "SeekerLeft", "SeekersLeft"));
            if (showHidersLeft) lines.Add(RoundUtils.GetPlayersLeft<HiderRole>(Plugin.ConfigHiderHUDColor, "HiderLeft", "HidersLeft"));
            HiderRole[] hiders = [.. RoundUtils.GetAlivePlayers<HiderRole>().Select(p => p.GetComponent<HiderRole>())];
            if (showNextTaunt && Plugin.ConfigHiderEnableTaunts.Value && Plugin.ConfigHiderEnableForcedTaunts.Value && hiders.Any(h => h.TauntsStarted))
            {
                int seconds = role is HiderRole hider ? hider.SecondsUntilTaunt : hiders.Min(h => h.SecondsUntilTaunt);
                lines.Add(TranslationUtils.Translate("NextTaunt", seconds));
            }
            string text = string.Join("\n", lines);
            string color = ColorUtils.GetHex(isHider ? Plugin.ConfigHiderHUDColor : Plugin.ConfigSeekerHUDColor);
            if (showRole) text = $"<color={color}>{role.RoleName}</color>\n<size=70%>{text}</size>";
            if (text != "") __instance.weightCounter.text = text;
        }

        [HarmonyPatch("AddChatMessage"), HarmonyPrefix]
        private static void AddChatMessagePrefix(ref string nameOfUserWhoTyped, int playerWhoSent)
        {
            if (!Plugin.ConfigEnableChatRoleTags.Value || string.IsNullOrEmpty(nameOfUserWhoTyped)) return;
            PlayerControllerB player = playerWhoSent >= 0 ? StartOfRound.Instance.allPlayerScripts[playerWhoSent] : GameNetworkManager.Instance.localPlayerController;
            if (player == null) return;
            Role role = player.GetComponent<Role>();
            if (role != null) nameOfUserWhoTyped = $"{role.Tag} {nameOfUserWhoTyped}";
        }

        [HarmonyPatch("AddPlayerChatMessageClientRpc"), HarmonyPrefix]
        private static void AddPlayerChatMessagePrefix(int playerId)
        {
            if (!Plugin.ConfigEnableGlobalChat.Value) return;
            PlayerControllerB localPlayer = GameNetworkManager.Instance.localPlayerController;
            PlayerControllerB sender = StartOfRound.Instance.allPlayerScripts[playerId];
            if (localPlayer == null || sender == null) return;
            if (localPlayer.isPlayerDead != sender.isPlayerDead) return;
            localPlayer.holdingWalkieTalkie = true;
            sender.holdingWalkieTalkie = true;
        }

        [HarmonyPatch(typeof(HUDManager), "SubmitChat_performed"), HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> SubmitChat_performedTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo setTrigger = AccessTools.Method(typeof(Animator), nameof(Animator.SetTrigger), [typeof(string)]);
            MethodInfo replacement = AccessTools.Method(typeof(HUDManager), nameof(SetTriggerReplaced));
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(setTrigger))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                }
                yield return instruction;
            }
        }

        private static void SetTriggerReplaced(Animator animator, string trigger)
        {
            if (!Plugin.ConfigEnableGlobalChat.Value || !Plugin.ConfigDisableChatDistanceWarning.Value) animator.SetTrigger(trigger);
        }
    }
}
