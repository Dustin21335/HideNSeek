using HarmonyLib;

namespace HideNSeek.Patches
{
    [HarmonyPatch(typeof(LungProp))]
    internal static class LungPropPatches
    {
        // ReSharper disable once InconsistentNaming
        [HarmonyPatch(nameof(LungProp.Start)), HarmonyPrefix]
        private static void StartPrefix(LungProp __instance)
        {
            if (Plugin.ConfigDisableApparatusPull.Value) __instance.grabbable = false;
        }
    }
}
