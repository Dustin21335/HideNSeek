using GameNetcodeStuff;
using HideNSeek.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HideNSeek.Roles.Core
{
    internal abstract class Role : MonoBehaviour
    {
        public abstract RoleType RoleType { get; }
        public abstract string Tag { get; }
        public string RoleName => TranslationUtils.Translate(RoleType.ToString());

        public abstract Dictionary<Type, KeyValuePair<int, bool>> GetAllowedItems();

        public static T Assign<T>(GameObject player) where T : Role
        {
            if (player == null) return null;
            foreach (Role role in player.GetComponents<Role>()) DestroyImmediate(role);
            return player.AddComponent<T>();
        }

        public bool CanGrab(GrabbableObject grabbableObject)
        {
            PlayerControllerB player = GetComponent<PlayerControllerB>();
            int count = player.ItemSlots.Append(player.ItemOnlySlot).Count(s => s != null && s.GetType() == grabbableObject.GetType());
            return count < GetItemLimit(grabbableObject.GetType());
        }

        public bool ShouldSpawnWith(Type itemType)
        {
            return GetAllowedItems().TryGetValue(itemType, out KeyValuePair<int, bool> itemInfo) && itemInfo.Value;
        }

        public int GetItemLimit(Type itemType)
        {
            return GetAllowedItems().TryGetValue(itemType, out KeyValuePair<int, bool> itemInfo) ? itemInfo.Key : 0;
        }
    }
}