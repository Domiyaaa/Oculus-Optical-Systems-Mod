using System;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal static class HudFontProvider
    {
        private static readonly string[] HudBundleAssetNames =
        {
            "regular",
            "regular_cozy"
        };

        private static readonly string[] HudOsFontNames =
        {
            "Brass Mono",
            "Cascadia Mono",
            "Consolas",
            "Courier New"
        };

        private static readonly string[] BodyBundleAssetNames =
        {
            "Barlow-Regular",
            "Barlow-Medium"
        };

        private static readonly string[] BodyOsFontNames =
        {
            "Barlow",
            "Segoe UI",
            "Arial",
            "Liberation Sans"
        };

        private static readonly string[] HeaderBundleAssetNames =
        {
            "Barlow-Medium",
            "Barlow-Regular"
        };

        internal static Font Load(AssetBundle bundle, Action<string> log)
        {
            return LoadFont(
                bundle,
                HudBundleAssetNames,
                HudOsFontNames,
                "HUD",
                log);
        }

        internal static Font LoadBodyFont(
            AssetBundle bundle,
            Action<string> log)
        {
            return LoadFont(
                bundle,
                BodyBundleAssetNames,
                BodyOsFontNames,
                "UI body",
                log);
        }

        internal static Font LoadHeaderFont(
            AssetBundle bundle,
            Action<string> log)
        {
            return LoadFont(
                bundle,
                HeaderBundleAssetNames,
                BodyOsFontNames,
                "UI header",
                log);
        }

        private static Font LoadFont(
            AssetBundle bundle,
            string[] bundleAssetNames,
            string[] osFontNames,
            string label,
            Action<string> log)
        {
            try
            {
                if (bundle != null)
                {
                    foreach (string assetName in bundleAssetNames)
                    {
                        Font bundled = null;
                        try
                        {
                            bundled = bundle.LoadAsset<Font>(assetName);
                        }
                        catch (Exception exception)
                        {
                            log?.Invoke(
                                label + " font asset '" + assetName +
                                "' failed to load: " + exception.Message);
                        }

                        if (bundled != null)
                        {
                            log?.Invoke(
                                label + " font loaded from bundle: " +
                                assetName);
                            return bundled;
                        }

                        log?.Invoke(
                            label + " font asset not found in bundle: " +
                            assetName);
                    }
                }
                else
                {
                    log?.Invoke(
                        label + " font bundle is null; trying OS fonts.");
                }
            }
            catch (Exception exception)
            {
                log?.Invoke(
                    label + " font bundle lookup failed: " +
                    exception.Message);
            }

            try
            {
                Font fallback = Font.CreateDynamicFontFromOSFont(
                    osFontNames,
                    20);
                if (fallback != null)
                {
                    log?.Invoke(
                        label + " font using OS fallback: " +
                        string.Join(", ", osFontNames));
                    return fallback;
                }

                log?.Invoke(label + " font OS fallback returned no font.");
            }
            catch (Exception exception)
            {
                log?.Invoke(
                    label + " font OS fallback failed: " + exception.Message);
            }

            log?.Invoke(label + " font unavailable; using Unity default.");
            return null;
        }
    }
}
