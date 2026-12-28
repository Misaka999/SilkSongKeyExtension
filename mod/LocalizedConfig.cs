using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace SilkSongKeyExtensionMod{
    internal static class LocalizedConfig{
        private sealed class Entry{
            public string Section, Key, Chinese, English;
            public ConfigurationManagerAttributes Tag;
        }
        private static readonly List<Entry> Entries = new List<Entry>();
        public static ConfigEntry<T> Bind<T>(ConfigFile config, string section, string key, T value,
            string chinese, AcceptableValueBase range = null, Action<ConfigEntryBase> drawer = null){
            var entry = new Entry { Section = section, Key = key, Chinese = chinese,
                English = LocalText.EnglishDescription(section, key), Tag = new ConfigurationManagerAttributes {
                    CustomDrawer = drawer, HideDefaultButton = drawer == null ? (bool?)null : true } };
            Entries.Add(entry);
            Apply(entry);
            // Config comments stay bilingual; UI metadata uses only the selected language
            return config.Bind(section, key, value, new ConfigDescription(entry.English + "\n" + entry.Chinese, range, entry.Tag));
        }
        private static void Apply(Entry entry){
            entry.Tag.Description = LocalText.Pick(entry.Chinese, entry.English);
            entry.Tag.DispName = LocalText.Label(entry.Key);
            entry.Tag.Category = LocalText.Category(entry.Section);
        }
        public static void Refresh() { foreach (var entry in Entries) Apply(entry); }
        public static void Clear() { Entries.Clear(); }
    }
}
