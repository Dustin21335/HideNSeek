using GameNetcodeStuff;
using HideNSeek.Roles;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using Unity.Collections;
using Unity.Netcode;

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
            SyncRole(player, roleType);
        }

        private static void OnSyncRole(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out int playerId);
            reader.ReadValueSafe(out RoleType roleType);
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            Role role = player.GetComponent<Role>();
            if (role != null && role.RoleType == roleType) return;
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
                default:
                    return;
            }
            if (player == GameNetworkManager.Instance.localPlayerController) HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate("RolePicked", TranslationUtils.Translate(roleType.ToString())));
        }
    }
}
