using HideNSeek.Roles.Core;
using HideNSeek.Utils;
using System;
using System.Collections.Generic;

namespace HideNSeek.Roles
{
    internal class SpectatorRole : Role
    {
        public override RoleType RoleType => RoleType.Spectator;
        public override string Tag => $"<color={ColorUtils.GetHex(Plugin.ConfigSpectatorChatRoleTagColor)}>[{RoleName}]</color>";

        public override Dictionary<Type, KeyValuePair<int, bool>> GetAllowedItems()
        {
            return [];
        }
    }
}
