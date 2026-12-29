using BepInEx.Configuration;
using HideNSeek.Utils;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;

namespace HideNSeek.Networking
{
    internal static class ConfigNetworking
    {
        private const string SyncConfigMessage = $"{MyPluginInfo.PLUGIN_GUID}.SyncConfig";

        private static readonly Dictionary<ConfigDefinition, string> HostValues = [];

        internal static void RegisterMessages()
        {
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(SyncConfigMessage, OnSyncConfig);
        }

        internal static void SyncConfig()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            using FastBufferWriter writer = new(4096, Allocator.Temp, 65536);
            ConfigDefinition[] definitions = [.. Plugin.Config.Keys.Where(d => d != Plugin.ConfigLanguage.Definition)];
            writer.WriteValueSafe(definitions.Length);
            foreach (ConfigDefinition definition in definitions)
            {
                writer.WriteValueSafe(definition.Section);
                writer.WriteValueSafe(definition.Key);
                writer.WriteValueSafe(Plugin.Config[definition].GetSerializedValue());
            }
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(SyncConfigMessage, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        internal static void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            if (!HostValues.TryGetValue(args.ChangedSetting.Definition, out string hostValue))
            {
                SyncConfig();
                return;
            }
            if (args.ChangedSetting.GetSerializedValue() == hostValue) return;
            args.ChangedSetting.SetSerializedValue(hostValue);
            HUDManager.Instance?.DisplayTip("HideNSeek", TranslationUtils.Translate("HostOnly"));
        }

        internal static void RestoreConfig()
        {
            if (HostValues.Count == 0) return;
            string language = Plugin.ConfigLanguage.Value;
            HostValues.Clear();
            Plugin.Config.Reload();
            Plugin.Config.SaveOnConfigSet = true;
            Plugin.ConfigLanguage.Value = language;
        }

        private static void OnSyncConfig(ulong senderClientId, FastBufferReader reader)
        {
            if (NetworkManager.Singleton.IsServer) return;
            Plugin.Config.SaveOnConfigSet = false;
            reader.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out string section);
                reader.ReadValueSafe(out string key);
                reader.ReadValueSafe(out string value);
                ConfigDefinition definition = new(section, key);
                if (!Plugin.Config.ContainsKey(definition)) continue;
                HostValues[definition] = value;
                Plugin.Config[definition].SetSerializedValue(value);
            }
        }
    }
}
