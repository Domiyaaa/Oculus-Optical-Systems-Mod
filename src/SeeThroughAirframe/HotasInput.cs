using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class HotasInput
    {
        private const float AxisOnThreshold = 0.62f;
        private const float AxisOffThreshold = 0.45f;
        private const float CaptureTimeout = 8f;

        private static readonly HotasAction[] Actions =
        {
            HotasAction.ToggleFlir,
            HotasAction.ZoomIn,
            HotasAction.ZoomOut,
            HotasAction.ZoomReset,
            HotasAction.ResetColors,
            HotasAction.CrosshairEditor,
            HotasAction.ReloadPng,
            HotasAction.PresetDay,
            HotasAction.PresetNight
        };

        private static readonly Dictionary<HotasAction, string> ActionNames =
            new Dictionary<HotasAction, string>
            {
                { HotasAction.ToggleFlir, "Cycle Vision Mode" },
                { HotasAction.ZoomIn, "Zoom In (held)" },
                { HotasAction.ZoomOut, "Zoom Out (held)" },
                { HotasAction.ZoomReset, "Reset Zoom" },
                { HotasAction.ResetColors, "Reset Colors" },
                { HotasAction.CrosshairEditor, "Crosshair Editor" },
                { HotasAction.ReloadPng, "Reload PNG" },
                { HotasAction.PresetDay, "Preset Day" },
                { HotasAction.PresetNight, "Preset Night" }
            };

        private static readonly string[] DirectionNames =
        {
            "Up", "Down", "Left", "Right", "Up Left", "Up Right", "Down Left", "Down Right"
        };

        private readonly ConfigFile _config;
        private readonly Action<string> _log;
        private readonly Dictionary<HotasAction, ConfigEntry<string>> _entries =
            new Dictionary<HotasAction, ConfigEntry<string>>();
        private readonly Dictionary<HotasAction, HotasBinding> _bindings =
            new Dictionary<HotasAction, HotasBinding>();
        private readonly Dictionary<HotasAction, string> _bindingText =
            new Dictionary<HotasAction, string>();
        private readonly Dictionary<HotasAction, bool> _held =
            new Dictionary<HotasAction, bool>();
        private readonly Dictionary<HotasAction, bool> _previous =
            new Dictionary<HotasAction, bool>();
        private readonly Dictionary<HotasAction, string> _captureStatus =
            new Dictionary<HotasAction, string>();
        private readonly Dictionary<HotasAction, bool> _suppressUntilRelease =
            new Dictionary<HotasAction, bool>();
        private readonly Dictionary<string, float> _axisBaseline =
            new Dictionary<string, float>();
        private readonly Dictionary<string, Vector2> _axis2DBaseline =
            new Dictionary<string, Vector2>();
        private readonly Dictionary<string, bool> _buttonBaseline =
            new Dictionary<string, bool>();
        private readonly Dictionary<string, int> _hatBaseline =
            new Dictionary<string, int>();
        private readonly Dictionary<string, int> _dpadBaseline =
            new Dictionary<string, int>();

        private HotasAction? _capturing;
        private float _captureStarted;
        private bool _loggedDevices;

        public HotasInput(ConfigFile config, Action<string> log)
        {
            _config = config;
            _log = log;

            for (int i = 0; i < Actions.Length; i++)
            {
                HotasAction action = Actions[i];
                string actionName = ActionNames[action];
                ConfigEntry<string> entry = config.Bind(
                    "HOTAS",
                    actionName,
                    string.Empty,
                    new ConfigDescription(
                        "HOTAS element for " + actionName +
                        ". Use Bind HOTAS, then press a button, hat, d-pad, or axis.",
                        null,
                        new ConfigurationManagerAttributes
                        {
                            CustomDrawer = DrawBindingDrawer,
                            HideDefaultButton = true,
                            IsAdvanced = true
                        }));

                _entries[action] = entry;
                _bindingText[action] = entry.Value ?? string.Empty;
                _bindings[action] = HotasBinding.Parse(entry.Value);
                _held[action] = false;
                _previous[action] = false;
                _captureStatus[action] = string.Empty;
                _suppressUntilRelease[action] = false;
            }
        }

        public bool IsCapturing => _capturing.HasValue;
        public HotasAction? CapturingAction => _capturing;
        public string CapturingLabel =>
            _capturing.HasValue ? ActionNames[_capturing.Value] : string.Empty;

        public ConfigEntry<string> GetEntry(HotasAction action)
        {
            ConfigEntry<string> entry;
            return _entries.TryGetValue(action, out entry) ? entry : null;
        }

        public IList<ConfigEntry<string>> Entries
        {
            get
            {
                List<ConfigEntry<string>> result = new List<ConfigEntry<string>>();
                for (int i = 0; i < Actions.Length; i++)
                {
                    result.Add(_entries[Actions[i]]);
                }

                return result;
            }
        }

        public void Update()
        {
            if (!ReInput.isReady)
            {
                return;
            }

            if (!_loggedDevices)
            {
                _loggedDevices = true;
                IList<Joystick> detected = ReInput.controllers.Joysticks;
                if (detected == null || detected.Count == 0)
                {
                    _log?.Invoke("HOTAS: no Rewired joystick detected yet.");
                }
                else
                {
                    for (int i = 0; i < detected.Count; i++)
                    {
                        Joystick joystick = detected[i];
                        _log?.Invoke(
                            "HOTAS: " + (joystick.hardwareName ?? joystick.name) +
                            " buttons=" + joystick.buttonCount +
                            " hats=" + joystick.hatCount +
                            " d-pads=" + joystick.directionalPadCount +
                            " axes=" + joystick.axisCount +
                            " 2D=" + joystick.axis2DCount);
                    }
                }
            }

            if (_capturing.HasValue)
            {
                if (Time.unscaledTime - _captureStarted > CaptureTimeout)
                {
                    _captureStatus[_capturing.Value] = "Capture timed out.";
                    _capturing = null;
                }
                else if (Time.unscaledTime - _captureStarted >= 0.2f)
                {
                    HotasAction action = _capturing.Value;
                    string captured;
                    if (TryCapture(out captured))
                    {
                        SetBinding(action, captured);
                        _suppressUntilRelease[action] = true;
                        _captureStatus[action] = "Bound: " + Describe(captured);
                        _capturing = null;
                        return;
                    }
                }
            }

            IList<Joystick> joysticks = ReInput.controllers.Joysticks;
            for (int i = 0; i < Actions.Length; i++)
            {
                HotasAction action = Actions[i];
                ConfigEntry<string> entry = _entries[action];
                string text = entry.Value ?? string.Empty;
                if (!string.Equals(text, _bindingText[action], StringComparison.Ordinal))
                {
                    _bindingText[action] = text;
                    _bindings[action] = HotasBinding.Parse(text);
                }

                bool active = Evaluate(_bindings[action], joysticks, _held[action]);
                bool suppressed;
                _suppressUntilRelease.TryGetValue(action, out suppressed);
                if (suppressed && !active)
                {
                    _suppressUntilRelease[action] = false;
                }

                _previous[action] = _held[action];
                _held[action] = active;
            }
        }

        public bool WasPressed(HotasAction action)
        {
            bool suppressed;
            if (_suppressUntilRelease.TryGetValue(action, out suppressed) && suppressed)
            {
                return false;
            }

            return IsHeld(action) && !WasHeldPreviously(action);
        }

        public bool IsHeld(HotasAction action)
        {
            bool value;
            return _held.TryGetValue(action, out value) && value;
        }

        public void BeginCapture(HotasAction action)
        {
            _capturing = action;
            _captureStarted = Time.unscaledTime;
            _captureStatus[action] =
                "Release all controls, then press the HOTAS element to bind.";
            CaptureInputBaselines();
            for (int i = 0; i < Actions.Length; i++)
            {
                _held[Actions[i]] = false;
                _previous[Actions[i]] = false;
            }
        }

        public void CancelCapture()
        {
            if (_capturing.HasValue)
            {
                _captureStatus[_capturing.Value] = "Capture cancelled.";
                _capturing = null;
            }
        }

        public void Clear(HotasAction action)
        {
            SetBinding(action, string.Empty);
            _captureStatus[action] = "Binding cleared.";
        }

        public string DescribeAction(HotasAction action)
        {
            ConfigEntry<string> entry;
            if (!_entries.TryGetValue(action, out entry))
            {
                return string.Empty;
            }

            return Describe(entry.Value);
        }

        public string CaptureStatus(HotasAction action)
        {
            string status;
            return _captureStatus.TryGetValue(action, out status) ? status : string.Empty;
        }

        public bool IsActionEntry(ConfigEntryBase entry)
        {
            if (entry == null)
            {
                return false;
            }

            for (int i = 0; i < Actions.Length; i++)
            {
                if (ReferenceEquals(_entries[Actions[i]], entry))
                {
                    return true;
                }
            }

            return false;
        }

        public HotasAction? ActionForEntry(ConfigEntryBase entry)
        {
            for (int i = 0; i < Actions.Length; i++)
            {
                if (ReferenceEquals(_entries[Actions[i]], entry))
                {
                    return Actions[i];
                }
            }

            return null;
        }

        public void DrawBindingDrawer(ConfigEntryBase entry)
        {
            HotasAction? action = ActionForEntry(entry);
            if (!action.HasValue)
            {
                GUILayout.Label(Describe(entry != null ? entry.BoxedValue as string : string.Empty));
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(Describe(entry.BoxedValue as string), GUILayout.ExpandWidth(true));

            string bindLabel = _capturing.HasValue && _capturing.Value == action.Value
                ? "Cancel"
                : "Bind HOTAS";
            if (GUILayout.Button(bindLabel, GUILayout.Width(100f)))
            {
                if (_capturing.HasValue && _capturing.Value == action.Value)
                {
                    CancelCapture();
                }
                else
                {
                    BeginCapture(action.Value);
                }
            }

            if (GUILayout.Button("Clear", GUILayout.Width(58f)))
            {
                Clear(action.Value);
            }

            GUILayout.EndHorizontal();

            string status = CaptureStatus(action.Value);
            if (!string.IsNullOrEmpty(status))
            {
                GUILayout.Label(status);
            }
        }

        private void CaptureInputBaselines()
        {
            _axisBaseline.Clear();
            _axis2DBaseline.Clear();
            _buttonBaseline.Clear();
            _hatBaseline.Clear();
            _dpadBaseline.Clear();
            if (!ReInput.isReady)
            {
                return;
            }

            IList<Joystick> joysticks = ReInput.controllers.Joysticks;
            for (int joyIndex = 0; joyIndex < joysticks.Count; joyIndex++)
            {
                Joystick joystick = joysticks[joyIndex];
                if (joystick == null)
                {
                    continue;
                }

                string prefix = JoystickKey(joystick);
                for (int buttonIndex = 0; buttonIndex < joystick.buttonCount; buttonIndex++)
                {
                    _buttonBaseline[prefix + "|button|" + buttonIndex] =
                        joystick.Buttons[buttonIndex].value;
                }

                for (int hatIndex = 0; hatIndex < joystick.hatCount; hatIndex++)
                {
                    HotasDirection direction;
                    _hatBaseline[prefix + "|hat|" + hatIndex] =
                        TryGetHatDirection(joystick.Hats[hatIndex], out direction)
                            ? (int)direction
                            : -1;
                }

                for (int padIndex = 0; padIndex < joystick.directionalPadCount; padIndex++)
                {
                    HotasDirection direction;
                    _dpadBaseline[prefix + "|dpad|" + padIndex] =
                        TryGetDpadDirection(
                            joystick.DirectionalPads[padIndex],
                            out direction)
                            ? (int)direction
                            : -1;
                }

                for (int axisIndex = 0; axisIndex < joystick.axisCount; axisIndex++)
                {
                    _axisBaseline[prefix + "|" + axisIndex] =
                        joystick.Axes[axisIndex].valueRaw;
                }

                for (int axisIndex = 0; axisIndex < joystick.axis2DCount; axisIndex++)
                {
                    _axis2DBaseline[prefix + "|" + axisIndex] =
                        joystick.Axes2D[axisIndex].valueRaw;
                }
            }
        }

        private bool AxisMoved(Joystick joystick, int axisIndex, float value)
        {
            float baseline;
            if (!_axisBaseline.TryGetValue(
                    JoystickKey(joystick) + "|" + axisIndex,
                    out baseline))
            {
                baseline = 0f;
            }

            return Mathf.Abs(value - baseline) >= 0.32f;
        }

        private bool Axis2DMoved(Joystick joystick, int axisIndex, Vector2 value)
        {
            Vector2 baseline;
            if (!_axis2DBaseline.TryGetValue(
                    JoystickKey(joystick) + "|" + axisIndex,
                    out baseline))
            {
                baseline = Vector2.zero;
            }

            return (value - baseline).magnitude >= 0.32f;
        }

        private static string JoystickKey(Joystick joystick)
        {
            return joystick != null
                ? joystick.deviceInstanceGuid.ToString() + "|" +
                  (joystick.hardwareName ?? string.Empty)
                : string.Empty;
        }

        private bool TryCapture(out string value)
        {
            value = null;
            IList<Joystick> joysticks = ReInput.controllers.Joysticks;
            if (joysticks == null || joysticks.Count == 0)
            {
                return false;
            }

            for (int joyIndex = 0; joyIndex < joysticks.Count; joyIndex++)
            {
                Joystick joystick = joysticks[joyIndex];
                if (joystick == null || !joystick.enabled)
                {
                    continue;
                }

                HotasDirection direction;
                string prefix = JoystickKey(joystick);
                for (int hatIndex = 0; hatIndex < joystick.hatCount; hatIndex++)
                {
                    string key = prefix + "|hat|" + hatIndex;
                    if (TryGetHatDirection(joystick.Hats[hatIndex], out direction))
                    {
                        int baseline;
                        _hatBaseline.TryGetValue(key, out baseline);
                        if (baseline < 0)
                        {
                            value = FormatBinding(
                                joystick,
                                HotasElementKind.Hat,
                                hatIndex,
                                direction);
                            return true;
                        }
                    }
                    else
                    {
                        _hatBaseline[key] = -1;
                    }
                }

                for (int padIndex = 0; padIndex < joystick.directionalPadCount; padIndex++)
                {
                    string key = prefix + "|dpad|" + padIndex;
                    if (TryGetDpadDirection(
                            joystick.DirectionalPads[padIndex],
                            out direction))
                    {
                        int baseline;
                        _dpadBaseline.TryGetValue(key, out baseline);
                        if (baseline < 0)
                        {
                            value = FormatBinding(
                                joystick,
                                HotasElementKind.DirectionalPad,
                                padIndex,
                                direction);
                            return true;
                        }
                    }
                    else
                    {
                        _dpadBaseline[key] = -1;
                    }
                }

                for (int buttonIndex = 0; buttonIndex < joystick.buttonCount; buttonIndex++)
                {
                    string key = prefix + "|button|" + buttonIndex;
                    bool baseline;
                    _buttonBaseline.TryGetValue(key, out baseline);
                    if (joystick.Buttons[buttonIndex].value)
                    {
                        if (!baseline)
                        {
                            value = FormatBinding(
                                joystick,
                                HotasElementKind.Button,
                                buttonIndex,
                                HotasDirection.Up);
                            return true;
                        }
                    }
                    else
                    {
                        _buttonBaseline[key] = false;
                    }
                }

                for (int axisIndex = 0; axisIndex < joystick.axis2DCount; axisIndex++)
                {
                    Vector2 axis = joystick.Axes2D[axisIndex].valueRaw;
                    if (Axis2DMoved(joystick, axisIndex, axis) &&
                        TryGetAxis2DDirection(axis, out direction))
                    {
                        value = FormatBinding(
                            joystick,
                            HotasElementKind.Axis2D,
                            axisIndex,
                            direction);
                        return true;
                    }
                }

                for (int axisIndex = 0; axisIndex < joystick.axisCount; axisIndex++)
                {
                    float axis = joystick.Axes[axisIndex].valueRaw;
                    if (Mathf.Abs(axis) >= AxisOnThreshold &&
                        AxisMoved(joystick, axisIndex, axis))
                    {
                        int sign = axis > 0f ? 1 : -1;
                        value = FormatBinding(
                            joystick,
                            HotasElementKind.Axis,
                            axisIndex,
                            HotasDirection.Up,
                            sign);
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool Evaluate(
            HotasBinding binding,
            IList<Joystick> joysticks,
            bool previouslyHeld)
        {
            if (binding == null ||
                binding.Kind == HotasElementKind.None ||
                joysticks == null)
            {
                return false;
            }

            for (int i = 0; i < joysticks.Count; i++)
            {
                Joystick joystick = joysticks[i];
                if (joystick == null ||
                    !joystick.enabled ||
                    !Matches(binding, joystick))
                {
                    continue;
                }

                switch (binding.Kind)
                {
                    case HotasElementKind.Button:
                        return binding.Index >= 0 &&
                               binding.Index < joystick.buttonCount &&
                               joystick.Buttons[binding.Index].value;

                    case HotasElementKind.Hat:
                        return binding.Index >= 0 &&
                               binding.Index < joystick.hatCount &&
                               IsHatDirectionHeld(
                                   joystick.Hats[binding.Index],
                                   binding.Direction);

                    case HotasElementKind.DirectionalPad:
                        return binding.Index >= 0 &&
                               binding.Index < joystick.directionalPadCount &&
                               IsDpadDirectionHeld(
                                   joystick.DirectionalPads[binding.Index],
                                   binding.Direction);

                    case HotasElementKind.Axis:
                    {
                        if (binding.Index < 0 || binding.Index >= joystick.axisCount)
                        {
                            return false;
                        }

                        float value = joystick.Axes[binding.Index].valueRaw;
                        float threshold = previouslyHeld
                            ? AxisOffThreshold
                            : AxisOnThreshold;
                        return binding.Sign >= 0
                            ? value >= threshold
                            : value <= -threshold;
                    }

                    case HotasElementKind.Axis2D:
                    {
                        if (binding.Index < 0 || binding.Index >= joystick.axis2DCount)
                        {
                            return false;
                        }

                        Vector2 value = joystick.Axes2D[binding.Index].valueRaw;
                        float threshold = previouslyHeld
                            ? AxisOffThreshold
                            : AxisOnThreshold;
                        return IsAxis2DDirectionHeld(value, binding.Direction, threshold);
                    }
                }
            }

            return false;
        }

        private static bool Matches(HotasBinding binding, Joystick joystick)
        {
            if (!string.IsNullOrEmpty(binding.DeviceGuid))
            {
                return string.Equals(
                    binding.DeviceGuid,
                    joystick.deviceInstanceGuid.ToString(),
                    StringComparison.OrdinalIgnoreCase);
            }

            return !string.IsNullOrEmpty(binding.DeviceName) &&
                   !string.IsNullOrEmpty(joystick.hardwareName) &&
                   joystick.hardwareName.IndexOf(
                       binding.DeviceName,
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool TryGetHatDirection(
            Controller.Hat hat,
            out HotasDirection direction)
        {
            direction = HotasDirection.Up;
            if (hat == null)
            {
                return false;
            }

            bool up = hat.buttonUp.value;
            bool down = hat.buttonDown.value;
            bool left = hat.buttonLeft.value;
            bool right = hat.buttonRight.value;
            bool upLeft = hat.buttonUpLeft.value;
            bool upRight = hat.buttonUpRight.value;
            bool downLeft = hat.buttonDownLeft.value;
            bool downRight = hat.buttonDownRight.value;
            if (!up && !down && !left && !right &&
                !upLeft && !upRight && !downLeft && !downRight)
            {
                return false;
            }

            if ((up && left) || upLeft)
            {
                direction = HotasDirection.UpLeft;
            }
            else if ((up && right) || upRight)
            {
                direction = HotasDirection.UpRight;
            }
            else if ((down && left) || downLeft)
            {
                direction = HotasDirection.DownLeft;
            }
            else if ((down && right) || downRight)
            {
                direction = HotasDirection.DownRight;
            }
            else if (up)
            {
                direction = HotasDirection.Up;
            }
            else if (down)
            {
                direction = HotasDirection.Down;
            }
            else if (left)
            {
                direction = HotasDirection.Left;
            }
            else
            {
                direction = HotasDirection.Right;
            }

            return true;
        }

        private static bool TryGetDpadDirection(
            Controller.DirectionalPad pad,
            out HotasDirection direction)
        {
            direction = HotasDirection.Up;
            if (pad == null)
            {
                return false;
            }

            if (pad.buttonUp.value)
            {
                direction = HotasDirection.Up;
            }
            else if (pad.buttonDown.value)
            {
                direction = HotasDirection.Down;
            }
            else if (pad.buttonLeft.value)
            {
                direction = HotasDirection.Left;
            }
            else if (pad.buttonRight.value)
            {
                direction = HotasDirection.Right;
            }
            else
            {
                return false;
            }

            return true;
        }

        private static bool IsHatDirectionHeld(
            Controller.Hat hat,
            HotasDirection direction)
        {
            if (hat == null)
            {
                return false;
            }

            bool up = hat.buttonUp.value;
            bool down = hat.buttonDown.value;
            bool left = hat.buttonLeft.value;
            bool right = hat.buttonRight.value;
            switch (direction)
            {
                case HotasDirection.Up:
                    return up && !left && !right;
                case HotasDirection.Down:
                    return down && !left && !right;
                case HotasDirection.Left:
                    return left && !up && !down;
                case HotasDirection.Right:
                    return right && !up && !down;
                case HotasDirection.UpLeft:
                    return (up && left) ||
                           hat.buttonUpLeft.value;
                case HotasDirection.UpRight:
                    return (up && right) ||
                           hat.buttonUpRight.value;
                case HotasDirection.DownLeft:
                    return (down && left) ||
                           hat.buttonDownLeft.value;
                case HotasDirection.DownRight:
                    return (down && right) ||
                           hat.buttonDownRight.value;
            }

            return false;
        }

        private static bool IsDpadDirectionHeld(
            Controller.DirectionalPad pad,
            HotasDirection direction)
        {
            if (pad == null)
            {
                return false;
            }

            switch (direction)
            {
                case HotasDirection.Up:
                    return pad.buttonUp.value;
                case HotasDirection.Down:
                    return pad.buttonDown.value;
                case HotasDirection.Left:
                    return pad.buttonLeft.value;
                case HotasDirection.Right:
                    return pad.buttonRight.value;
            }

            return false;
        }

        private static bool TryGetAxis2DDirection(
            Vector2 value,
            out HotasDirection direction)
        {
            direction = HotasDirection.Up;
            bool up = value.y >= AxisOnThreshold;
            bool down = value.y <= -AxisOnThreshold;
            bool left = value.x <= -AxisOnThreshold;
            bool right = value.x >= AxisOnThreshold;
            if (!up && !down && !left && !right)
            {
                return false;
            }

            if (up && left)
            {
                direction = HotasDirection.UpLeft;
            }
            else if (up && right)
            {
                direction = HotasDirection.UpRight;
            }
            else if (down && left)
            {
                direction = HotasDirection.DownLeft;
            }
            else if (down && right)
            {
                direction = HotasDirection.DownRight;
            }
            else if (up)
            {
                direction = HotasDirection.Up;
            }
            else if (down)
            {
                direction = HotasDirection.Down;
            }
            else if (left)
            {
                direction = HotasDirection.Left;
            }
            else
            {
                direction = HotasDirection.Right;
            }

            return true;
        }

        private static bool IsAxis2DDirectionHeld(
            Vector2 value,
            HotasDirection direction,
            float threshold)
        {
            bool up = value.y >= threshold;
            bool down = value.y <= -threshold;
            bool left = value.x <= -threshold;
            bool right = value.x >= threshold;

            switch (direction)
            {
                case HotasDirection.Up:
                    return up && Mathf.Abs(value.x) < threshold;
                case HotasDirection.Down:
                    return down && Mathf.Abs(value.x) < threshold;
                case HotasDirection.Left:
                    return left && Mathf.Abs(value.y) < threshold;
                case HotasDirection.Right:
                    return right && Mathf.Abs(value.y) < threshold;
                case HotasDirection.UpLeft:
                    return up && left;
                case HotasDirection.UpRight:
                    return up && right;
                case HotasDirection.DownLeft:
                    return down && left;
                case HotasDirection.DownRight:
                    return down && right;
            }

            return false;
        }

        private static string FormatBinding(
            Joystick joystick,
            HotasElementKind kind,
            int index,
            HotasDirection direction,
            int sign = 0)
        {
            string guid = joystick != null
                ? joystick.deviceInstanceGuid.ToString()
                : string.Empty;
            string name = joystick != null
                ? (joystick.hardwareName ?? joystick.name ?? string.Empty)
                : string.Empty;
            name = name.Replace("|", "/").Replace(";", ",");
            return string.Concat(
                guid,
                "|",
                name,
                "|",
                ((int)kind).ToString(CultureInfo.InvariantCulture),
                "|",
                index.ToString(CultureInfo.InvariantCulture),
                "|",
                ((int)direction).ToString(CultureInfo.InvariantCulture),
                "|",
                sign.ToString(CultureInfo.InvariantCulture));
        }

        private void SetBinding(HotasAction action, string value)
        {
            ConfigEntry<string> entry = _entries[action];
            entry.Value = value ?? string.Empty;
            _bindingText[action] = entry.Value;
            _bindings[action] = HotasBinding.Parse(entry.Value);
            _held[action] = false;
            _previous[action] = false;
            _config.Save();
            _log?.Invoke(
                "HOTAS " + ActionNames[action] + ": " +
                (string.IsNullOrEmpty(entry.Value) ? "cleared" : Describe(entry.Value)));
        }

        public static string Describe(string serialized)
        {
            HotasBinding binding = HotasBinding.Parse(serialized);
            if (binding == null || binding.Kind == HotasElementKind.None)
            {
                return "Not bound";
            }

            string device = string.IsNullOrEmpty(binding.DeviceName)
                ? "HOTAS"
                : binding.DeviceName;
            switch (binding.Kind)
            {
                case HotasElementKind.Button:
                    return device + " Button " + (binding.Index + 1);
                case HotasElementKind.Hat:
                    return device + " Hat " + (binding.Index + 1) + " " +
                           DirectionName(binding.Direction);
                case HotasElementKind.DirectionalPad:
                    return device + " D-Pad " + (binding.Index + 1) + " " +
                           DirectionName(binding.Direction);
                case HotasElementKind.Axis:
                    return device + " Axis " + (binding.Index + 1) +
                           (binding.Sign >= 0 ? " +" : " -");
                case HotasElementKind.Axis2D:
                    return device + " 2D Axis " + (binding.Index + 1) + " " +
                           DirectionName(binding.Direction);
            }

            return "Not bound";
        }

        private static string DirectionName(HotasDirection direction)
        {
            int index = (int)direction;
            return index >= 0 && index < DirectionNames.Length
                ? DirectionNames[index]
                : "Up";
        }

        private bool WasHeldPreviously(HotasAction action)
        {
            bool value;
            return _previous.TryGetValue(action, out value) && value;
        }
    }

    internal sealed class HotasBinding
    {
        public string DeviceGuid = string.Empty;
        public string DeviceName = string.Empty;
        public HotasElementKind Kind = HotasElementKind.None;
        public int Index;
        public HotasDirection Direction;
        public int Sign;

        public static HotasBinding Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            string[] fields = value.Split('|');
            if (fields.Length < 5)
            {
                return null;
            }

            HotasElementKind kind;
            int kindNumber;
            int index;
            int direction;
            int sign = 0;
            if (!int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out kindNumber) ||
                !Enum.IsDefined(typeof(HotasElementKind), kindNumber) ||
                !int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out index) ||
                !int.TryParse(fields[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out direction))
            {
                return null;
            }

            kind = (HotasElementKind)kindNumber;
            if (kind == HotasElementKind.None)
            {
                return null;
            }

            if (fields.Length >= 6)
            {
                int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out sign);
            }

            return new HotasBinding
            {
                DeviceGuid = fields[0] ?? string.Empty,
                DeviceName = fields[1] ?? string.Empty,
                Kind = kind,
                Index = index,
                Direction = (HotasDirection)direction,
                Sign = sign
            };
        }
    }
}
