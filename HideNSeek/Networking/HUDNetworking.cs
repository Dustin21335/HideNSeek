using GameNetcodeStuff;
using HideNSeek.Utils;
using Unity.Collections;
using Unity.Netcode;

namespace HideNSeek.Networking
{
    internal static class HUDNetworking
    {
        private const string DisplayTipMessage = $"{MyPluginInfo.PLUGIN_GUID}.DisplayTip";

        internal static void RegisterMessages()
        {
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(DisplayTipMessage, OnDisplayTip);
        }

        internal static void DisplayTip(string key, PlayerControllerB player = null)
        {
            using FastBufferWriter writer = new(FastBufferWriter.GetWriteSize(key), Allocator.Temp);
            writer.WriteValueSafe(key);
            if (player == null) NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(DisplayTipMessage, writer);
            else NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(DisplayTipMessage, player.actualClientId, writer);
        }

        private static void OnDisplayTip(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out string key);
            HUDManager.Instance.DisplayTip("HideNSeek", TranslationUtils.Translate(key));
        }
    }
}
