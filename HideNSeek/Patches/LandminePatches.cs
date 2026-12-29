using HarmonyLib;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(Landmine))]
    internal static class LandminePatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("Start"), HarmonyPrefix]
        private static bool StartPrefix(Landmine __instance)
        {
            if (!Plugin.ConfigDisableLandmines.Value || !__instance.IsServer) return true;
            __instance.NetworkObject.Despawn();
            return false;
        }
    }
}
