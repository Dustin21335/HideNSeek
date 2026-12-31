using HarmonyLib;
using System.Reflection;
// ReSharper disable InconsistentNaming

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(ShotgunItem))]
    internal static class ShotgunItemPatches
    {
        [HarmonyPatch(nameof(ShotgunItem.ShootGun)), HarmonyPostfix]
        private static void ShootGunPostfix(ShotgunItem __instance)
        {
            __instance.shellsLoaded = 2;
        }

        private static readonly FieldInfo MisfireTimer = AccessTools.Field(typeof(ShotgunItem), "misfireTimer");

        [HarmonyPatch(nameof(ShotgunItem.Update)), HarmonyPostfix]
        private static void UpdatePostfix(ShotgunItem __instance)
        {
            if (Plugin.ConfigDisableShotgunMisfire.Value) MisfireTimer.SetValue(__instance, 9999f);
        }
    }
}
