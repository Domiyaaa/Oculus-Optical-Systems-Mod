using System;
using BepInEx.Configuration;

// BepInEx Configuration Manager looks for a tag object with this exact type name.
// Keeping a local copy avoids a hard dependency on ConfigurationManager.dll.
internal sealed class ConfigurationManagerAttributes
{
    public Action<ConfigEntryBase> CustomDrawer;
    public bool HideDefaultButton;
    public bool? IsAdvanced;
    public bool? Browsable;
    public bool HideSettingName;
    public int Order;
}
