using GameNetcodeStuff;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HideNSeek.Networking
{
    internal static class RoleNetworking
    {
        private const string RequestRoleMessage = $"{MyPluginInfo.PLUGIN_GUID}.RequestRole";
        private const string SyncRoleMessage = $"{MyPluginInfo.PLUGIN_GUID}.SyncRole";

        internal static void RegisterMessages()
        {
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(RequestRoleMessage, OnRequestRole);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(SyncRoleMessage, OnSyncRole);
        }

        internal static void RequestRole(RoleType roleType)
        {
            using FastBufferWriter writer = new(sizeof(RoleType), Allocator.Temp);
            writer.WriteValueSafe(roleType);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(RequestRoleMessage, NetworkManager.ServerClientId, writer);
        }

        internal static void RandomizeRoles()
        {
            PlayerControllerB[] players = [.. RoundUtils.GetRandomPlayers().OrderBy(p => Random.value)];
            int seekers = Mathf.Clamp(players.Length / Plugin.ConfigPlayersPerSeeker.Value, 1, players.Length - 1);
            for (int i = 0; i < players.Length; i++)
            {
                SyncRole(players[i], RoleType.None);
                SyncRole(players[i], i < seekers ? RoleType.Seeker : RoleType.Hider);
            }
        }

        internal static void SyncRoles()
        {
            foreach (PlayerControllerB player in StartOfRound.Instance.allPlayerScripts)
            {
                Role role = player.GetComponent<Role>();
                if (role != null) SyncRole(player, role.RoleType);
            }
        }

        private static void SyncRole(PlayerControllerB player, RoleType roleType)
        {
            using FastBufferWriter writer = new(sizeof(int) + sizeof(RoleType), Allocator.Temp);
            writer.WriteValueSafe((int)player.playerClientId);
            writer.WriteValueSafe(roleType);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(SyncRoleMessage, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private static void OnRequestRole(ulong senderClientId, FastBufferReader reader)
        {
            if (!StartOfRound.Instance.ClientPlayerList.TryGetValue(senderClientId, out int playerId)) return;
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            if (!StartOfRound.Instance.inShipPhase || StartOfRound.Instance.beganLoadingNewLevel)
            {
                HUDNetworking.DisplayTip("PickRoleInOrbit", player);
                return;
            }
            reader.ReadValueSafe(out RoleType roleType);
            if (roleType == RoleType.Spectator && !Plugin.ConfigEnableSpectators.Value)
            {
                HUDNetworking.DisplayTip("SpectatorsDisabled", player);
                return;
            }
            if (Plugin.ConfigEnableRandomRoles.Value)
            {
                if (roleType != RoleType.Spectator)
                {
                    HUDNetworking.DisplayTip("RolesAreRandom", player);
                    return;
                }
                if (player.GetComponent<SpectatorRole>() != null) roleType = RoleType.None;
            }
            SyncRole(player, roleType);
        }

        private static void OnSyncRole(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out int playerId);
            reader.ReadValueSafe(out RoleType roleType);
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            Role role = player.GetComponent<Role>();
            if ((role == null ? RoleType.None : role.RoleType) == roleType) return;
            switch (roleType)
            {
                case RoleType.Hider:
                    Role.Assign<HiderRole>(player.gameObject);
                    break;
                case RoleType.Seeker:
                    Role.Assign<SeekerRole>(player.gameObject);
                    break;
                case RoleType.Spectator:
                    Role.Assign<SpectatorRole>(player.gameObject);
                    break;
                case RoleType.None:
                    Object.DestroyImmediate(role);
                    return;
                default:
                    return;
            }
            if (player == GameNetworkManager.Instance.localPlayerController) HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate("RolePicked", TranslationUtils.Translate(roleType.ToString())));
        }
    }
}
