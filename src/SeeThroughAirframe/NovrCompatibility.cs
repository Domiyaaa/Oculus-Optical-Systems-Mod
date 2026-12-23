using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SeeThroughAirframe
{
    // Soft compatibility layer for NOVR. It never references NOVR types at
    // compile time; it discovers the tracked main camera and the stereo HUD
    // camera by name or reflection and falls back to the normal game camera.
    internal static class NovrCompatibility
    {
        private const float RefreshInterval = 1f;

        private static float _nextRefresh;
        private static float _nextApiResolve;
        private static bool _apiResolved;
        private static Type _apiBusType;
        private static PropertyInfo _mainCameraProperty;
        private static PropertyInfo _hudCameraProperty;
        private static Camera _trackedMainCamera;
        private static Camera _hudCamera;
        private static int _hudLayer = -1;
        private static bool _xrChecked;
        private static bool _xrActive;
        private static PropertyInfo _xrActiveProperty;

        public static Camera TrackedMainCamera =>
            _trackedMainCamera;

        public static Camera HudCamera => _hudCamera;

        public static int HudLayer => _hudLayer;

        public static bool IsXrActive => _xrActive;

        public static bool HasNovr =>
            _apiBusType != null ||
            _trackedMainCamera != null ||
            _hudCamera != null;

        public static void Refresh(bool force = false)
        {
            if (!force &&
                Time.unscaledTime < _nextRefresh)
            {
                return;
            }

            _nextRefresh = Time.unscaledTime + RefreshInterval;
            ResolveApi();
            ScanCameras();
        }

        public static bool IsHudInStack(
            Camera mainCamera,
            Camera hudCamera)
        {
            if (mainCamera == null || hudCamera == null)
            {
                return false;
            }

            UniversalAdditionalCameraData data =
                mainCamera.GetUniversalAdditionalCameraData();
            if (data == null || data.cameraStack == null)
            {
                return false;
            }

            return data.cameraStack.Contains(hudCamera);
        }

        public static bool EnsureHudCameraInStack(
            Camera mainCamera,
            Camera hudCamera)
        {
            if (mainCamera == null || hudCamera == null)
            {
                return false;
            }

            UniversalAdditionalCameraData data =
                mainCamera.GetUniversalAdditionalCameraData();
            if (data == null || data.cameraStack == null)
            {
                return false;
            }

            if (!data.cameraStack.Contains(hudCamera))
            {
                data.cameraStack.Add(hudCamera);
            }

            return true;
        }

        private static void ResolveApi()
        {
            if (_apiBusType != null || _apiResolved)
            {
                return;
            }

            if (Time.unscaledTime < _nextApiResolve)
            {
                return;
            }

            _nextApiResolve = Time.unscaledTime + 5f;
            _apiBusType = Type.GetType("NOVR.APIBus, NOVR");
            if (_apiBusType == null)
            {
                Assembly[] assemblies =
                    AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    try
                    {
                        Type candidate = assemblies[i].GetType(
                            "NOVR.APIBus",
                            false);
                        if (candidate != null)
                        {
                            _apiBusType = candidate;
                            break;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (_apiBusType == null)
            {
                return;
            }

            _mainCameraProperty = _apiBusType.GetProperty(
                "MainCamera",
                BindingFlags.Public | BindingFlags.Static);
            _hudCameraProperty = _apiBusType.GetProperty(
                "CockpitHudCamera",
                BindingFlags.Public | BindingFlags.Static);
            _apiResolved = true;
        }

        private static void ScanCameras()
        {
            _xrActive = ReadXrActive();
            NuclearOption.PhysicalHUD.PhysicalHUDRoot physicalHudRoot =
                NuclearOption.PhysicalHUD.PhysicalHUDRoot.i;
            Camera physicalHudOverlayCamera = physicalHudRoot != null
                ? physicalHudRoot.HUDOverlayCamera
                : null;
            Camera tracked = null;
            Camera hud = null;
            Camera[] cameras = Camera.allCameras;
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (!IsUsable(camera) ||
                    camera == physicalHudOverlayCamera)
                {
                    continue;
                }

                string name = camera.name;
                if (tracked == null &&
                    name.IndexOf(
                        "NOVR Main Camera",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tracked = camera;
                }

                if (hud == null &&
                    camera.targetTexture == null &&
                    name.IndexOf(
                        "CockpitHud",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hud = camera;
                }
            }

            if (tracked == null && _xrActive)
            {
                Camera main = Camera.main;
                if (IsUsable(main) && IsVrCamera(main))
                {
                    tracked = main;
                }
            }

            if (tracked == null && _mainCameraProperty != null)
            {
                tracked = ReadStaticCamera(_mainCameraProperty);
            }

            if (hud == null && _hudCameraProperty != null)
            {
                hud = ReadStaticCamera(_hudCameraProperty);
            }

            if (hud == null && _xrActive)
            {
                for (int i = 0; i < cameras.Length; i++)
                {
                    Camera camera = cameras[i];
                    if (!IsUsable(camera) ||
                        !IsVrCamera(camera) ||
                        camera.targetTexture != null)
                    {
                        continue;
                    }

                    string name = camera.name;
                    if (name.IndexOf(
                            "Hud",
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hud = camera;
                        break;
                    }
                }
            }

            _trackedMainCamera = tracked;
            _hudCamera = hud;
            _hudLayer = hud != null
                ? FirstLayer(hud.cullingMask)
                : -1;
        }

        private static bool ReadXrActive()
        {
            if (!_xrChecked)
            {
                _xrChecked = true;
                Type settingsType = Type.GetType(
                    "UnityEngine.XR.XRSettings, UnityEngine.VRModule");
                if (settingsType == null)
                {
                    settingsType = Type.GetType(
                        "UnityEngine.XR.XRSettings, UnityEngine.XRModule");
                }
                if (settingsType == null)
                {
                    Assembly[] assemblies =
                        AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        try
                        {
                            Type candidate = assemblies[i].GetType(
                                "UnityEngine.XR.XRSettings",
                                false);
                            if (candidate != null)
                            {
                                settingsType = candidate;
                                break;
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                if (settingsType != null)
                {
                    _xrActiveProperty = settingsType.GetProperty(
                        "isDeviceActive",
                        BindingFlags.Public | BindingFlags.Static);
                }
            }

            if (_xrActiveProperty == null)
            {
                return false;
            }

            try
            {
                object value = _xrActiveProperty.GetValue(null, null);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        private static Camera ReadStaticCamera(
            PropertyInfo property)
        {
            try
            {
                Camera camera = property.GetValue(null, null) as Camera;
                return IsUsable(camera) ? camera : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsUsable(Camera camera)
        {
            return camera != null &&
                   camera.isActiveAndEnabled &&
                   camera.gameObject != null &&
                   camera.gameObject.activeInHierarchy;
        }

        private static bool IsVrCamera(Camera camera)
        {
            return camera != null &&
                   camera.stereoTargetEye !=
                   StereoTargetEyeMask.None;
        }

        private static int FirstLayer(int mask)
        {
            if ((mask & (1 << 30)) != 0)
            {
                return 30;
            }

            for (int layer = 0; layer < 32; layer++)
            {
                if ((mask & (1 << layer)) != 0)
                {
                    return layer;
                }
            }

            return -1;
        }
    }
}
