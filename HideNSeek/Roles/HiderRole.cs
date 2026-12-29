using GameNetcodeStuff;
using HideNSeek.Networking;
using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HideNSeek.Roles
{
    internal class HiderRole : Role
    {
        private PlayerControllerB _player;
        private float _nextTauntTime;

        public override RoleType RoleType => RoleType.Hider;
        public override string Tag => $"<color={ColorUtils.GetHex(Plugin.ConfigHiderChatRoleTagColor)}>[{RoleName}]</color>";
        public bool TauntsStarted { get; private set; }
        public int SecondsUntilTaunt => Mathf.Max(0, Mathf.CeilToInt(_nextTauntTime - Time.realtimeSinceStartup));

        private void Awake()
        {
            _player = GetComponent<PlayerControllerB>();
        }

        public override Dictionary<Type, KeyValuePair<int, bool>> GetAllowedItems()
        {
            Dictionary<Type, KeyValuePair<int, bool>> allowedItems = [];
            if (Plugin.ConfigHiderAllowedFlashlight.Value) allowedItems[typeof(FlashlightItem)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigHiderAllowedLadder.Value) allowedItems[typeof(ExtensionLadderItem)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigHiderEnableTaunts.Value) allowedItems[typeof(NoisemakerProp)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigHiderAllowedDeadBody.Value) allowedItems[typeof(RagdollGrabbableObject)] = new KeyValuePair<int, bool>(1, false);
            if (Plugin.ConfigHiderAllowedKeys.Value) allowedItems[typeof(KeyItem)] = new KeyValuePair<int, bool>(int.MaxValue, false);
            return allowedItems;
        }

        private void Update()
        {
            if (!StartOfRound.Instance.shipHasLanded || !RoundUtils.IsRoundOngoing()) TauntsStarted = false;
            else if (!TauntsStarted) TauntsStarted = !Plugin.ConfigHiderDisableForcedTauntsUntilSeekerEnters.Value || RoundUtils.GetAlivePlayers<SeekerRole>().Any(p => p.isInsideFactory);
            if (!TauntsStarted) ResetTauntTime();
            if (Time.realtimeSinceStartup < _nextTauntTime) return;
            ResetTauntTime();
            if (!Plugin.ConfigHiderEnableForcedTaunts.Value || !_player || !_player.IsServer || !_player.isPlayerControlled) return;
            foreach (GrabbableObject grabbableObject in _player.ItemSlots)
            {
                if (grabbableObject is not NoisemakerProp noisemakerProp) continue;
                PlayerNetworking.ActivateItem(noisemakerProp.NetworkObject);
                return;
            }
        }

        public void ResetTauntTime()
        {
            _nextTauntTime = Time.realtimeSinceStartup + Plugin.ConfigHiderForcedTauntsInterval.Value;
        }
    }
}
