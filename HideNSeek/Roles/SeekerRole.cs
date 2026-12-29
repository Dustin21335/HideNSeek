using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System;
using System.Collections.Generic;

namespace HideNSeek.Roles
{
    internal class SeekerRole : Role
    {
        public override RoleType RoleType => RoleType.Seeker;
        public override string Tag => $"<color={ColorUtils.GetHex(Plugin.ConfigSeekerChatRoleTagColor)}>[{RoleName}]</color>";

        public override Dictionary<Type, KeyValuePair<int, bool>> GetAllowedItems()
        {
            Dictionary<Type, KeyValuePair<int, bool>> allowedItems = [];
            allowedItems[typeof(ShotgunItem)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigSeekerAllowedFlashlight.Value) allowedItems[typeof(FlashlightItem)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigSeekerAllowedLadder.Value) allowedItems[typeof(ExtensionLadderItem)] = new KeyValuePair<int, bool>(1, true);
            if (Plugin.ConfigSeekerAllowedDeadBody.Value) allowedItems[typeof(RagdollGrabbableObject)] = new KeyValuePair<int, bool>(1, false);
            if (Plugin.ConfigSeekerAllowedKeys.Value) allowedItems[typeof(KeyItem)] = new KeyValuePair<int, bool>(int.MaxValue, false);
            return allowedItems;
        }
    }
}
