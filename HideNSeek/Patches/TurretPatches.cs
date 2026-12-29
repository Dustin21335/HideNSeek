using HarmonyLib;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(Turret))]
    internal static class TurretPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch("Start"), HarmonyPrefix]
        private static bool StartPrefix(Turret __instance)
        {
            if (!Plugin.ConfigDisableTurrets.Value || !__instance.IsServer) return true;
            __instance.NetworkObject.Despawn();
            return false;
        }
    }
}
