using BepInEx.Configuration;
using GameNetcodeStuff;
using HideNSeek.Networking;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HideNSeek.Utils
{
    internal static class RoundUtils
    {
        internal static bool RoundActive { get; set; }
        internal static bool TimeIsUp { get; set; }

        internal static string GetStartError()
        {
            PlayerControllerB[] players = StartOfRound.Instance.allPlayerScripts.Where(p => p != null && p.isPlayerControlled).ToArray();
            bool random = Plugin.ConfigEnableRandomRoles.Value;
            if (random && GetRandomPlayers().Count() < 2) return "NotEnoughPlayers";
            if (!random && !Plugin.ConfigEnableSpectators.Value && players.Any(p => p.GetComponent<SpectatorRole>() != null)) return "SpectatorsDisabled";
            if (!random && (players.Any(p => p.GetComponent<Role>() == null) || !players.Any(p => p.GetComponent<SeekerRole>() != null) || !players.Any(p => p.GetComponent<HiderRole>() != null))) return "RolesMissing";
            if (!Plugin.ConfigSeekerEnableCanEnterFactory.Value && !Plugin.ConfigSeekerEnableTeleportIntoFactory.Value && (Plugin.ConfigHiderEnableCanEnterFactory.Value || Plugin.ConfigHiderEnableTeleportIntoFactory.Value)) return "SeekersCantEnter";
            if (Plugin.ConfigSeekerEnableTeleportIntoFactory.Value && !Plugin.ConfigSeekerEnableCanExitFactory.Value && (Plugin.ConfigHiderEnableCanExitFactory.Value || !Plugin.ConfigHiderEnableTeleportIntoFactory.Value)) return "HidersCanStayOutside";
            return "";
        }

        internal static IEnumerable<PlayerControllerB> GetRandomPlayers()
        {
            return StartOfRound.Instance.allPlayerScripts.Where(p => p != null && p.isPlayerControlled && (!Plugin.ConfigEnableSpectators.Value || p.GetComponent<SpectatorRole>() == null));
        }

        internal static bool IsRoundOngoing()
        {
            return !TimeIsUp && IsRoleAlive<HiderRole>() && IsRoleAlive<SeekerRole>();
        }

        internal static bool CanVoteToLeaveEarly()
        {
            return !Plugin.ConfigDisableEarlyVoteLeave.Value && StartOfRound.Instance.allPlayerScripts.Any(p => p.isPlayerDead && p.GetComponent<SpectatorRole>() == null);
        }

        internal static bool AreSeekersReleased()
        {
            if (!StartOfRound.Instance.currentLevel.planetHasTime) return true;
            return TimeOfDay.Instance.timeHasStarted && TimeOfDay.Instance.hour >= DateTime.Parse(Plugin.ConfigSeekerReleaseTime.Value, CultureInfo.InvariantCulture).Hour - 6;
        }

        internal static IEnumerable<PlayerControllerB> GetAlivePlayers<T>(PlayerControllerB ignoredPlayer = null) where T : Role
        {
            return StartOfRound.Instance.allPlayerScripts.Where(p => p != null && p != ignoredPlayer && p.isPlayerControlled && !p.isPlayerDead && p.GetComponent<T>() != null);
        }

        internal static bool IsRoleAlive<T>(PlayerControllerB ignoredPlayer = null) where T : Role
        {
            return GetAlivePlayers<T>(ignoredPlayer).Any();
        }

        internal static string GetPlayersLeft<T>(ConfigEntry<string> color, string singularKey, string pluralKey) where T : Role
        {
            int count = GetAlivePlayers<T>().Count();
            return $"<color={ColorUtils.GetHex(color)}>{TranslationUtils.Translate(count == 1 ? singularKey : pluralKey, count)}</color>";
        }

        internal static bool ShouldLockShipDoors()
        {
            return Plugin.ConfigEnableLockShipDoorsAfterWin.Value && (StartOfRound.Instance.shipIsLeaving || !IsRoundOngoing()) && GetAlivePlayers<Role>().All(p => p.isInHangarShipRoom);
        }

        internal static void TeleportPlayersToShip(PlayerControllerB ignoredPlayer = null)
        {
            foreach (PlayerControllerB player in GetAlivePlayers<Role>(ignoredPlayer).Where(p => !p.isInHangarShipRoom)) PlayerNetworking.TeleportPlayer(player, false);
        }

        internal static void CheckForWinner(PlayerControllerB eliminatedPlayer = null)
        {
            bool hidersAlive = IsRoleAlive<HiderRole>(eliminatedPlayer);
            if (!RoundActive || hidersAlive == IsRoleAlive<SeekerRole>(eliminatedPlayer)) return;
            RoundActive = false;
            HUDNetworking.DisplayTip(hidersAlive ? "HidersWin" : "SeekersWin");
            if (hidersAlive ? Plugin.ConfigSeekerEnableTeleportToShipWhenAllDie.Value : Plugin.ConfigHiderEnableTeleportToShipWhenAllDie.Value) TeleportPlayersToShip(eliminatedPlayer);
            if (!StartOfRound.Instance.currentLevel.planetHasTime || Plugin.ConfigEnablePreventAutoLeave.Value || !(hidersAlive ? Plugin.ConfigSeekerEnableAutoLeaveWhenAllDie.Value : Plugin.ConfigHiderEnableAutoLeaveWhenAllDie.Value)) return;
            float leaveTime = Plugin.ConfigEnableInstantAutoLeave.Value ? 0f : (TimeOfDay.Instance.currentDayTime + TimeOfDay.Instance.lengthOfHours * 2f) / TimeOfDay.Instance.totalTime;
            if (leaveTime >= TimeOfDay.Instance.shipLeaveAutomaticallyTime) return;
            TimeOfDay.Instance.shipLeaveAutomaticallyTime = leaveTime;
            HUDNetworking.DisplayTip(Plugin.ConfigEnableInstantAutoLeave.Value ? "ShipLeaving" : "ShipLeavingLater");
        }
    }
}
