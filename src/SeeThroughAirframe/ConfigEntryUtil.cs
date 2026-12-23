using System.Collections.Generic;
using BepInEx.Configuration;

namespace SeeThroughAirframe
{
    internal static class ConfigEntryUtil
    {
        public static ConfigEntryBase[] GetAllEntries(ConfigFile config)
        {
            if (config == null)
            {
                return new ConfigEntryBase[0];
            }

            IDictionary<ConfigDefinition, ConfigEntryBase> dictionary =
                config;
            ConfigEntryBase[] entries =
                new ConfigEntryBase[dictionary.Count];
            dictionary.Values.CopyTo(entries, 0);
            return entries;
        }
    }
}
