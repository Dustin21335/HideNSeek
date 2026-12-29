using GameNetcodeStuff;
using HarmonyLib;
using HideNSeek.Roles;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace HideNSeek.Networking
{
    internal static class PlayerNetworking
    {
        private const string TeleportPlayerMessage = $"{MyPluginInfo.PLUGIN_GUID}.TeleportPlayer";
        private const string GiveItemMessage = $"{MyPluginInfo.PLUGIN_GUID}.GiveItem";
        private const string ActivateItemMessage = $"{MyPluginInfo.PLUGIN_GUID}.ActivateItem";

        private static readonly MethodInfo FirstEmptyItemSlot = AccessTools.Method(typeof(PlayerControllerB), "FirstEmptyItemSlot");
        private static readonly MethodInfo SwitchToItemSlot = AccessTools.Method(typeof(PlayerControllerB), "SwitchToItemSlot");

        internal static void RegisterMessages()
        {
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(TeleportPlayerMessage, OnTeleportPlayer);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(GiveItemMessage, OnGiveItem);
            NetworkManager.Singleton.CustomMessagingManager.RegisterNamedMessageHandler(ActivateItemMessage, OnActivateItem);
        }

        internal static void TeleportPlayer(PlayerControllerB player, bool intoFactory)
        {
            int spawnIndex = (int)player.playerClientId < StartOfRound.Instance.playerSpawnPositions.Length ? (int)player.playerClientId : 0;
            Transform destination = intoFactory ? RoundManager.FindMainEntranceScript().entrancePoint : StartOfRound.Instance.playerSpawnPositions[spawnIndex];
            using FastBufferWriter writer = new(sizeof(int) + sizeof(bool) + sizeof(float) * 4, Allocator.Temp);
            writer.WriteValueSafe((int)player.playerClientId);
            writer.WriteValueSafe(intoFactory);
            writer.WriteValueSafe(destination.position);
            writer.WriteValueSafe(destination.eulerAngles.y);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(TeleportPlayerMessage, writer);
        }

        internal static void GiveItem(PlayerControllerB player, Item item)
        {
            int slot = (int)FirstEmptyItemSlot.Invoke(player, [item.spawnPrefab.GetComponent<GrabbableObject>()]);
            if (slot == -1) return;
            NetworkObject networkObject = Object.Instantiate(item.spawnPrefab, player.transform.position, Quaternion.identity, StartOfRound.Instance.propsContainer).GetComponent<NetworkObject>();
            networkObject.SpawnWithOwnership(player.actualClientId, true);
            using FastBufferWriter writer = new(sizeof(int) + sizeof(ulong) + sizeof(int), Allocator.Temp);
            writer.WriteValueSafe((int)player.playerClientId);
            writer.WriteValueSafe(new NetworkObjectReference(networkObject));
            writer.WriteValueSafe(slot);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(GiveItemMessage, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        internal static void ActivateItem(NetworkObject item)
        {
            using FastBufferWriter writer = new(sizeof(ulong), Allocator.Temp);
            writer.WriteValueSafe(new NetworkObjectReference(item));
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(ActivateItemMessage, writer);
        }

        private static void OnTeleportPlayer(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out int playerId);
            reader.ReadValueSafe(out bool intoFactory);
            reader.ReadValueSafe(out Vector3 position);
            reader.ReadValueSafe(out float rotation);
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            player.TeleportPlayer(position, true, rotation);
            player.isInElevator = !intoFactory;
            player.isInHangarShipRoom = !intoFactory;
            player.isInsideFactory = intoFactory;
            player.ResetPlayerBloodObjects();
            foreach (GrabbableObject item in player.ItemSlots.Append(player.ItemOnlySlot))
            {
                if (item != null) item.isInFactory = intoFactory;
            }
            Object.FindObjectOfType<AudioReverbPresets>()?.audioPresets[intoFactory ? 2 : 3].ChangeAudioReverbForPlayer(player);
        }

        private static void OnGiveItem(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out int playerId);
            reader.ReadValueSafe(out NetworkObjectReference item);
            reader.ReadValueSafe(out int slot);
            if (!item.TryGet(out NetworkObject networkObject)) return;
            PlayerControllerB player = StartOfRound.Instance.allPlayerScripts[playerId];
            GrabbableObject grabbableObject = networkObject.GetComponent<GrabbableObject>();
            grabbableObject.InteractItem();
            grabbableObject.propColliders = networkObject.GetComponentsInChildren<Collider>();
            grabbableObject.EnablePhysics(false);
            grabbableObject.isHeld = true;
            grabbableObject.hasHitGround = false;
            grabbableObject.isInFactory = player.isInsideFactory;
            grabbableObject.isInShipRoom = player.isInHangarShipRoom;
            grabbableObject.isInElevator = player.isInElevator;
            grabbableObject.heldByPlayerOnServer = true;
            grabbableObject.parentObject = player.IsOwner ? player.localItemHolder : player.serverItemHolder;
            SwitchToItemSlot.Invoke(player, [slot, grabbableObject]);
            player.carryWeight += grabbableObject.itemProperties.weight - 1f;
        }

        private static void OnActivateItem(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId) return;
            reader.ReadValueSafe(out NetworkObjectReference item);
            if (!item.TryGet(out NetworkObject networkObject)) return;
            GrabbableObject grabbableObject = networkObject.GetComponent<GrabbableObject>();
            grabbableObject.ItemActivate(true);
            if (grabbableObject.playerHeldBy != null && grabbableObject.playerHeldBy.TryGetComponent(out HiderRole hiderRole)) hiderRole.ResetTauntTime();
        }
    }
}
