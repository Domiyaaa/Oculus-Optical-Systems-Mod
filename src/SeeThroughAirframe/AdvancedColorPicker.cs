using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class AdvancedColorPickerOptions
    {
        public string HostId;
        public bool ShowLabel = true;
        public float LabelWidth = 140f;
        public bool ShowHex = true;
        public bool ShowReset = true;
        public bool ShowUndo = true;
        public bool ShowSwatches = true;
        public bool ShowRecent = true;
        public bool AlwaysOpen;
        public bool Compact;
        public float Width = 280f;
        public float Scale = 1f;
        public GUIStyle LabelStyle;
        public GUIStyle SmallStyle;
        public GUIStyle FieldStyle;
        public GUIStyle PanelStyle;
        public GUIStyle SliderStyle;
        public GUIStyle SliderThumbStyle;
    }

    /// <summary>
    /// A compact, self-contained IMGUI color picker with per-id state.
    /// All visual state and cached textures are managed internally.
    /// </summary>
    internal static class AdvancedColorPicker
    {
        private const string RecentPrefsPrefix = "AdvancedColorPicker.Recent.";
        private const int MaxRecent = 12;
        private const int MaxUndo = 64;
        private const float HsvEpsilon = 0.00001f;

        private static readonly Dictionary<string, PickerState> States =
            new Dictionary<string, PickerState>(StringComparer.Ordinal);

        private static readonly Dictionary<string, string> OpenByHost =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static readonly Dictionary<string, List<Color>> RecentByHost =
            new Dictionary<string, List<Color>>(StringComparer.Ordinal);

        private static readonly Color SwatchBorder = new Color(0f, 0f, 0f, 0.72f);
        private static readonly Color MarkerDark = new Color(0f, 0f, 0f, 0.9f);
        private static readonly Color MarkerLight = new Color(1f, 1f, 1f, 1f);

        private static readonly Color[] FixedSwatches =
        {
            new Color(1f, 1f, 1f, 1f),
            new Color(0.50f, 0.50f, 0.50f, 1f),
            new Color(0f, 0f, 0f, 1f),
            new Color(1f, 0.20f, 0.20f, 1f),
            new Color(1f, 0.55f, 0.10f, 1f),
            new Color(1f, 0.90f, 0.20f, 1f),
            new Color(0.20f, 0.90f, 0.35f, 1f),
            new Color(0.20f, 0.85f, 0.90f, 1f),
            new Color(0.30f, 0.55f, 1f, 1f),
            new Color(0.55f, 0.35f, 1f, 1f),
            new Color(1f, 0.35f, 0.85f, 1f),
            new Color(0f, 0f, 0f, 0f)
        };

        private static Texture2D _hueTexture;
        private static Texture2D _valueTexture;
        private static Texture2D _alphaTexture;
        private static Texture2D _saturationTexture;
        private static Texture2D _checkerTexture;
        private static float _saturationHue = 2f;

        private static GUIStyle _fallbackLabel;
        private static GUIStyle _fallbackSmall;
        private static GUIStyle _fallbackField;
        private static GUIStyle _fallbackPanel;
        private static GUIStyle _fallbackSlider;
        private static GUIStyle _fallbackSliderThumb;
        private static bool _fallbackStylesReady;

        private static int _lastKeyboardFrame = -1;

        public static Color DrawRow(
            string id,
            GUIContent label,
            Color value,
            Color defaultValue,
            bool canReset,
            Action<Color> onChanged,
            Action<Color> onCommitted,
            AdvancedColorPickerOptions options = null)
        {
            EnsureTextures();
            EnsureFallbackStyles();

            string host = GetHostId(options);
            PickerState state = GetState(NormalizeId(id), host);
            PrepareState(state, value, defaultValue, canReset, onChanged, onCommitted);

            bool alwaysOpen = options != null && options.AlwaysOpen;
            Event keyEvent = Event.current;
            bool keyDown = keyEvent != null && keyEvent.type == EventType.KeyDown;
            KeyCode keyCode = keyDown ? keyEvent.keyCode : KeyCode.None;
            bool keyControl = keyDown && keyEvent.control;
            bool rowEnterKeyDown =
                keyDown &&
                (keyCode == KeyCode.Return || keyCode == KeyCode.KeypadEnter);
            bool hexBlurred = RefreshEditingFocus(state);

            if (alwaysOpen && !state.Open)
            {
                OpenState(state, host);
            }

            if (hexBlurred && !state.Open && !SameColor(state.Current, state.Initial))
            {
                CommitCurrent(state, false);
            }

            float scale = GetScale(options);
            float rowHeight = GetRowHeight(options);
            GUIStyle labelStyle = GetLabelStyle(options);
            GUIStyle fieldStyle = GetFieldStyle(options);

            bool toggle = false;
            bool swatchClicked = false;

            GUILayout.BeginHorizontal(GUILayout.Height(rowHeight));

            if (GetShowLabel(options) && label != null)
            {
                GUILayout.Label(
                    label,
                    labelStyle,
                    GUILayout.Width(GetLabelWidth(options) * scale),
                    GUILayout.Height(rowHeight));
            }

            float swatchWidth = Mathf.Max(24f, 30f * scale);
            Rect swatchRect = GUILayoutUtility.GetRect(swatchWidth, rowHeight);
            if (DrawSwatchButton(swatchRect, state.Current, scale))
            {
                swatchClicked = true;
            }

            GUILayout.Space(4f * scale);

            if (GetShowHex(options) && !state.Open)
            {
                GUI.SetNextControlName(state.HexControl);
                string hex = GUILayout.TextField(
                    state.HexBuffer,
                    12,
                    fieldStyle,
                    GUILayout.Width(96f * scale),
                    GUILayout.Height(rowHeight));

                if (!string.Equals(hex, state.HexBuffer, StringComparison.Ordinal))
                {
                    HandleHexText(state, hex);
                }
            }

            GUILayout.FlexibleSpace();

            if (GetShowReset(options) && canReset && !state.Open)
            {
                if (GUILayout.Button(
                        "Reset",
                        GUILayout.Width(52f * scale),
                        GUILayout.Height(rowHeight)))
                {
                    ResetToDefault(state);
                }
            }

            if (!alwaysOpen)
            {
                if (GUILayout.Button(
                        state.Open ? "v" : ">",
                        GUILayout.Width(24f * scale),
                        GUILayout.Height(rowHeight)))
                {
                    toggle = true;
                }
            }

            GUILayout.EndHorizontal();

            if (!state.Open && swatchClicked)
            {
                toggle = true;
            }

            if (!state.Open && !alwaysOpen && GUI.enabled &&
                state.HexEditing && rowEnterKeyDown)
            {
                CommitCurrent(state, false);
                if (Event.current != null)
                {
                    Event.current.Use();
                }
            }

            if (toggle)
            {
                if (state.Open)
                {
                    CommitCurrent(state, true);
                }
                else
                {
                    OpenState(state, host);
                }
            }

            if (state.Open)
            {
                DrawPanelContents(
                    state,
                    options,
                    !alwaysOpen,
                    keyDown,
                    keyCode,
                    keyControl);
            }

            return state.Current;
        }

        public static Color DrawPanel(
            string id,
            Color value,
            Color defaultValue,
            bool canReset,
            Action<Color> onChanged,
            Action<Color> onCommitted,
            AdvancedColorPickerOptions options = null)
        {
            EnsureTextures();
            EnsureFallbackStyles();

            string host = GetHostId(options);
            PickerState state = GetState(NormalizeId(id), host);
            PrepareState(state, value, defaultValue, canReset, onChanged, onCommitted);
            RefreshEditingFocus(state);

            Event keyEvent = Event.current;
            bool keyDown = keyEvent != null && keyEvent.type == EventType.KeyDown;
            KeyCode keyCode = keyDown ? keyEvent.keyCode : KeyCode.None;
            bool keyControl = keyDown && keyEvent.control;

            if (!state.Open)
            {
                OpenState(state, host);
            }

            DrawPanelContents(
                state,
                options,
                false,
                keyDown,
                keyCode,
                keyControl);
            return state.Current;
        }

        public static void CloseHost(string hostId)
        {
            string host = hostId ?? string.Empty;

            foreach (PickerState state in States.Values)
            {
                if (string.Equals(state.HostKey, host, StringComparison.Ordinal))
                {
                    CloseState(state);
                }
            }

            OpenByHost.Remove(host);
        }

        public static void CloseAll()
        {
            foreach (PickerState state in States.Values)
            {
                CloseState(state);
            }

            OpenByHost.Clear();
        }

        public static void Dispose()
        {
            CloseAll();
            States.Clear();
            RecentByHost.Clear();

            DestroyTexture(ref _hueTexture);
            DestroyTexture(ref _valueTexture);
            DestroyTexture(ref _alphaTexture);
            DestroyTexture(ref _saturationTexture);
            DestroyTexture(ref _checkerTexture);

            _saturationHue = 2f;
            _lastKeyboardFrame = -1;
            _fallbackStylesReady = false;
            _fallbackLabel = null;
            _fallbackSmall = null;
            _fallbackField = null;
            _fallbackPanel = null;
            _fallbackSlider = null;
            _fallbackSliderThumb = null;
        }

        private sealed class PickerState
        {
            public string Id;
            public string HostKey;
            public string ControlPrefix;
            public string HexControl;
            public string[] ByteControls;

            public bool Initialized;
            public bool Open;
            public Color Current;
            public Color Initial;
            public Color DefaultValue;
            public bool CanReset;
            public Color LastInput;

            public float Hue;
            public float Saturation;
            public float Brightness;
            public bool HasHsv;

            public string HexBuffer;
            public string[] ByteBuffers;
            public bool HexEditing;
            public bool[] ByteEditing;
            public bool HexUndoPushed;
            public bool[] ByteUndoPushed;

            public string DragControl;
            public bool DragUndoPushed;
            public bool SliderDrag;
            public bool SliderUndoPushed;

            public readonly List<Color> Undo = new List<Color>();
            public readonly List<Color> Redo = new List<Color>();

            public Action<Color> OnChanged;
            public Action<Color> OnCommitted;
        }

        private static PickerState GetState(string id, string host)
        {
            PickerState state;
            if (!States.TryGetValue(id, out state))
            {
                state = new PickerState();
                state.Id = id;
                state.HostKey = host;
                state.ControlPrefix = "AdvancedColorPicker." + id;
                state.HexControl = state.ControlPrefix + ".hex";
                state.ByteControls = new[]
                {
                    state.ControlPrefix + ".r",
                    state.ControlPrefix + ".g",
                    state.ControlPrefix + ".b",
                    state.ControlPrefix + ".a"
                };
                state.ByteBuffers = new[] { "0", "0", "0", "0" };
                state.ByteEditing = new bool[4];
                state.ByteUndoPushed = new bool[4];
                state.HexBuffer = "#00000000";
                States.Add(id, state);
            }
            else if (!string.Equals(state.HostKey, host, StringComparison.Ordinal))
            {
                if (state.Open)
                {
                    CloseState(state);
                }

                state.HostKey = host;
            }

            return state;
        }

        private static void PrepareState(
            PickerState state,
            Color value,
            Color defaultValue,
            bool canReset,
            Action<Color> onChanged,
            Action<Color> onCommitted)
        {
            state.DefaultValue = ClampColor(defaultValue);
            state.CanReset = canReset;
            state.OnChanged = onChanged;
            state.OnCommitted = onCommitted;

            Color incoming = ClampColor(value);
            bool inputChanged = !SameColor(incoming, state.LastInput);

            if (!state.Initialized)
            {
                state.Current = incoming;
                state.Initial = incoming;
                state.LastInput = incoming;
                state.HasHsv = false;
                SyncHsv(state);
                RefreshBuffers(state, true);
                state.Initialized = true;
                return;
            }

            if (IsInteracting(state))
            {
                return;
            }

            state.LastInput = incoming;

            if (inputChanged && !SameColor(incoming, state.Current))
            {
                state.Current = incoming;
                SyncHsv(state);
                RefreshBuffers(state, true);

                if (!state.Open)
                {
                    state.Initial = incoming;
                }
            }
        }

        private static void OpenState(PickerState state, string host)
        {
            if (state.Open && string.Equals(state.HostKey, host, StringComparison.Ordinal))
            {
                OpenByHost[host] = state.Id;
                return;
            }

            string otherId;
            if (OpenByHost.TryGetValue(host, out otherId) &&
                !string.Equals(otherId, state.Id, StringComparison.Ordinal))
            {
                PickerState other;
                if (States.TryGetValue(otherId, out other))
                {
                    CloseState(other);
                }
            }

            if (state.Open)
            {
                string oldOpenId;
                if (OpenByHost.TryGetValue(state.HostKey, out oldOpenId) &&
                    string.Equals(oldOpenId, state.Id, StringComparison.Ordinal))
                {
                    OpenByHost.Remove(state.HostKey);
                }
            }

            state.HostKey = host;
            state.Open = true;
            state.Initial = state.Current;
            state.Undo.Clear();
            state.Redo.Clear();
            ClearEditing(state);
            NormalizeBuffers(state);
            OpenByHost[host] = state.Id;
        }

        private static void CloseState(PickerState state)
        {
            state.Open = false;
            ClearEditing(state);
            NormalizeBuffers(state);

            string openId;
            if (OpenByHost.TryGetValue(state.HostKey, out openId) &&
                string.Equals(openId, state.Id, StringComparison.Ordinal))
            {
                OpenByHost.Remove(state.HostKey);
            }
        }

        private static void ClearEditing(PickerState state)
        {
            state.HexEditing = false;
            state.HexUndoPushed = false;
            for (int i = 0; i < 4; i++)
            {
                state.ByteEditing[i] = false;
                state.ByteUndoPushed[i] = false;
            }

            state.DragControl = null;
            state.DragUndoPushed = false;
            state.SliderDrag = false;
            state.SliderUndoPushed = false;
        }

        private static bool IsInteracting(PickerState state)
        {
            if (!string.IsNullOrEmpty(state.DragControl) || state.SliderDrag)
            {
                return true;
            }

            if (state.HexEditing)
            {
                return true;
            }

            for (int i = 0; i < 4; i++)
            {
                if (state.ByteEditing[i])
                {
                    return true;
                }
            }

            return false;
        }

        private static bool RefreshEditingFocus(PickerState state)
        {
            string focused = GUI.GetNameOfFocusedControl();
            bool hexBlurred = false;

            if (state.HexEditing &&
                !string.Equals(focused, state.HexControl, StringComparison.Ordinal))
            {
                state.HexEditing = false;
                state.HexUndoPushed = false;
                state.HexBuffer = FormatHex(state.Current);
                hexBlurred = true;
            }

            for (int i = 0; i < 4; i++)
            {
                if (state.ByteEditing[i] &&
                    !string.Equals(focused, state.ByteControls[i], StringComparison.Ordinal))
                {
                    state.ByteEditing[i] = false;
                    state.ByteUndoPushed[i] = false;
                    state.ByteBuffers[i] = FormatByte(GetChannel(state.Current, i));
                }
            }

            return hexBlurred;
        }

        private static void NormalizeBuffers(PickerState state)
        {
            state.HexBuffer = FormatHex(state.Current);
            for (int i = 0; i < 4; i++)
            {
                state.ByteBuffers[i] = FormatByte(GetChannel(state.Current, i));
            }
        }

        private static void RefreshBuffers(PickerState state, bool force)
        {
            string focused = GUI.GetNameOfFocusedControl();

            if (force ||
                !state.HexEditing ||
                !string.Equals(focused, state.HexControl, StringComparison.Ordinal))
            {
                state.HexBuffer = FormatHex(state.Current);
            }

            for (int i = 0; i < 4; i++)
            {
                if (force ||
                    !state.ByteEditing[i] ||
                    !string.Equals(focused, state.ByteControls[i], StringComparison.Ordinal))
                {
                    state.ByteBuffers[i] = FormatByte(GetChannel(state.Current, i));
                }
            }
        }

        private static string FormatHex(Color color)
        {
            return "#" + ColorUtility.ToHtmlStringRGBA(color).ToUpperInvariant();
        }

        private static string FormatByte(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 255f)
                .ToString(CultureInfo.InvariantCulture);
        }

        private static bool TryParseHex(string text, float fallbackAlpha, out Color color)
        {
            color = Color.clear;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            string hex = text.Trim();
            if (hex.StartsWith("#", StringComparison.Ordinal))
            {
                hex = hex.Substring(1);
            }
            else if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hex = hex.Substring(2);
            }

            int fallbackA = Mathf.RoundToInt(Mathf.Clamp01(fallbackAlpha) * 255f);
            int r;
            int g;
            int b;
            int a;

            if (hex.Length == 3 || hex.Length == 4)
            {
                int rn;
                int gn;
                int bn;
                int an;
                if (!TryParseHexNibble(hex[0], out rn) ||
                    !TryParseHexNibble(hex[1], out gn) ||
                    !TryParseHexNibble(hex[2], out bn))
                {
                    return false;
                }

                if (hex.Length == 4)
                {
                    if (!TryParseHexNibble(hex[3], out an))
                    {
                        return false;
                    }

                    a = an * 17;
                }
                else
                {
                    a = fallbackA;
                }

                r = rn * 17;
                g = gn * 17;
                b = bn * 17;
            }
            else if (hex.Length == 6 || hex.Length == 8)
            {
                if (!TryParseHexByte(hex, 0, out r) ||
                    !TryParseHexByte(hex, 2, out g) ||
                    !TryParseHexByte(hex, 4, out b))
                {
                    return false;
                }

                if (hex.Length == 8)
                {
                    if (!TryParseHexByte(hex, 6, out a))
                    {
                        return false;
                    }
                }
                else
                {
                    a = fallbackA;
                }
            }
            else
            {
                return false;
            }

            float alpha = (hex.Length == 3 || hex.Length == 6)
                ? Mathf.Clamp01(fallbackAlpha)
                : a / 255f;
            color = new Color(r / 255f, g / 255f, b / 255f, alpha);
            return true;
        }

        private static bool TryParseHexByte(string text, int index, out int value)
        {
            int high;
            int low;
            if (!TryParseHexNibble(text[index], out high) ||
                !TryParseHexNibble(text[index + 1], out low))
            {
                value = 0;
                return false;
            }

            value = (high << 4) | low;
            return true;
        }

        private static bool TryParseHexNibble(char character, out int value)
        {
            if (character >= '0' && character <= '9')
            {
                value = character - '0';
                return true;
            }

            if (character >= 'a' && character <= 'f')
            {
                value = character - 'a' + 10;
                return true;
            }

            if (character >= 'A' && character <= 'F')
            {
                value = character - 'A' + 10;
                return true;
            }

            value = 0;
            return false;
        }

        private static void HandleHexText(PickerState state, string text)
        {
            state.HexBuffer = text;
            state.HexEditing = true;

            Color parsed;
            if (!TryParseHex(text, state.Current.a, out parsed))
            {
                return;
            }

            if (SameColor(parsed, state.Current))
            {
                return;
            }

            if (!state.HexUndoPushed)
            {
                PushUndo(state);
                state.HexUndoPushed = true;
            }

            ApplyColor(state, parsed, false, true);
        }

        private static void HandleByteText(PickerState state, int index, string text)
        {
            state.ByteBuffers[index] = text;
            state.ByteEditing[index] = true;

            int parsed;
            if (!int.TryParse(
                    text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out parsed))
            {
                return;
            }

            parsed = Mathf.Clamp(parsed, 0, 255);
            float next = parsed / 255f;
            if (Mathf.Abs(GetChannel(state.Current, index) - next) <= HsvEpsilon)
            {
                return;
            }

            if (!state.ByteUndoPushed[index])
            {
                PushUndo(state);
                state.ByteUndoPushed[index] = true;
            }

            SetChannel(state, index, next);
        }

        private static void ApplyColor(
            PickerState state,
            Color color,
            bool pushUndo,
            bool notify,
            bool keepHsv = false)
        {
            color = ClampColor(color);
            if (SameColor(color, state.Current))
            {
                return;
            }

            if (pushUndo)
            {
                PushUndo(state);
            }

            state.Current = color;

            if (!keepHsv)
            {
                SyncHsv(state);
            }

            RefreshBuffers(state, false);

            if (notify && state.OnChanged != null)
            {
                state.OnChanged(color);
            }
        }

        private static void PushUndo(PickerState state)
        {
            if (state.Undo.Count > 0 &&
                SameColor(state.Undo[state.Undo.Count - 1], state.Current))
            {
                state.Redo.Clear();
                return;
            }

            state.Undo.Add(state.Current);
            if (state.Undo.Count > MaxUndo)
            {
                state.Undo.RemoveAt(0);
            }

            state.Redo.Clear();
        }

        private static void Undo(PickerState state)
        {
            if (state.Undo.Count == 0)
            {
                return;
            }

            Color previous = state.Undo[state.Undo.Count - 1];
            state.Undo.RemoveAt(state.Undo.Count - 1);
            state.Redo.Add(state.Current);
            if (state.Redo.Count > MaxUndo)
            {
                state.Redo.RemoveAt(0);
            }

            ClearEditing(state);
            ApplyColor(state, previous, false, true);
            NormalizeBuffers(state);
        }

        private static void Redo(PickerState state)
        {
            if (state.Redo.Count == 0)
            {
                return;
            }

            Color next = state.Redo[state.Redo.Count - 1];
            state.Redo.RemoveAt(state.Redo.Count - 1);
            state.Undo.Add(state.Current);
            if (state.Undo.Count > MaxUndo)
            {
                state.Undo.RemoveAt(0);
            }

            ClearEditing(state);
            ApplyColor(state, next, false, true);
            NormalizeBuffers(state);
        }

        private static void CommitCurrent(PickerState state, bool close)
        {
            ClearEditing(state);
            NormalizeBuffers(state);
            state.Initial = state.Current;
            AddRecent(state.HostKey, state.Current);

            if (state.OnCommitted != null)
            {
                state.OnCommitted(state.Current);
            }

            if (close)
            {
                CloseState(state);
            }
        }

        private static void Revert(PickerState state)
        {
            ClearEditing(state);

            if (!SameColor(state.Current, state.Initial))
            {
                ApplyColor(state, state.Initial, true, true);
            }

            NormalizeBuffers(state);
            state.Initial = state.Current;

            if (state.OnCommitted != null)
            {
                state.OnCommitted(state.Current);
            }
        }

        private static void ResetToDefault(PickerState state)
        {
            if (!state.CanReset)
            {
                return;
            }

            ApplyColor(state, state.DefaultValue, true, true);
            CommitCurrent(state, false);
        }

        private static void SyncHsv(PickerState state)
        {
            float hue;
            float saturation;
            float brightness;
            Color.RGBToHSV(state.Current, out hue, out saturation, out brightness);

            if (!state.HasHsv)
            {
                state.Hue = hue;
                state.HasHsv = true;
            }
            else if (saturation > HsvEpsilon && brightness > HsvEpsilon)
            {
                state.Hue = hue;
            }

            if (brightness <= HsvEpsilon)
            {
                state.Brightness = 0f;
            }
            else
            {
                state.Saturation = saturation;
                state.Brightness = brightness;
            }
        }

        private static Color HsvColor(PickerState state, float alpha)
        {
            Color color = Color.HSVToRGB(
                Mathf.Clamp01(state.Hue),
                Mathf.Clamp01(state.Saturation),
                Mathf.Clamp01(state.Brightness));
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        private static Color ClampColor(Color color)
        {
            return new Color(
                Mathf.Clamp01(color.r),
                Mathf.Clamp01(color.g),
                Mathf.Clamp01(color.b),
                Mathf.Clamp01(color.a));
        }

        private static bool SameColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) <= HsvEpsilon &&
                   Mathf.Abs(a.g - b.g) <= HsvEpsilon &&
                   Mathf.Abs(a.b - b.b) <= HsvEpsilon &&
                   Mathf.Abs(a.a - b.a) <= HsvEpsilon;
        }

        private static Color Quantize(Color color)
        {
            Color32 packed = color;
            return new Color(
                packed.r / 255f,
                packed.g / 255f,
                packed.b / 255f,
                packed.a / 255f);
        }

        private static bool SameQuantized(Color a, Color b)
        {
            Color32 packedA = a;
            Color32 packedB = b;
            return packedA.r == packedB.r &&
                   packedA.g == packedB.g &&
                   packedA.b == packedB.b &&
                   packedA.a == packedB.a;
        }

        private static void DrawPanelContents(
            PickerState state,
            AdvancedColorPickerOptions options,
            bool allowClose,
            bool keyDown,
            KeyCode keyCode,
            bool control)
        {
            float scale = GetScale(options);
            bool compact = options != null && options.Compact;
            float rowHeight = GetRowHeight(options);
            float panelWidth = GetPanelWidth(options);
            float innerWidth;

            GUIStyle panelStyle = GetPanelStyle(options);
            GUIStyle smallStyle = GetSmallStyle(options);
            GUIStyle fieldStyle = GetFieldStyle(options);
            GUIStyle sliderStyle = GetSliderStyle(options);
            GUIStyle sliderThumb = GetSliderThumbStyle(options);

            innerWidth = Mathf.Max(
                80f,
                panelWidth - panelStyle.padding.left - panelStyle.padding.right);

            GUILayout.BeginVertical(panelStyle, GUILayout.Width(panelWidth));
            GUILayout.Space(2f * scale);

            float stripWidth = Mathf.Max(10f, 13f * scale);
            float stripGap = Mathf.Max(2f, 5f * scale);
            float maxSquare = (compact ? 150f : 200f) * scale;
            float squareSize = Mathf.Min(
                maxSquare,
                innerWidth - stripWidth * 2f - stripGap * 2f);
            squareSize = Mathf.Max(48f, squareSize);

            Rect area = GUILayoutUtility.GetRect(innerWidth, squareSize);
            Rect svRect = new Rect(area.x, area.y, squareSize, squareSize);
            Rect hueRect = new Rect(
                svRect.xMax + stripGap,
                area.y,
                stripWidth,
                squareSize);
            Rect alphaRect = new Rect(
                hueRect.xMax + stripGap,
                area.y,
                stripWidth,
                squareSize);

            DrawSvSquare(state, svRect, scale);
            DrawHueStrip(state, hueRect, scale);
            DrawAlphaStrip(state, alphaRect, scale);

            GUILayout.Space(5f * scale);

            DrawChannelRow(state, 0, "R", rowHeight, scale, smallStyle, fieldStyle,
                sliderStyle, sliderThumb);
            DrawChannelRow(state, 1, "G", rowHeight, scale, smallStyle, fieldStyle,
                sliderStyle, sliderThumb);
            DrawChannelRow(state, 2, "B", rowHeight, scale, smallStyle, fieldStyle,
                sliderStyle, sliderThumb);
            DrawChannelRow(state, 3, "A", rowHeight, scale, smallStyle, fieldStyle,
                sliderStyle, sliderThumb);

            GUILayout.Space(3f * scale);

            if (GetShowHex(options))
            {
                GUILayout.BeginHorizontal(GUILayout.Height(rowHeight));
                GUILayout.Label(
                    "Hex",
                    smallStyle,
                    GUILayout.Width(30f * scale),
                    GUILayout.Height(rowHeight));

                GUI.SetNextControlName(state.HexControl);
                string hex = GUILayout.TextField(
                    state.HexBuffer,
                    12,
                    fieldStyle,
                    GUILayout.Width(108f * scale),
                    GUILayout.Height(rowHeight));

                if (!string.Equals(hex, state.HexBuffer, StringComparison.Ordinal))
                {
                    HandleHexText(state, hex);
                }

                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.Space(3f * scale);
            }

            DrawActionRow(state, options, innerWidth, rowHeight, scale, allowClose);

            if (GetShowSwatches(options))
            {
                GUILayout.Space(4f * scale);
                GUILayout.Label("Swatches", smallStyle);
                DrawSwatchGrid(
                    state,
                    FixedSwatches,
                    innerWidth,
                    (compact ? 14f : 16f) * scale,
                    3f * scale);
            }

            if (GetShowRecent(options))
            {
                List<Color> recent = GetRecent(state.HostKey);
                if (recent.Count > 0)
                {
                    GUILayout.Space(3f * scale);
                    GUILayout.Label("Recent", smallStyle);
                    DrawSwatchGrid(
                        state,
                        recent,
                        innerWidth,
                        (compact ? 14f : 16f) * scale,
                        3f * scale);
                }
            }

            GUILayout.EndVertical();

            ProcessKeyboard(state, allowClose, keyDown, keyCode, control);
        }

        private static void DrawActionRow(
            PickerState state,
            AdvancedColorPickerOptions options,
            float width,
            float rowHeight,
            float scale,
            bool allowClose)
        {
            bool showUndo = GetShowUndo(options);
            bool showReset = GetShowReset(options) && state.CanReset;
            int count = (showUndo ? 2 : 0) + 2 + (showReset ? 1 : 0);
            float gap = 4f * scale;
            float buttonWidth = Mathf.Max(28f, (width - gap * (count - 1)) / count);
            bool oldEnabled = GUI.enabled;

            GUILayout.BeginHorizontal();

            if (showUndo)
            {
                GUI.enabled = oldEnabled && state.Undo.Count > 0;
                if (GUILayout.Button(
                        "Undo",
                        GUILayout.Width(buttonWidth),
                        GUILayout.Height(rowHeight)))
                {
                    Undo(state);
                }

                GUILayout.Space(gap);

                GUI.enabled = oldEnabled && state.Redo.Count > 0;
                if (GUILayout.Button(
                        "Redo",
                        GUILayout.Width(buttonWidth),
                        GUILayout.Height(rowHeight)))
                {
                    Redo(state);
                }

                GUILayout.Space(gap);
            }

            GUI.enabled = oldEnabled;
            if (GUILayout.Button(
                    "Revert",
                    GUILayout.Width(buttonWidth),
                    GUILayout.Height(rowHeight)))
            {
                Revert(state);
            }

            GUILayout.Space(gap);

            if (showReset)
            {
                if (GUILayout.Button(
                        "Reset",
                        GUILayout.Width(buttonWidth),
                        GUILayout.Height(rowHeight)))
                {
                    ResetToDefault(state);
                }

                GUILayout.Space(gap);
            }

            if (GUILayout.Button(
                    "Done",
                    GUILayout.Width(buttonWidth),
                    GUILayout.Height(rowHeight)))
            {
                CommitCurrent(state, allowClose);
            }

            GUI.enabled = oldEnabled;
            GUILayout.EndHorizontal();
        }

        private static void DrawChannelRow(
            PickerState state,
            int index,
            string label,
            float rowHeight,
            float scale,
            GUIStyle smallStyle,
            GUIStyle fieldStyle,
            GUIStyle sliderStyle,
            GUIStyle sliderThumb)
        {
            float current = GetChannel(state.Current, index);

            GUILayout.BeginHorizontal(GUILayout.Height(rowHeight));
            GUILayout.Label(
                label,
                smallStyle,
                GUILayout.Width(14f * scale),
                GUILayout.Height(rowHeight));

            GUI.SetNextControlName(state.ByteControls[index]);
            string text = GUILayout.TextField(
                state.ByteBuffers[index],
                3,
                fieldStyle,
                GUILayout.Width(38f * scale),
                GUILayout.Height(rowHeight));

            if (!string.Equals(text, state.ByteBuffers[index], StringComparison.Ordinal))
            {
                HandleByteText(state, index, text);
            }

            Rect sliderRect = GUILayoutUtility.GetRect(
                1f,
                1f,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(rowHeight));

            Event currentEvent = Event.current;
            EventType eventType = currentEvent != null
                ? currentEvent.type
                : EventType.Ignore;

            if (currentEvent != null &&
                eventType == EventType.MouseDown &&
                currentEvent.button == 0 &&
                sliderRect.Contains(currentEvent.mousePosition))
            {
                state.SliderDrag = true;
                state.SliderUndoPushed = false;
            }

            float next = GUI.HorizontalSlider(
                sliderRect,
                current,
                0f,
                1f,
                sliderStyle,
                sliderThumb);

            if (Mathf.Abs(next - current) > HsvEpsilon)
            {
                bool needPush = !state.SliderDrag || !state.SliderUndoPushed;
                if (needPush)
                {
                    PushUndo(state);
                    if (state.SliderDrag)
                    {
                        state.SliderUndoPushed = true;
                    }
                }

                SetChannel(state, index, next);
            }

            if (eventType == EventType.MouseUp && state.SliderDrag)
            {
                state.SliderDrag = false;
                state.SliderUndoPushed = false;
            }

            GUILayout.EndHorizontal();
        }

        private static void DrawSvSquare(PickerState state, Rect rect, float scale)
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                EnsureSaturationRamp(state.Hue);
                GUI.DrawTexture(
                    rect,
                    _saturationTexture,
                    ScaleMode.StretchToFill,
                    false);
                GUI.DrawTexture(
                    rect,
                    _valueTexture,
                    ScaleMode.StretchToFill,
                    true);
                DrawBorder(rect, SwatchBorder, scale);
                DrawMarker(
                    rect,
                    rect.x + state.Saturation * rect.width,
                    rect.y + (1f - state.Brightness) * rect.height,
                    scale);
            }

            if (!GUI.enabled)
            {
                return;
            }

            Event currentEvent = Event.current;
            if (currentEvent == null)
            {
                return;
            }

            bool updating = false;
            if (currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                rect.Contains(currentEvent.mousePosition))
            {
                state.DragControl = "sv";
                state.DragUndoPushed = false;
                updating = true;
            }
            else if (currentEvent.type == EventType.MouseDrag &&
                     currentEvent.button == 0 &&
                     string.Equals(state.DragControl, "sv", StringComparison.Ordinal))
            {
                updating = true;
            }

            if (updating)
            {
                state.Saturation = Mathf.Clamp01(
                    (currentEvent.mousePosition.x - rect.x) / rect.width);
                state.Brightness = Mathf.Clamp01(
                    1f - (currentEvent.mousePosition.y - rect.y) / rect.height);

                Color next = HsvColor(state, state.Current.a);
                if (!SameColor(next, state.Current))
                {
                    if (!state.DragUndoPushed)
                    {
                        PushUndo(state);
                        state.DragUndoPushed = true;
                    }

                    ApplyColor(state, next, false, true, true);
                }

                currentEvent.Use();
            }

            if (currentEvent.type == EventType.MouseUp &&
                string.Equals(state.DragControl, "sv", StringComparison.Ordinal))
            {
                state.DragControl = null;
                state.DragUndoPushed = false;
                currentEvent.Use();
            }
        }

        private static void DrawHueStrip(PickerState state, Rect rect, float scale)
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                GUI.DrawTexture(
                    rect,
                    _hueTexture,
                    ScaleMode.StretchToFill,
                    false);
                DrawBorder(rect, SwatchBorder, scale);
                DrawMarker(
                    rect,
                    rect.center.x,
                    rect.y + state.Hue * rect.height,
                    scale);
            }

            if (!GUI.enabled)
            {
                return;
            }

            Event currentEvent = Event.current;
            if (currentEvent == null)
            {
                return;
            }

            bool updating = false;
            if (currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                rect.Contains(currentEvent.mousePosition))
            {
                state.DragControl = "hue";
                state.DragUndoPushed = false;
                updating = true;
            }
            else if (currentEvent.type == EventType.MouseDrag &&
                     currentEvent.button == 0 &&
                     string.Equals(state.DragControl, "hue", StringComparison.Ordinal))
            {
                updating = true;
            }

            if (updating)
            {
                state.Hue = Mathf.Clamp01(
                    (currentEvent.mousePosition.y - rect.y) / rect.height);

                if (state.Saturation > HsvEpsilon && state.Brightness > HsvEpsilon)
                {
                    Color next = HsvColor(state, state.Current.a);
                    if (!SameColor(next, state.Current))
                    {
                        if (!state.DragUndoPushed)
                        {
                            PushUndo(state);
                            state.DragUndoPushed = true;
                        }

                        ApplyColor(state, next, false, true, true);
                    }
                }

                currentEvent.Use();
            }

            if (currentEvent.type == EventType.MouseUp &&
                string.Equals(state.DragControl, "hue", StringComparison.Ordinal))
            {
                state.DragControl = null;
                state.DragUndoPushed = false;
                currentEvent.Use();
            }
        }

        private static void DrawAlphaStrip(PickerState state, Rect rect, float scale)
        {
            Color color = state.Current;

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                DrawChecker(rect, scale);

                Color oldColor = GUI.color;
                GUI.color = new Color(color.r, color.g, color.b, 1f);
                GUI.DrawTexture(
                    rect,
                    _alphaTexture,
                    ScaleMode.StretchToFill,
                    true);
                GUI.color = oldColor;

                DrawBorder(rect, SwatchBorder, scale);
                DrawMarker(
                    rect,
                    rect.center.x,
                    rect.y + color.a * rect.height,
                    scale);
            }

            if (!GUI.enabled)
            {
                return;
            }

            Event currentEvent = Event.current;
            if (currentEvent == null)
            {
                return;
            }

            bool updating = false;
            if (currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                rect.Contains(currentEvent.mousePosition))
            {
                state.DragControl = "alpha";
                state.DragUndoPushed = false;
                updating = true;
            }
            else if (currentEvent.type == EventType.MouseDrag &&
                     currentEvent.button == 0 &&
                     string.Equals(state.DragControl, "alpha", StringComparison.Ordinal))
            {
                updating = true;
            }

            if (updating)
            {
                Color next = state.Current;
                next.a = Mathf.Clamp01(
                    (currentEvent.mousePosition.y - rect.y) / rect.height);

                if (!SameColor(next, state.Current))
                {
                    if (!state.DragUndoPushed)
                    {
                        PushUndo(state);
                        state.DragUndoPushed = true;
                    }

                    ApplyColor(state, next, false, true, true);
                }

                currentEvent.Use();
            }

            if (currentEvent.type == EventType.MouseUp &&
                string.Equals(state.DragControl, "alpha", StringComparison.Ordinal))
            {
                state.DragControl = null;
                state.DragUndoPushed = false;
                currentEvent.Use();
            }
        }

        private static void DrawSwatchGrid(
            PickerState state,
            IList<Color> colors,
            float width,
            float swatchSize,
            float gap)
        {
            if (colors == null || colors.Count == 0)
            {
                return;
            }

            int columns = Mathf.Max(
                1,
                Mathf.FloorToInt((width + gap) / (swatchSize + gap)));
            if (columns > colors.Count)
            {
                columns = colors.Count;
            }

            int rows = (colors.Count + columns - 1) / columns;
            float gridHeight = rows * swatchSize + (rows - 1) * gap;
            Rect grid = GUILayoutUtility.GetRect(width, gridHeight);

            bool hasClickedColor = false;
            Color clickedColor = Color.clear;

            for (int i = 0; i < colors.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                Rect swatchRect = new Rect(
                    grid.x + column * (swatchSize + gap),
                    grid.y + row * (swatchSize + gap),
                    swatchSize,
                    swatchSize);

                if (DrawSwatchButton(swatchRect, colors[i], 1f))
                {
                    clickedColor = colors[i];
                    hasClickedColor = true;
                }
            }

            if (hasClickedColor)
            {
                ApplyColor(state, clickedColor, true, true);
                CommitCurrent(state, false);
            }
        }

        private static bool DrawSwatchButton(Rect rect, Color color, float scale)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                DrawChecker(rect, scale);

                Color oldColor = GUI.color;
                GUI.color = color;
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = oldColor;

                DrawBorder(rect, SwatchBorder, scale);
            }

            return clicked;
        }

        private static void DrawChecker(Rect rect, float scale)
        {
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            Color oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, oldColor.a);
            float tile = Mathf.Max(4f, 12f * scale);
            GUI.DrawTextureWithTexCoords(
                rect,
                _checkerTexture,
                new Rect(0f, 0f, rect.width / tile, rect.height / tile));
            GUI.color = oldColor;
        }

        private static void DrawBorder(Rect rect, Color color, float scale)
        {
            float thickness = Mathf.Max(1f, scale);
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolidRect(
                new Rect(rect.x, rect.yMax - thickness, rect.width, thickness),
                color);
            DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolidRect(
                new Rect(rect.xMax - thickness, rect.y, thickness, rect.height),
                color);
        }

        private static void DrawMarker(Rect rect, float x, float y, float scale)
        {
            float size = Mathf.Max(7f, 8f * scale);
            Rect outer = new Rect(
                x - size * 0.5f,
                y - size * 0.5f,
                size,
                size);
            DrawSolidRect(outer, MarkerDark);

            float inset = Mathf.Max(1f, scale);
            Rect inner = new Rect(
                outer.x + inset,
                outer.y + inset,
                outer.width - inset * 2f,
                outer.height - inset * 2f);
            DrawSolidRect(inner, MarkerLight);
        }

        private static void DrawSolidRect(Rect rect, Color color)
        {
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            Color oldColor = GUI.color;
            GUI.color = new Color(
                color.r,
                color.g,
                color.b,
                color.a * oldColor.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = oldColor;
        }

        private static void ProcessKeyboard(
            PickerState state,
            bool allowClose,
            bool keyDown,
            KeyCode keyCode,
            bool control)
        {
            if (!state.Open || !keyDown || !GUI.enabled)
            {
                return;
            }

            if (keyCode == KeyCode.Escape)
            {
                if (_lastKeyboardFrame == Time.frameCount)
                {
                    return;
                }

                _lastKeyboardFrame = Time.frameCount;
                Revert(state);
                if (allowClose)
                {
                    CloseState(state);
                }

                ConsumeKeyEvent();
                return;
            }

            if (keyCode == KeyCode.Return || keyCode == KeyCode.KeypadEnter)
            {
                if (_lastKeyboardFrame == Time.frameCount)
                {
                    return;
                }

                _lastKeyboardFrame = Time.frameCount;
                CommitCurrent(state, false);
                ConsumeKeyEvent();
                return;
            }

            if (control && keyCode == KeyCode.Z)
            {
                if (_lastKeyboardFrame == Time.frameCount)
                {
                    return;
                }

                _lastKeyboardFrame = Time.frameCount;
                Undo(state);
                ConsumeKeyEvent();
                return;
            }

            if (control && keyCode == KeyCode.Y)
            {
                if (_lastKeyboardFrame == Time.frameCount)
                {
                    return;
                }

                _lastKeyboardFrame = Time.frameCount;
                Redo(state);
                ConsumeKeyEvent();
            }
        }

        private static void ConsumeKeyEvent()
        {
            if (Event.current != null)
            {
                Event.current.Use();
            }
        }

        private static float GetChannel(Color color, int index)
        {
            switch (index)
            {
                case 0:
                    return color.r;
                case 1:
                    return color.g;
                case 2:
                    return color.b;
                default:
                    return color.a;
            }
        }

        private static void SetChannel(PickerState state, int index, float value)
        {
            Color color = state.Current;
            value = Mathf.Clamp01(value);

            switch (index)
            {
                case 0:
                    color.r = value;
                    break;
                case 1:
                    color.g = value;
                    break;
                case 2:
                    color.b = value;
                    break;
                default:
                    color.a = value;
                    break;
            }

            ApplyColor(state, color, false, true);
        }

        private static string RecentKey(string host)
        {
            return RecentPrefsPrefix + (host ?? string.Empty);
        }

        private static List<Color> GetRecent(string host)
        {
            string key = host ?? string.Empty;
            List<Color> recent;
            if (RecentByHost.TryGetValue(key, out recent))
            {
                return recent;
            }

            recent = new List<Color>();
            string raw = PlayerPrefs.GetString(RecentKey(key), string.Empty);
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split(
                    new[] { ',' },
                    StringSplitOptions.RemoveEmptyEntries);

                for (int i = 0; i < parts.Length && recent.Count < MaxRecent; i++)
                {
                    Color color;
                    if (TryParseHex(parts[i], 1f, out color))
                    {
                        color = Quantize(color);
                        if (!ContainsQuantized(recent, color))
                        {
                            recent.Add(color);
                        }
                    }
                }
            }

            RecentByHost[key] = recent;
            return recent;
        }

        private static void AddRecent(string host, Color color)
        {
            List<Color> recent = GetRecent(host);
            Color quantized = Quantize(color);

            for (int i = recent.Count - 1; i >= 0; i--)
            {
                if (SameQuantized(recent[i], quantized))
                {
                    recent.RemoveAt(i);
                }
            }

            recent.Insert(0, quantized);
            if (recent.Count > MaxRecent)
            {
                recent.RemoveRange(MaxRecent, recent.Count - MaxRecent);
            }

            SaveRecent(host, recent);
        }

        private static bool ContainsQuantized(List<Color> colors, Color color)
        {
            for (int i = 0; i < colors.Count; i++)
            {
                if (SameQuantized(colors[i], color))
                {
                    return true;
                }
            }

            return false;
        }

        private static void SaveRecent(string host, List<Color> recent)
        {
            string[] parts = new string[recent.Count];
            for (int i = 0; i < recent.Count; i++)
            {
                parts[i] = ColorUtility.ToHtmlStringRGBA(recent[i]);
            }

            PlayerPrefs.SetString(RecentKey(host), string.Join(",", parts));
            PlayerPrefs.Save();
        }

        private static void EnsureTextures()
        {
            if (_hueTexture == null)
            {
                _hueTexture = CreateTexture(1, 256, "AdvancedColorPicker.Hue");
                Color[] pixels = new Color[256];
                for (int y = 0; y < 256; y++)
                {
                    // SetPixel row zero is the bottom row. Keep red at the top.
                    float hue = 1f - y / 255f;
                    pixels[y] = Color.HSVToRGB(hue, 1f, 1f);
                    pixels[y].a = 1f;
                }

                _hueTexture.SetPixels(pixels);
                _hueTexture.Apply(false, false);
            }

            if (_valueTexture == null)
            {
                _valueTexture = CreateTexture(1, 256, "AdvancedColorPicker.Value");
                Color[] pixels = new Color[256];
                for (int y = 0; y < 256; y++)
                {
                    float alpha = 1f - y / 255f;
                    pixels[y] = new Color(0f, 0f, 0f, alpha);
                }

                _valueTexture.SetPixels(pixels);
                _valueTexture.Apply(false, false);
            }

            if (_alphaTexture == null)
            {
                _alphaTexture = CreateTexture(1, 256, "AdvancedColorPicker.Alpha");
                Color[] pixels = new Color[256];
                for (int y = 0; y < 256; y++)
                {
                    float alpha = 1f - y / 255f;
                    pixels[y] = new Color(1f, 1f, 1f, alpha);
                }

                _alphaTexture.SetPixels(pixels);
                _alphaTexture.Apply(false, false);
            }

            if (_saturationTexture == null)
            {
                _saturationTexture = CreateTexture(
                    256,
                    1,
                    "AdvancedColorPicker.Saturation");
                _saturationHue = 2f;
            }

            if (_checkerTexture == null)
            {
                _checkerTexture = CreateTexture(16, 16, "AdvancedColorPicker.Checker");
                _checkerTexture.filterMode = FilterMode.Point;
                _checkerTexture.wrapMode = TextureWrapMode.Repeat;

                Color light = new Color(0.42f, 0.42f, 0.42f, 1f);
                Color dark = new Color(0.24f, 0.24f, 0.24f, 1f);
                Color[] pixels = new Color[16 * 16];
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        bool isLight = ((x / 8) + (y / 8)) % 2 == 0;
                        pixels[y * 16 + x] = isLight ? light : dark;
                    }
                }

                _checkerTexture.SetPixels(pixels);
                _checkerTexture.Apply(false, false);
            }
        }

        private static void EnsureSaturationRamp(float hue)
        {
            if (_saturationTexture == null)
            {
                EnsureTextures();
            }

            if (Mathf.Abs(_saturationHue - hue) <= 0.0001f)
            {
                return;
            }

            Color[] pixels = new Color[256];
            for (int x = 0; x < 256; x++)
            {
                pixels[x] = Color.HSVToRGB(hue, x / 255f, 1f);
                pixels[x].a = 1f;
            }

            _saturationTexture.SetPixels(pixels);
            _saturationTexture.Apply(false, false);
            _saturationHue = hue;
        }

        private static Texture2D CreateTexture(int width, int height, string name)
        {
            Texture2D texture = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false);
            texture.name = name;
            texture.hideFlags = HideFlags.DontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 0;
            return texture;
        }

        private static void DestroyTexture(ref Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            texture = null;
        }

        private static void EnsureFallbackStyles()
        {
            if (_fallbackStylesReady)
            {
                return;
            }

            GUISkin skin = GUI.skin;
            GUIStyle baseLabel = skin != null ? skin.label : null;
            GUIStyle baseField = skin != null ? skin.textField : null;
            GUIStyle baseBox = skin != null ? skin.box : null;
            GUIStyle baseSlider = skin != null ? skin.horizontalSlider : null;
            GUIStyle baseThumb = skin != null ? skin.horizontalSliderThumb : null;

            _fallbackLabel = baseLabel != null ? new GUIStyle(baseLabel) : new GUIStyle();
            _fallbackLabel.alignment = TextAnchor.MiddleLeft;
            _fallbackLabel.wordWrap = false;
            _fallbackLabel.richText = false;
            _fallbackLabel.clipping = TextClipping.Clip;

            _fallbackSmall = new GUIStyle(_fallbackLabel);
            _fallbackSmall.fontSize = Mathf.Max(8, _fallbackLabel.fontSize - 1);
            _fallbackSmall.alignment = TextAnchor.MiddleLeft;

            _fallbackField = baseField != null ? new GUIStyle(baseField) : new GUIStyle();
            _fallbackField.alignment = TextAnchor.MiddleLeft;

            _fallbackPanel = baseBox != null ? new GUIStyle(baseBox) : new GUIStyle();
            _fallbackPanel.padding = new RectOffset(6, 6, 5, 5);
            _fallbackPanel.margin = new RectOffset(0, 0, 0, 0);

            _fallbackSlider = baseSlider != null
                ? new GUIStyle(baseSlider)
                : new GUIStyle();
            _fallbackSliderThumb = baseThumb != null
                ? new GUIStyle(baseThumb)
                : new GUIStyle();

            _fallbackStylesReady = true;
        }

        private static bool GetShowLabel(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowLabel;
        }

        private static float GetLabelWidth(AdvancedColorPickerOptions options)
        {
            if (options == null || options.LabelWidth <= 0f)
            {
                return 140f;
            }

            return options.LabelWidth;
        }

        private static bool GetShowHex(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowHex;
        }

        private static bool GetShowReset(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowReset;
        }

        private static bool GetShowUndo(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowUndo;
        }

        private static bool GetShowSwatches(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowSwatches;
        }

        private static bool GetShowRecent(AdvancedColorPickerOptions options)
        {
            return options == null || options.ShowRecent;
        }

        private static float GetScale(AdvancedColorPickerOptions options)
        {
            if (options == null || options.Scale <= 0f)
            {
                return 1f;
            }

            return options.Scale;
        }

        private static float GetPanelWidth(AdvancedColorPickerOptions options)
        {
            float width = options != null && options.Width > 0f
                ? options.Width
                : 280f;
            return Mathf.Max(120f, width * GetScale(options));
        }

        private static float GetRowHeight(AdvancedColorPickerOptions options)
        {
            bool compact = options != null && options.Compact;
            return Mathf.Max(18f, (compact ? 20f : 24f) * GetScale(options));
        }

        private static GUIStyle GetLabelStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.LabelStyle != null
                ? options.LabelStyle
                : _fallbackLabel;
        }

        private static GUIStyle GetSmallStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.SmallStyle != null
                ? options.SmallStyle
                : _fallbackSmall;
        }

        private static GUIStyle GetFieldStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.FieldStyle != null
                ? options.FieldStyle
                : _fallbackField;
        }

        private static GUIStyle GetPanelStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.PanelStyle != null
                ? options.PanelStyle
                : _fallbackPanel;
        }

        private static GUIStyle GetSliderStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.SliderStyle != null
                ? options.SliderStyle
                : _fallbackSlider;
        }

        private static GUIStyle GetSliderThumbStyle(AdvancedColorPickerOptions options)
        {
            return options != null && options.SliderThumbStyle != null
                ? options.SliderThumbStyle
                : _fallbackSliderThumb;
        }

        private static string GetHostId(AdvancedColorPickerOptions options)
        {
            return options != null && options.HostId != null
                ? options.HostId
                : string.Empty;
        }

        private static string NormalizeId(string id)
        {
            return string.IsNullOrEmpty(id) ? "default" : id;
        }
    }
}
