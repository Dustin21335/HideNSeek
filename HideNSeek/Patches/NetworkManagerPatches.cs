using HarmonyLib;
using HideNSeek.Networking;
using Unity.Netcode;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(NetworkManager))]
    internal static class NetworkManagerPatches
    {
        [HarmonyPatch("Initialize"), HarmonyPostfix]
        private static void InitializePostfix()
        {
            ConfigNetworking.RegisterMessages();
            RoleNetworking.RegisterMessages();
            PlayerNetworking.RegisterMessages();
            HUDNetworking.RegisterMessages();
        }
    }
}
