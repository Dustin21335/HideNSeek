using BepInEx.Configuration;
using UnityEngine;

namespace HideNSeek.Utils
{
    internal static class ColorUtils
    {
        internal static string GetHex(ConfigEntry<string> setting)
        {
            string value = setting.Value.Trim();
            if (!ColorUtility.TryParseHtmlString(value, out Color color) && !ColorUtility.TryParseHtmlString($"#{value}", out color)) ColorUtility.TryParseHtmlString((string)setting.DefaultValue, out color);
            return $"#{ColorUtility.ToHtmlStringRGB(color)}";
        }
    }
}
