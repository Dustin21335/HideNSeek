using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HideNSeek.Utils
{
    internal static class TranslationUtils
    {
        private const string DefaultLanguage = "English";

        private static readonly Dictionary<string, Dictionary<string, string>> Translations = [];

        static TranslationUtils()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            foreach (string file in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    using Stream stream = assembly.GetManifestResourceStream(file);
                    if (stream == null) continue;
                    using StreamReader reader = new(stream);
                    Dictionary<string, string> translation = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
                    if (translation != null && translation.TryGetValue("Language", out string language) && !string.IsNullOrWhiteSpace(language)) Translations[language] = translation;
                }
                catch (Exception exception)
                {
                    Plugin.Logger.LogError($"{file}, {exception.Message}");
                }
            }
        }

        internal static string[] GetLanguages()
        {
            return [DefaultLanguage, .. Translations.Keys.Where(language => language != DefaultLanguage)];
        }

        internal static string Translate(string key, object value = null)
        {
            string text = GetText(Plugin.ConfigLanguage.Value, key) ?? GetText(DefaultLanguage, key) ?? key;
            return value == null ? text : text.Replace("{0}", value.ToString());
        }

        private static string GetText(string language, string key)
        {
            if (!Translations.TryGetValue(language, out Dictionary<string, string> translation)) return null;
            return translation.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text) ? text : null;
        }
    }
}