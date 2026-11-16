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

        public ColorPresetPalette(
            Color flir,
            Color frame,
            Color target,
            Color contour,
            Color gimbalPrimary,
            Color gimbalSecondary,
            Color smoothText,
            Color pixelText)
        {
            Flir = flir;
            Frame = frame;
            Target = target;
            Contour = contour;
            GimbalPrimary = gimbalPrimary;
            GimbalSecondary = gimbalSecondary;
            SmoothText = smoothText;
            PixelText = pixelText;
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

        public static Color Swatch(ColorPreset preset)
        {
            return Get(preset).Flir;
        }

        private static Color FromHex(int rgb)
        {
            return new Color32(
                (byte)((rgb >> 16) & 0xFF),
                (byte)((rgb >> 8) & 0xFF),
                (byte)(rgb & 0xFF),
                255);
        }
    }
}
