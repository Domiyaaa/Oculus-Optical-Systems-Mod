using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SeeThroughAirframe
{
    /// <summary>
    /// Snapshot of one frame of the mod's HMD boot choreography. It is
    /// driven either by the game's Physical3D loading screen boot or by
    /// the standalone fallback timeline.
    /// </summary>
    internal struct HmdBootVisualState
    {
        public int Phase;             // 1 delay, 2 ladder, 3 tape, 4 zoom, 5 reveal, 6 hold
        public float PhaseProgress;   // 0..1 within the phase
        public float OverallProgress; // 0..1 across the whole boot
        public float FrameDraw;       // 0..1 frame perimeter draw-on
        public float ScanProgress;    // 0..1 scanline sweep during tape
        public float GlowPulse;       // 0..1 subtle pulse during reveal/hold
        public int AppIndex;
        public int AppCount;
    }

    internal static class HmdBootTimeline
    {
        // Matches the prefab defaults of PhysicalLoadingScreen in 0.35.
        public const float DefaultInitialDelay = 0.5f;
        public const float DefaultLadder = 0.3f;
        public const float DefaultTape = 0.2f;
        public const float DefaultIndex = 0.1f;
        public const float DefaultZoom = 0.2f;
        public const float DefaultAppAnim = 0.1f;
        public const float DefaultHold = 0.25f;
        public const int DefaultAppCount = 16;

        public static HmdBootVisualState Evaluate(
            float elapsed,
            float initialDelay,
            float ladder,
            float tape,
            float index,
            float zoom,
            float appAnim,
            float hold,
            int appCount,
            float gameRevealProgress,
            bool hasGameRevealProgress)
        {
            HmdBootVisualState state = new HmdBootVisualState();
            initialDelay = Mathf.Max(0f, initialDelay);
            ladder = Mathf.Max(0.001f, ladder);
            tape = Mathf.Max(0.001f, tape);
            index = Mathf.Max(0f, index);
            zoom = Mathf.Max(0.001f, zoom);
            appAnim = Mathf.Max(0.001f, appAnim);
            hold = Mathf.Max(0f, hold);
            appCount = Mathf.Clamp(appCount, 1, 64);

            float revealDuration = appAnim * appCount;
            float beforeReveal = initialDelay + ladder + tape + index + zoom;
            float total = beforeReveal + revealDuration + hold;

            float time = Mathf.Clamp(elapsed, 0f, total);
            if (time < initialDelay)
            {
                state.Phase = 1;
                state.PhaseProgress = initialDelay > 0.0001f
                    ? time / initialDelay
                    : 1f;
            }
            else if (time < initialDelay + ladder)
            {
                state.Phase = 2;
                state.PhaseProgress = (time - initialDelay) / ladder;
            }
            else if (time < initialDelay + ladder + tape + index)
            {
                float phaseStart = initialDelay + ladder;
                float phaseLength = tape + index;
                state.Phase = 3;
                state.PhaseProgress = (time - phaseStart) / phaseLength;
            }
            else if (time < beforeReveal)
            {
                float phaseStart = initialDelay + ladder + tape + index;
                state.Phase = 4;
                state.PhaseProgress = (time - phaseStart) / zoom;
            }
            else if (time < beforeReveal + revealDuration)
            {
                float phaseStart = beforeReveal;
                state.Phase = 5;
                state.PhaseProgress = (time - phaseStart) / revealDuration;
            }
            else
            {
                state.Phase = 6;
                state.PhaseProgress = hold > 0.0001f
                    ? (time - beforeReveal - revealDuration) / hold
                    : 1f;
            }

            state.PhaseProgress = Mathf.Clamp01(state.PhaseProgress);

            // The game computes progress from (i + p) / N in the reveal
            // loop. When the game reports it, align the reveal progress so
            // the mod never drifts from the loading screen.
            if (hasGameRevealProgress &&
                time >= beforeReveal &&
                state.Phase == 5)
            {
                float revealP = Mathf.Clamp01(gameRevealProgress);
                time = beforeReveal + revealP * revealDuration;
                state.PhaseProgress = revealP;
            }

            state.OverallProgress = Mathf.Clamp01(time / Mathf.Max(total, 0.0001f));

            if (state.Phase <= 1)
            {
                state.FrameDraw = 0f;
            }
            else if (state.Phase == 2)
            {
                state.FrameDraw = EaseOutCubic(state.PhaseProgress);
            }
            else
            {
                state.FrameDraw = 1f;
            }

            state.ScanProgress = state.Phase == 3
                ? Mathf.Clamp01(state.PhaseProgress / Mathf.Clamp01(tape / Mathf.Max(tape + index, 0.0001f)))
                : (state.Phase > 3 ? 1f : 0f);

            float pulse = 0f;
            if (state.Phase == 5)
            {
                float p = state.PhaseProgress;
                pulse = Mathf.Sin(p * Mathf.PI) * 0.35f +
                        (p >= 0.999f ? 0.35f : 0f);
            }
            else if (state.Phase == 6)
            {
                pulse = Mathf.Sin(state.PhaseProgress * Mathf.PI) * 0.55f;
            }

            state.GlowPulse = Mathf.Clamp01(pulse);
            state.AppCount = appCount;
            if (state.Phase == 5)
            {
                state.AppIndex = Mathf.Clamp(
                    Mathf.FloorToInt(state.PhaseProgress * appCount),
                    0,
                    appCount - 1);
            }
            else if (state.Phase >= 6)
            {
                state.AppIndex = appCount;
            }
            else
            {
                state.AppIndex = 0;
            }

            return state;
        }

        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }

    internal static class HmdBootHooks
    {
        public static int StartScreenId;
        public static int StartFrame;
        public static float StartTime;

        public static int ProgressScreenId;
        public static float ProgressValue;
        public static int ProgressFrame;

        public static int OverlaysRootId;
        public static int OverlaysFrame;
        public static bool OverlaysActive;
        public static float OverlaysTime;

        public static void Reset()
        {
            StartScreenId = 0;
            StartFrame = -1;
            StartTime = 0f;
            ProgressScreenId = 0;
            ProgressValue = 0f;
            ProgressFrame = -1000;
            OverlaysRootId = 0;
            OverlaysFrame = -1000;
            OverlaysActive = false;
            OverlaysTime = 0f;
        }

        public static void PrefixPlayStartup(object __instance)
        {
            UnityEngine.Object obj = __instance as UnityEngine.Object;
            if (obj == null)
            {
                return;
            }

            StartScreenId = obj.GetInstanceID();
            StartFrame = Time.frameCount;
            StartTime = Time.unscaledTime;
        }

        public static void PostfixSetProgress(object __instance, float value)
        {
            UnityEngine.Object obj = __instance as UnityEngine.Object;
            if (obj == null)
            {
                return;
            }

            ProgressScreenId = obj.GetInstanceID();
            ProgressValue = Mathf.Clamp01(value);
            ProgressFrame = Time.frameCount;
        }

        public static void PostfixSetOverlaysActive(object __instance, bool active)
        {
            UnityEngine.Object obj = __instance as UnityEngine.Object;
            if (obj == null)
            {
                return;
            }

            OverlaysRootId = obj.GetInstanceID();
            OverlaysFrame = Time.frameCount;
            OverlaysActive = active;
            OverlaysTime = Time.unscaledTime;
        }
    }

    internal sealed class HmdBootSync : IDisposable
    {
        private const string HarmonyId = "HMDFLIROverlay.HmdBootSync";
        private static readonly BindingFlags StaticFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly BindingFlags InstanceFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private readonly Action<string> _log;
        private Harmony _harmony;
        private bool _hooksInstalled;

        private Type _rootType;
        private Type _screenType;
        private Type _modeManagerType;
        private Type _appManagerType;
        private Type _bootHandlerType;
        private FieldInfo _rootInstanceField;
        private FieldInfo _modeInstanceField;
        private FieldInfo _appManagerInstanceField;
        private FieldInfo _isBootingField;
        private PropertyInfo _loadingScreenProperty;
        private PropertyInfo _isPlayingProperty;
        private PropertyInfo _isPhysical3DProperty;
        private PropertyInfo _appsProperty;
        private PropertyInfo _dockAllowedProperty;
        private FieldInfo _initialDelayField;
        private FieldInfo _ladderField;
        private FieldInfo _tapeField;
        private FieldInfo _indexField;
        private FieldInfo _zoomField;
        private FieldInfo _appAnimField;
        private FieldInfo _holdField;
        private FieldInfo _loadingBarFillField;
        private FieldInfo _initialBarScaleField;
        private bool _typesResolved;
        private float _nextTypeResolve;

        private int _screenId;
        private int _rootId;
        private bool _started;
        private bool _completed;
        private bool _preboot;
        private bool _bootAvailable;
        private bool _active;
        private bool _usedHookStart;
        private bool _sawPlaying;
        private float _elapsed;
        private float _initialDelay = HmdBootTimeline.DefaultInitialDelay;
        private float _ladder = HmdBootTimeline.DefaultLadder;
        private float _tape = HmdBootTimeline.DefaultTape;
        private float _index = HmdBootTimeline.DefaultIndex;
        private float _zoom = HmdBootTimeline.DefaultZoom;
        private float _appAnim = HmdBootTimeline.DefaultAppAnim;
        private float _hold = HmdBootTimeline.DefaultHold;
        private int _appCount = HmdBootTimeline.DefaultAppCount;
        private float _gameProgress;
        private bool _hasGameProgress;
        private int _progressFrame = -1000;
        private HmdBootVisualState _state;
        private float _completeTime = -1000f;
        private bool _justCompleted;
        private bool _aborted;
        private string _status = "idle";
        private string _source = "none";
        private int _lastCommittedScreenId;

        public HmdBootSync(Action<string> log)
        {
            _log = log;
        }

        public bool Installed => _hooksInstalled;
        public string HookError { get; private set; } = "none";
        public bool Active => _active;
        public bool PreBootSuppressed => _preboot;
        public bool CompletedThisMission => _completed;
        public bool BootAvailableThisMission => _bootAvailable;
        public bool JustCompleted => _justCompleted;
        public HmdBootVisualState State => _state;
        public string Status => _status;
        public string Source => _source;
        public int AppCount => _appCount;
        public float Duration => _initialDelay + _ladder + _tape + _index + _zoom +
                                 _appAnim * Mathf.Max(1, _appCount) + _hold;

        public void Install()
        {
            if (_hooksInstalled)
            {
                return;
            }

            try
            {
                ResolveTypes(force: true);
                if (_screenType == null || _rootType == null)
                {
                    HookError = "game boot types unavailable";
                    return;
                }

                Harmony harmony = new Harmony(HarmonyId);
                int patched = 0;
                MethodInfo play = _screenType.GetMethod(
                    "PlayStartupAnimation",
                    InstanceFlags);
                if (play != null)
                {
                    harmony.Patch(
                        play,
                        prefix: new HarmonyMethod(typeof(HmdBootHooks).GetMethod(
                            nameof(HmdBootHooks.PrefixPlayStartup))));
                    patched++;
                }

                MethodInfo setProgress = _screenType.GetMethod(
                    "SetProgress",
                    InstanceFlags);
                if (setProgress != null)
                {
                    harmony.Patch(
                        setProgress,
                        postfix: new HarmonyMethod(typeof(HmdBootHooks).GetMethod(
                            nameof(HmdBootHooks.PostfixSetProgress))));
                    patched++;
                }

                MethodInfo setOverlays = _rootType.GetMethod(
                    "SetOverlaysActive",
                    InstanceFlags);
                if (setOverlays != null)
                {
                    harmony.Patch(
                        setOverlays,
                        postfix: new HarmonyMethod(typeof(HmdBootHooks).GetMethod(
                            nameof(HmdBootHooks.PostfixSetOverlaysActive))));
                    patched++;
                }

                _harmony = harmony;
                _hooksInstalled = patched > 0;
                HookError = _hooksInstalled ? "none" : "no methods patched";
                _log?.Invoke(
                    "HMD boot sync hooks: " +
                    (_hooksInstalled ? patched + " patches installed" : "polling only") +
                    " (" + HookError + ").");
            }
            catch (Exception exception)
            {
                _hooksInstalled = false;
                HookError = exception.Message;
                _log?.Invoke(
                    "HMD boot Harmony hooks unavailable; using polling: " +
                    exception.Message);
            }
        }

        public void Dispose()
        {
            if (_harmony != null)
            {
                try
                {
                    Harmony.UnpatchID(HarmonyId);
                }
                catch
                {
                }

                _harmony = null;
            }

            _hooksInstalled = false;
            _active = false;
            _preboot = false;
            _completed = false;
        }

        public void Tick(bool isCockpit, Aircraft aircraft)
        {
            _justCompleted = false;
            if (!isCockpit || aircraft == null)
            {
                ResetState("not in cockpit");
                return;
            }

            if (Time.frameCount >= NextTypeResolveFrame)
            {
                ResolveTypes(force: false);
            }

            object root = GetStaticInstance(_rootType, _rootInstanceField);
            object modeManager = GetStaticInstance(_modeManagerType, _modeInstanceField);
            bool physical3D = true;
            if (modeManager != null && _isPhysical3DProperty != null)
            {
                try
                {
                    physical3D = (bool)_isPhysical3DProperty.GetValue(modeManager, null);
                }
                catch
                {
                    physical3D = false;
                }
            }
            else if (_modeManagerType == null)
            {
                physical3D = false;
            }

            if (!physical3D)
            {
                ResetState("legacy HUD mode");
                return;
            }

            object screen = null;
            if (root != null && _loadingScreenProperty != null)
            {
                try
                {
                    screen = _loadingScreenProperty.GetValue(root, null);
                }
                catch
                {
                    screen = null;
                }
            }

            UnityEngine.Object rootObj = root as UnityEngine.Object;
            int rootId = rootObj != null ? rootObj.GetInstanceID() : 0;
            UnityEngine.Object screenObj = screen as UnityEngine.Object;
            Component screenComponent = screen as Component;
            int screenId = screenObj != null ? screenObj.GetInstanceID() : 0;
            bool screenAlive = screenComponent != null &&
                               screenComponent.gameObject != null &&
                               screenComponent.gameObject.activeInHierarchy;

            if (screenId != _lastCommittedScreenId && screenId != 0)
            {
                // A new loading screen instance means a new aircraft/mission.
                ClearMissionState();
                _lastCommittedScreenId = screenId;
                _screenId = screenId;
                _rootId = rootId;
            }

            _rootId = rootId;
            _bootAvailable = screenObj != null;

            bool isBooting = false;
            if (_bootHandlerType != null && _isBootingField != null)
            {
                try
                {
                    isBooting = (bool)_isBootingField.GetValue(null);
                }
                catch
                {
                    isBooting = false;
                }
            }

            bool isPlaying = false;
            if (screenObj != null && _isPlayingProperty != null)
            {
                try
                {
                    isPlaying = (bool)_isPlayingProperty.GetValue(screen, null);
                }
                catch
                {
                    isPlaying = false;
                }
            }

            bool hookStart = _hooksInstalled &&
                             screenId != 0 &&
                             HmdBootHooks.StartScreenId == screenId &&
                             Time.frameCount - HmdBootHooks.StartFrame <= 2;

            // Poll edge: the loading screen becomes playing when the game
            // boot starts (and stays playing through the hold).
            bool shouldStart = !_started &&
                               !_completed &&
                               screenObj != null &&
                               (hookStart || isPlaying);

            if (shouldStart)
            {
                BeginBoot(screen, screenId, hookStart);
            }

            _preboot = !_started &&
                       !_completed &&
                       !_aborted &&
                       isBooting &&
                       screenObj != null &&
                       !isPlaying;

            if (_active)
            {
                if (IsOverlaysHookComplete(rootId))
                {
                    CompleteBoot("game overlays active");
                }
                else if (screenObj == null)
                {
                    CompleteBoot("loading screen destroyed");
                }
                else if (!screenAlive && !isPlaying && _sawPlaying)
                {
                    // The loading screen is disabled when the animation
                    // completes; treat that as completion.
                    CompleteBoot("loading screen closed");
                }
                else
                {
                    UpdateActive(screen, screenId, isPlaying, rootId);
                }
            }
            else
            {
                _state = default(HmdBootVisualState);
            }
        }

        private int NextTypeResolveFrame;

        private void BeginBoot(object screen, int screenId, bool viaHook)
        {
            _started = true;
            _completed = false;
            _aborted = false;
            _active = true;
            _preboot = false;
            _usedHookStart = viaHook;
            _sawPlaying = false;
            _screenId = screenId;
            _elapsed = 0f;
            _gameProgress = 0f;
            _hasGameProgress = false;
            _progressFrame = -1000;

            ReadTimings(screen);
            ReadAppCount();
            _source = viaHook ? "harmony" : "poll";
            _status = "active";
            _log?.Invoke(
                "Game HMD boot started (" + _source + "): " +
                _appCount + " apps, duration " + Duration.ToString("0.00") + "s.");
        }

        private void UpdateActive(object screen, int screenId, bool isPlaying, int rootId)
        {
            if (isPlaying)
            {
                _sawPlaying = true;
            }

            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                _elapsed += dt;
            }

            // Capture game progress from the Harmony postfix or the
            // loading bar's local scale.
            _hasGameProgress = false;
            if (_hooksInstalled &&
                HmdBootHooks.ProgressScreenId == screenId &&
                Time.frameCount - HmdBootHooks.ProgressFrame <= 3)
            {
                _gameProgress = HmdBootHooks.ProgressValue;
                _hasGameProgress = true;
                _progressFrame = Time.frameCount;
            }
            else
            {
                float reflected;
                if (TryReadBarProgress(screen, out reflected))
                {
                    _gameProgress = reflected;
                    _hasGameProgress = true;
                }
            }

            bool overlaysComplete = IsOverlaysHookComplete(rootId);

            _state = HmdBootTimeline.Evaluate(
                _elapsed,
                _initialDelay,
                _ladder,
                _tape,
                _index,
                _zoom,
                _appAnim,
                _hold,
                _appCount,
                _gameProgress,
                _hasGameProgress && _elapsed >= GetBeforeReveal());

            float total = Duration;
            bool finished = overlaysComplete ||
                            _elapsed >= total + 1.5f;

            if (finished)
            {
                CompleteBoot(overlaysComplete ? "game overlays active" : "timer fallback");
                return;
            }

            _status = "active phase " + (_state.Phase == 0 ? 1 : _state.Phase) +
                      " " + (_state.OverallProgress * 100f).ToString("0") + "%";
        }

        private bool IsOverlaysHookComplete(int rootId)
        {
            return _hooksInstalled &&
                   HmdBootHooks.OverlaysRootId != 0 &&
                   (rootId == 0 || HmdBootHooks.OverlaysRootId == rootId) &&
                   HmdBootHooks.OverlaysActive &&
                   HmdBootHooks.OverlaysFrame >= 0 &&
                   Time.unscaledTime - HmdBootHooks.OverlaysTime < 2.5f;
        }

        private void CompleteBoot(string reason)
        {
            _active = false;
            _completed = true;
            _justCompleted = true;
            _preboot = false;
            _completeTime = Time.unscaledTime;
            _state = HmdBootTimeline.Evaluate(
                Duration,
                _initialDelay,
                _ladder,
                _tape,
                _index,
                _zoom,
                _appAnim,
                _hold,
                _appCount,
                1f,
                true);
            _status = "complete (" + reason + ")";
            _log?.Invoke("Game HMD boot complete: " + reason + ".");
        }

        private void ResetState(string reason)
        {
            if (_active || _started || _preboot)
            {
                _status = "reset: " + reason;
            }

            _active = false;
            _preboot = false;
            _started = false;
            _bootAvailable = false;
            _state = default(HmdBootVisualState);
        }

        private void ClearMissionState()
        {
            _active = false;
            _preboot = false;
            _started = false;
            _completed = false;
            _aborted = false;
            _bootAvailable = false;
            _state = default(HmdBootVisualState);
            _status = "idle";
            _source = "none";
            _screenId = 0;
        }

        private float GetBeforeReveal()
        {
            return _initialDelay + _ladder + _tape + _index + _zoom;
        }

        private void ReadTimings(object screen)
        {
            _initialDelay = ReadFloat(screen, _initialDelayField, HmdBootTimeline.DefaultInitialDelay);
            _ladder = ReadFloat(screen, _ladderField, HmdBootTimeline.DefaultLadder);
            _tape = ReadFloat(screen, _tapeField, HmdBootTimeline.DefaultTape);
            _index = ReadFloat(screen, _indexField, HmdBootTimeline.DefaultIndex);
            _zoom = ReadFloat(screen, _zoomField, HmdBootTimeline.DefaultZoom);
            _appAnim = ReadFloat(screen, _appAnimField, HmdBootTimeline.DefaultAppAnim);
            _hold = ReadFloat(screen, _holdField, HmdBootTimeline.DefaultHold);
            if (_initialDelay < 0f) _initialDelay = 0f;
            if (_ladder <= 0.001f) _ladder = HmdBootTimeline.DefaultLadder;
            if (_tape <= 0.001f) _tape = HmdBootTimeline.DefaultTape;
            if (_index < 0f) _index = 0f;
            if (_zoom <= 0.001f) _zoom = HmdBootTimeline.DefaultZoom;
            if (_appAnim <= 0.001f) _appAnim = HmdBootTimeline.DefaultAppAnim;
            if (_hold < 0f) _hold = 0f;
        }

        private static float ReadFloat(object target, FieldInfo field, float fallback)
        {
            if (target == null || field == null)
            {
                return fallback;
            }

            try
            {
                object value = field.GetValue(target);
                if (value is float f && !float.IsNaN(f) && !float.IsInfinity(f))
                {
                    return f;
                }
            }
            catch
            {
            }

            return fallback;
        }

        private void ReadAppCount()
        {
            _appCount = HmdBootTimeline.DefaultAppCount;
            object appManager = GetStaticInstance(_appManagerType, _appManagerInstanceField);
            if (appManager == null || _appsProperty == null)
            {
                return;
            }

            try
            {
                Array apps = _appsProperty.GetValue(appManager, null) as Array;
                if (apps != null && apps.Length > 1)
                {
                    _appCount = Mathf.Clamp(apps.Length - 1, 1, 64);
                }
            }
            catch
            {
            }
        }

        private bool TryReadBarProgress(object screen, out float progress)
        {
            progress = 0f;
            if (screen == null ||
                _loadingBarFillField == null ||
                _initialBarScaleField == null)
            {
                return false;
            }

            try
            {
                Component fill = _loadingBarFillField.GetValue(screen) as Component;
                if (fill == null)
                {
                    return false;
                }

                Vector3 initial = (Vector3)_initialBarScaleField.GetValue(screen);
                if (Mathf.Abs(initial.x) < 0.0001f)
                {
                    return false;
                }

                progress = Mathf.Clamp01(fill.transform.localScale.x / initial.x);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private object GetStaticInstance(Type type, FieldInfo field)
        {
            if (type == null)
            {
                return null;
            }

            if (field == null)
            {
                return null;
            }

            try
            {
                return field.GetValue(null);
            }
            catch
            {
                return null;
            }
        }

        private void ResolveTypes(bool force)
        {
            if (_typesResolved && !force && Time.unscaledTime < _nextTypeResolve)
            {
                return;
            }

            _nextTypeResolve = Time.unscaledTime + 1f;
            NextTypeResolveFrame = Time.frameCount + 60;
            _typesResolved = true;

            try
            {
                Assembly assembly = typeof(Aircraft).Assembly;
                _rootType = FindType(assembly, "NuclearOption.PhysicalHUD.PhysicalHUDRoot");
                _screenType = FindType(assembly, "NuclearOption.PhysicalHUD.PhysicalLoadingScreen");
                _modeManagerType = FindType(assembly, "NuclearOption.PhysicalHUD.HUDModeManager");
                _appManagerType = FindType(assembly, "NuclearOption.PhysicalHUD.PhysicalHUDAppManager");
                _bootHandlerType = FindType(assembly, "BootHandler");

                if (_rootType != null)
                {
                    _rootInstanceField = FindStaticField(_rootType, "i");
                    _loadingScreenProperty = _rootType.GetProperty(
                        "LoadingScreen",
                        InstanceFlags);
                }

                if (_screenType != null)
                {
                    _isPlayingProperty = _screenType.GetProperty("IsPlaying", InstanceFlags);
                    _initialDelayField = _screenType.GetField("initialDelaySeconds", InstanceFlags);
                    _ladderField = _screenType.GetField("ladderUnfoldDuration", InstanceFlags);
                    _tapeField = _screenType.GetField("tapeUnfoldDuration", InstanceFlags);
                    _indexField = _screenType.GetField("indexPopDuration", InstanceFlags);
                    _zoomField = _screenType.GetField("screenZoomDuration", InstanceFlags);
                    _appAnimField = _screenType.GetField("appAnimDuration", InstanceFlags);
                    _holdField = _screenType.GetField("endHoldSeconds", InstanceFlags);
                    _loadingBarFillField = _screenType.GetField("loadingBarFill", InstanceFlags);
                    _initialBarScaleField = _screenType.GetField("initialBarScale", InstanceFlags);
                }

                if (_modeManagerType != null)
                {
                    _modeInstanceField = FindStaticField(_modeManagerType, "i");
                    _isPhysical3DProperty = _modeManagerType.GetProperty("IsPhysical3D", InstanceFlags);
                }

                if (_appManagerType != null)
                {
                    _appManagerInstanceField = FindStaticField(_appManagerType, "i");
                    _appsProperty = _appManagerType.GetProperty("Apps", InstanceFlags);
                    _dockAllowedProperty = _appManagerType.GetProperty("IsVisorDockingAllowed", InstanceFlags);
                }

                if (_bootHandlerType != null)
                {
                    _isBootingField = _bootHandlerType.GetField("IsBooting", StaticFlags);
                }
            }
            catch (Exception exception)
            {
                HookError = exception.Message;
            }
        }

        private static Type FindType(Assembly assembly, string name)
        {
            Type type = assembly != null ? assembly.GetType(name, false) : null;
            if (type != null)
            {
                return type;
            }

            try
            {
                return Type.GetType(name + ", Assembly-CSharp", false);
            }
            catch
            {
                return null;
            }
        }

        private static FieldInfo FindStaticField(Type type, string name)
        {
            Type current = type;
            while (current != null)
            {
                FieldInfo field = current.GetField(name, StaticFlags | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }

                current = current.BaseType;
            }

            return type.GetField(name, StaticFlags);
        }
    }
}
