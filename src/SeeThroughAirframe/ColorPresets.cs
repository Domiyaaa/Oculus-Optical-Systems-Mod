using System;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal readonly struct ColorPresetPalette
    {
        public readonly Color Flir;
        public readonly Color Frame;
        public readonly Color Target;
        public readonly Color Contour;
        public readonly Color GimbalPrimary;
        public readonly Color GimbalSecondary;
        public readonly Color SmoothText;
        public readonly Color PixelText;
        public readonly Color Warning;
        public readonly Color Alert;

        public ColorPresetPalette(
            Color flir,
            Color frame,
            Color target,
            Color contour,
            Color gimbalPrimary,
            Color gimbalSecondary,
            Color smoothText,
            Color pixelText,
            Color? warning = null,
            Color? alert = null)
        {
            Flir = flir;
            Frame = frame;
            Target = target;
            Contour = contour;
            GimbalPrimary = gimbalPrimary;
            GimbalSecondary = gimbalSecondary;
            SmoothText = smoothText;
            PixelText = pixelText;
            Warning = warning ?? ColorPresets.FromHex(0xFFFF00);
            Alert = alert ?? ColorPresets.FromHex(0xFF140A);
        }
    }

    internal static class ColorPresets
    {
        public static ColorPresetPalette Get(ColorPreset preset)
        {
            switch (preset)
            {
                case ColorPreset.Orange:
                    return new ColorPresetPalette(
                        FromHex(0xFF9C2A),
                        FromHex(0xFFB43C),
                        FromHex(0xFFD34D),
                        FromHex(0xFFB43C),
                        FromHex(0xFFB43C),
                        FromHex(0xFFD34D),
                        FromHex(0xFFB43C),
                        FromHex(0xFF9C2A));

                case ColorPreset.Blue:
                    return new ColorPresetPalette(
                        FromHex(0x38B6FF),
                        FromHex(0x6FD3FF),
                        FromHex(0xA6E4FF),
                        FromHex(0x6FD3FF),
                        FromHex(0x38B6FF),
                        FromHex(0xA6E4FF),
                        FromHex(0x6FD3FF),
                        FromHex(0x38B6FF));

                case ColorPreset.White:
                    return new ColorPresetPalette(
                        FromHex(0xF2F2F2),
                        FromHex(0xFFFFFF),
                        FromHex(0xFFFFFF),
                        FromHex(0xE6E6E6),
                        FromHex(0xFFFFFF),
                        FromHex(0xC8D0D4),
                        FromHex(0xFFFFFF),
                        FromHex(0xF2F2F2));

                case ColorPreset.Cyan:
                    return new ColorPresetPalette(
                        FromHex(0x38FFE0),
                        FromHex(0x7CFFE8),
                        FromHex(0xB8FFF2),
                        FromHex(0x38FFE0),
                        FromHex(0x38FFE0),
                        FromHex(0xB8FFF2),
                        FromHex(0x7CFFE8),
                        FromHex(0x38FFE0));

                case ColorPreset.Amber:
                    return new ColorPresetPalette(
                        FromHex(0xFFB000),
                        FromHex(0xFFC94A),
                        FromHex(0xFFE066),
                        FromHex(0xFFB000),
                        FromHex(0xFFB000),
                        FromHex(0xFFE066),
                        FromHex(0xFFC94A),
                        FromHex(0xFFB000));

                case ColorPreset.Red:
                    return new ColorPresetPalette(
                        FromHex(0xFF3B3B),
                        FromHex(0xFF6B6B),
                        FromHex(0xFFA3A3),
                        FromHex(0xFF4D4D),
                        FromHex(0xFF3B3B),
                        FromHex(0xFFA3A3),
                        FromHex(0xFF6B6B),
                        FromHex(0xFF3B3B));

                case ColorPreset.Magenta:
                    return new ColorPresetPalette(
                        FromHex(0xFF3BD4),
                        FromHex(0xFF76E8),
                        FromHex(0xFFB0F2),
                        FromHex(0xFF3BD4),
                        FromHex(0xFF3BD4),
                        FromHex(0xFFB0F2),
                        FromHex(0xFF76E8),
                        FromHex(0xFF3BD4));

                case ColorPreset.Violet:
                    return new ColorPresetPalette(
                        FromHex(0xA66BFF),
                        FromHex(0xC29AFF),
                        FromHex(0xE0CCFF),
                        FromHex(0xA66BFF),
                        FromHex(0xA66BFF),
                        FromHex(0xE0CCFF),
                        FromHex(0xC29AFF),
                        FromHex(0xA66BFF));

                case ColorPreset.Lime:
                    return new ColorPresetPalette(
                        FromHex(0xA6FF3B),
                        FromHex(0xC8FF76),
                        FromHex(0xE0FFB0),
                        FromHex(0xA6FF3B),
                        FromHex(0xA6FF3B),
                        FromHex(0xE0FFB0),
                        FromHex(0xC8FF76),
                        FromHex(0xA6FF3B));

                case ColorPreset.Ice:
                    return new ColorPresetPalette(
                        FromHex(0xA6E4FF),
                        FromHex(0xD0F2FF),
                        FromHex(0xEFFFFF),
                        FromHex(0xA6E4FF),
                        FromHex(0xA6E4FF),
                        FromHex(0xEFFFFF),
                        FromHex(0xD0F2FF),
                        FromHex(0xA6E4FF));

                case ColorPreset.Gold:
                    return new ColorPresetPalette(
                        FromHex(0xFFD700),
                        FromHex(0xFFE84D),
                        FromHex(0xFFF3A3),
                        FromHex(0xFFD700),
                        FromHex(0xFFD700),
                        FromHex(0xFFF3A3),
                        FromHex(0xFFE84D),
                        FromHex(0xFFD700));

                case ColorPreset.Teal:
                    return new ColorPresetPalette(
                        FromHex(0x2AFFD0),
                        FromHex(0x6FFFE0),
                        FromHex(0xB0FFF2),
                        FromHex(0x2AFFD0),
                        FromHex(0x2AFFD0),
                        FromHex(0xB0FFF2),
                        FromHex(0x6FFFE0),
                        FromHex(0x2AFFD0));

                case ColorPreset.Rose:
                    return new ColorPresetPalette(
                        FromHex(0xFF4F8B),
                        FromHex(0xFF86AD),
                        FromHex(0xFFB8D0),
                        FromHex(0xFF4F8B),
                        FromHex(0xFF4F8B),
                        FromHex(0xFFB8D0),
                        FromHex(0xFF86AD),
                        FromHex(0xFF4F8B));

                case ColorPreset.GameTheme:
                    return GetGameTheme();

                case ColorPreset.Monochrome:
                    return new ColorPresetPalette(
                        FromHex(0xF2F2F2),
                        FromHex(0xD9D9D9),
                        FromHex(0xFFFFFF),
                        FromHex(0xBFBFBF),
                        FromHex(0xF2F2F2),
                        FromHex(0xBFBFBF),
                        FromHex(0xE6E6E6),
                        FromHex(0xF2F2F2));

                default:
                    return new ColorPresetPalette(
                        FromHex(0x14FF38),
                        FromHex(0x37FF6A),
                        FromHex(0x14FF38),
                        FromHex(0x14FF38),
                        FromHex(0x14FF38),
                        FromHex(0xFFB82E),
                        FromHex(0x14FF38),
                        FromHex(0x14FF38));
            }
        }

        private static ColorPresetPalette GetGameTheme()
        {
            Color hudMain = FromHex(0xFFFFFF);
            Color selected = FromHex(0x8EC6FF);
            Color hostile = FromHex(0xFF140A);
            Color warning = FromHex(0xFF8000);
            Color alert = FromHex(0xFF4000);
            try
            {
                Type manager = Type.GetType(
                    "NuclearOption.UIStyleSystem.ThemeManager, Assembly-CSharp");
                if (manager == null)
                {
                    Assembly[] assemblies =
                        AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        try
                        {
                            Type candidate = assemblies[i].GetType(
                                "NuclearOption.UIStyleSystem.ThemeManager",
                                false);
                            if (candidate != null)
                            {
                                manager = candidate;
                                break;
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                if (manager != null)
                {
                    PropertyInfo activeProperty = manager.GetProperty(
                        "Active",
                        BindingFlags.Public | BindingFlags.Static);
                    object active = activeProperty != null
                        ? activeProperty.GetValue(null, null)
                        : null;
                    if (active != null)
                    {
                        object colorTheme = ReadProperty(active, "ColorTheme");
                        if (colorTheme != null)
                        {
                            selected = ReadThemeColor(
                                colorTheme,
                                "HudUnitSelected",
                                selected);
                            hostile = ReadThemeColor(
                                colorTheme,
                                "HudUnitHostile",
                                hostile);
                            warning = ReadThemeColor(
                                colorTheme,
                                "Warning",
                                warning);
                            alert = ReadThemeColor(
                                colorTheme,
                                "Alert",
                                alert);
                            Color friendly = ReadThemeColor(
                                colorTheme,
                                "HudUnitFriendly",
                                hudMain);
                            Color neutral = ReadThemeColor(
                                colorTheme,
                                "HudUnitNeutral",
                                friendly);
                            if (neutral.maxColorComponent > 0.2f)
                            {
                                hudMain = Color.Lerp(friendly, neutral, 0.5f);
                            }
                            else
                            {
                                hudMain = friendly;
                            }
                        }

                        object hudTheme = ReadProperty(active, "HudTheme");
                        if (hudTheme != null)
                        {
                            hudMain = ReadThemeStyleColor(
                                hudTheme,
                                "HUD_TextMainColor",
                                hudMain);
                            Color imageMain = ReadThemeStyleColor(
                                hudTheme,
                                "HUD_ImageMainColor",
                                hudMain);
                            if (imageMain.maxColorComponent > 0.2f)
                            {
                                hudMain = Color.Lerp(hudMain, imageMain, 0.65f);
                            }

                            warning = ReadThemeStyleColor(
                                hudTheme,
                                "HUD_TextWarningColor",
                                ReadThemeStyleColor(
                                    hudTheme,
                                    "HUD_ImageWarningColor",
                                    warning));
                            alert = ReadThemeStyleColor(
                                hudTheme,
                                "HUD_TextAlertColor",
                                ReadThemeStyleColor(
                                    hudTheme,
                                    "HUD_ImageAlertColor",
                                    alert));
                        }
                    }
                }
            }
            catch
            {
            }

            // Keep the HUD text color bright enough to remain readable.
            if (hudMain.maxColorComponent < 0.6f)
            {
                hudMain = Color.Lerp(hudMain, Color.white, 0.5f);
            }

            return new ColorPresetPalette(
                Color.Lerp(hudMain, selected, 0.18f),
                hudMain,
                hostile,
                selected,
                selected,
                warning,
                hudMain,
                hudMain,
                warning,
                alert);
        }

        private static object ReadProperty(object target, string name)
        {
            try
            {
                PropertyInfo property = target.GetType().GetProperty(
                    name,
                    BindingFlags.Public | BindingFlags.Instance);
                if (property != null)
                {
                    return property.GetValue(target, null);
                }

                FieldInfo field = target.GetType().GetField(
                    name,
                    BindingFlags.Public | BindingFlags.Instance);
                return field != null ? field.GetValue(target) : null;
            }
            catch
            {
                return null;
            }
        }

        private static Color ReadThemeStyleColor(
            object theme,
            string labelName,
            Color fallback)
        {
            try
            {
                string[] listNames = { "TextStyles", "ImageStyles" };
                for (int i = 0; i < listNames.Length; i++)
                {
                    System.Collections.IEnumerable list =
                        ReadProperty(theme, listNames[i]) as System.Collections.IEnumerable;
                    if (list == null)
                    {
                        continue;
                    }

                    foreach (object item in list)
                    {
                        if (item == null)
                        {
                            continue;
                        }

                        FieldInfo nameField = item.GetType().GetField(
                            "labelName",
                            BindingFlags.Public | BindingFlags.Instance);
                        string name = nameField != null
                            ? nameField.GetValue(item) as string
                            : null;
                        if (!string.Equals(name, labelName, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        FieldInfo styleField = item.GetType().GetField(
                            "Style",
                            BindingFlags.Public | BindingFlags.Instance);
                        object style = styleField != null
                            ? styleField.GetValue(item)
                            : null;
                        if (style == null)
                        {
                            continue;
                        }

                        FieldInfo colorField = style.GetType().GetField(
                            "Color",
                            BindingFlags.Public | BindingFlags.Instance);
                        if (colorField != null &&
                            colorField.FieldType == typeof(Color))
                        {
                            Color c = (Color)colorField.GetValue(style);
                            if (c.maxColorComponent > 0.001f)
                            {
                                return new Color(c.r, c.g, c.b, 1f);
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return fallback;
        }

        private static Color ReadThemeColor(
            object theme,
            string name,
            Color fallback)
        {
            try
            {
                PropertyInfo property = theme.GetType().GetProperty(
                    name,
                    BindingFlags.Public | BindingFlags.Instance);
                if (property != null &&
                    property.PropertyType == typeof(Color))
                {
                    return (Color)property.GetValue(theme, null);
                }
            }
            catch
            {
            }

            return fallback;
        }

        public static Color Swatch(ColorPreset preset)
        {
            return Get(preset).Flir;
        }

        internal static Color FromHex(int rgb)
        {
            return new Color32(
                (byte)((rgb >> 16) & 0xFF),
                (byte)((rgb >> 8) & 0xFF),
                (byte)(rgb & 0xFF),
                255);
        }
    }
}
