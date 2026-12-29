using HarmonyLib;
using HideNSeek.Networking;
using HideNSeek.Utils;
using System.Linq;
using System.Text;
using Unity.Netcode;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(GameNetworkManager))]
    internal static class GameNetworkManagerPatches
    {
        private static readonly string ModVersion = $"{MyPluginInfo.PLUGIN_GUID}/{MyPluginInfo.PLUGIN_VERSION}/{typeof(Plugin).Module.ModuleVersionId}";

        [HarmonyPatch(nameof(GameNetworkManager.SetConnectionDataBeforeConnecting)), HarmonyPostfix]
        private static void SetConnectionDataBeforeConnectingPostfix()
        {
            NetworkConfig networkConfig = NetworkManager.Singleton.NetworkConfig;
            networkConfig.ConnectionData = [.. networkConfig.ConnectionData, .. Encoding.ASCII.GetBytes($",{ModVersion}")];
        }

        [HarmonyPatch("ConnectionApproval"), HarmonyPostfix]
        private static void ConnectionApprovalPostfix(ref NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            if (!response.Approved || request.ClientNetworkId == NetworkManager.Singleton.LocalClientId) return;
            string[] connectionData = Encoding.ASCII.GetString(request.Payload).Split(',');
            if (connectionData.Contains(ModVersion)) return;
            bool hasMod = connectionData.Any(d => d.StartsWith($"{MyPluginInfo.PLUGIN_GUID}/"));
            response.Approved = false;
            response.Reason = TranslationUtils.Translate(hasMod ? "WrongVersion" : "ModMissing", MyPluginInfo.PLUGIN_VERSION);
        }

        [HarmonyPatch("SetInstanceValuesBackToDefault"), HarmonyPostfix]
        private static void SetInstanceValuesBackToDefaultPostfix()
        {
            ConfigNetworking.RestoreConfig();
        }
    }
}
