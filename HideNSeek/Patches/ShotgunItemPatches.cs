using HarmonyLib;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(ShotgunItem))]
    internal static class ShotgunItemPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch(nameof(ShotgunItem.ShootGun)), HarmonyPostfix]
        private static void ShootGunPostfix(ShotgunItem __instance)
        {
            __instance.shellsLoaded = 2;
        }
    }
}
