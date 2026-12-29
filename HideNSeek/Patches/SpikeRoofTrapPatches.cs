using HarmonyLib;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(SpikeRoofTrap))]
    internal static class SpikeRoofTrapPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("Start"), HarmonyPrefix]
        private static bool StartPrefix(SpikeRoofTrap __instance)
        {
            if (!Plugin.ConfigDisableSpikeRoofTraps.Value || !__instance.IsServer) return true;
            __instance.NetworkObject.Despawn();
            return false;
        }
    }
}
