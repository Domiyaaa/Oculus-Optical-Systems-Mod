using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class OwnAircraftIsolation
    {
        public const int PanelLayer = 27;
        public const int CockpitExternalLayer = 29;
        public const int FeedLayer = 30;
        public const int WorldOnlyLayer = 31;

        private sealed class HiddenRenderer
        {
            public Renderer Renderer;
            public bool Enabled;
            public Transform Root;
        }

        private sealed class FeedHiddenRenderer
        {
            public Renderer Renderer;
            public bool Enabled;
            public bool Interior;
        }

        private static readonly int[] ProtectedLayers =
        {
            3, 5, 7, 8, 9, 12, 13, 17
        };

        private static readonly string[] WeaponNameTerms =
        {
            "weapon", "missile", "bomb", "rocket", "pylon", "hardpoint", "launcher",
            "targetingpod", "jammingpod", "gunpod", "weaponpod", "externalstore",
            "externalfuel", "droptank", "weaponmount"
        };

        private readonly Dictionary<GameObject, int> _originalLayers =
            new Dictionary<GameObject, int>();

        private readonly List<HiddenRenderer> _hidden = new List<HiddenRenderer>();
        private readonly HashSet<Renderer> _hiddenSet = new HashSet<Renderer>();
        private readonly List<FeedHiddenRenderer> _feedHidden =
            new List<FeedHiddenRenderer>();
        private readonly HashSet<Renderer> _feedHiddenSet =
            new HashSet<Renderer>();
        private readonly HashSet<int> _feedHiddenGroups = new HashSet<int>();
        private readonly HashSet<Renderer> _rendererSet = new HashSet<Renderer>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Renderer> _externalRenderers = new List<Renderer>();
        private readonly HashSet<Renderer> _externalSet = new HashSet<Renderer>();
        private readonly Dictionary<GameObject, List<Renderer>> _groupedRenderers =
            new Dictionary<GameObject, List<Renderer>>();

        private Aircraft _aircraft;
        private Aircraft _scanAircraft;
        private Transform _cockpitRoot;
        private float _nextFullScan;
        private bool _active;
        private bool _feedRenderActive;
        private bool _cockpitRenderActive;
        private bool _filterOwnAircraft;
        private bool _hideWeapons;
        private bool _seeThroughCanopy;
        private bool _logDetails;
        private bool _reportedScan;
        private Action<string> _log;
        private int _mainMask;
        private int _cockpitMask;

        public bool IsActive => _active;
        public Aircraft Aircraft => _aircraft;
        public int MovedCount => _originalLayers.Count;
        public int HiddenCount => _hidden.Count;
        public int FeedHiddenCount => _feedHidden.Count;

        public int FeedHiddenInteriorCount { get; private set; }
        public int FeedHiddenExteriorCount { get; private set; }

        public void Apply(
            Aircraft aircraft,
            Transform cockpitRoot,
            int mainMask,
            int cockpitMask,
            bool hideWeapons,
            bool seeThroughCanopy,
            bool logDetails,
            Action<string> log)
        {
            if (aircraft == null)
            {
                Restore();
                return;
            }

            if (!_active || _aircraft != aircraft)
            {
                Restore();
                _aircraft = aircraft;
                _active = true;
                _scanAircraft = null;
                _nextFullScan = 0f;
            }

            _cockpitRoot = cockpitRoot;
            _mainMask = mainMask;
            _cockpitMask = cockpitMask;
            _seeThroughCanopy = seeThroughCanopy;
            _logDetails = logDetails;
            _log = log;

            if (_hideWeapons != hideWeapons)
            {
                _hideWeapons = hideWeapons;
                if (!_hideWeapons)
                {
                    RestoreHiddenRenderers();
                }
            }

            ApplyRenderers();
        }

        public void Refresh()
        {
            if (!_active || _aircraft == null)
            {
                return;
            }

            RestoreDetachedWeapons();
            ApplyRenderers();
        }

        public void SetFilterOwnAircraft(bool filter)
        {
            if (_filterOwnAircraft == filter)
            {
                return;
            }

            _filterOwnAircraft = filter;
            ApplyFeedHiddenState();
        }

        public void SetHideWeapons(bool hide)
        {
            if (_hideWeapons == hide)
            {
                return;
            }

            _hideWeapons = hide;
            if (!hide)
            {
                RestoreHiddenRenderers();
            }
            else
            {
                ApplyRenderers();
            }
        }

        public void Restore()
        {
            EndFeedRender();
            EndCockpitRender();
            RestoreFeedHiddenRenderers();
            foreach (KeyValuePair<GameObject, int> entry in _originalLayers)
            {
                if (entry.Key != null)
                {
                    entry.Key.layer = entry.Value;
                }
            }

            _originalLayers.Clear();
            RestoreHiddenRenderers();
            _feedHidden.Clear();
            _feedHiddenSet.Clear();
            _feedHiddenGroups.Clear();
            _feedRenderActive = false;
            _cockpitRenderActive = false;
            FeedHiddenInteriorCount = 0;
            FeedHiddenExteriorCount = 0;
            _groupedRenderers.Clear();
            _renderers.Clear();
            _rendererSet.Clear();
            _externalRenderers.Clear();
            _externalSet.Clear();
            _scanAircraft = null;
            _nextFullScan = 0f;
            _aircraft = null;
            _cockpitRoot = null;
            _active = false;
            _hideWeapons = false;
            _seeThroughCanopy = false;
            _filterOwnAircraft = false;
            _reportedScan = false;
        }

        private void ApplyRenderers()
        {
            if (_aircraft == null)
            {
                return;
            }

            CollectRenderers();

            _groupedRenderers.Clear();
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                GameObject go = renderer.gameObject;
                List<Renderer> group;
                if (!_groupedRenderers.TryGetValue(go, out group))
                {
                    group = new List<Renderer>();
                    _groupedRenderers.Add(go, group);
                }

                group.Add(renderer);
            }

            int movedBefore = _originalLayers.Count;
            int hiddenBefore = _hidden.Count;

            if (!_reportedScan && _log != null)
            {
                _reportedScan = true;
                int weaponCandidates = 0;
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (_renderers[i] != null &&
                        IsWeaponRenderer(_renderers[i], out Transform ignored))
                    {
                        weaponCandidates++;
                    }
                }

                _log("Isolation scan: aircraft='" + _aircraft.name +
                     "' cockpitRoot='" + (_cockpitRoot != null ? _cockpitRoot.name : "null") +
                     "' renderers=" + _renderers.Count +
                     " groups=" + _groupedRenderers.Count +
                     " weaponRenderers=" + weaponCandidates +
                     " feedHidden=" + _feedHidden.Count +
                     " feedHiddenInterior=" + FeedHiddenInteriorCount +
                     " feedHiddenExterior=" + FeedHiddenExteriorCount +
                     " hideWeapons=" + _hideWeapons);

                if (_logDetails)
                {
                    for (int i = 0; i < _renderers.Count; i++)
                    {
                        Renderer renderer = _renderers[i];
                        if (renderer != null)
                        {
                            _log("  renderer layer=" + renderer.gameObject.layer +
                                 " name='" + renderer.gameObject.name + "'");
                        }
                    }
                }
            }

            foreach (KeyValuePair<GameObject, List<Renderer>> entry in _groupedRenderers)
            {
                GameObject go = entry.Key;
                List<Renderer> group = entry.Value;

                if (!_originalLayers.ContainsKey(go) &&
                    !_feedHiddenGroups.Contains(go.GetInstanceID()))
                {
                    if (HasPhysics(go))
                    {
                        RegisterFeedHidden(go, group);
                    }
                    else
                    {
                        TryMoveGameObject(go, group);
                    }
                }

                for (int i = 0; i < group.Count; i++)
                {
                    Renderer renderer = group[i];
                    if (!_hideWeapons || renderer == null || _hiddenSet.Contains(renderer))
                    {
                        continue;
                    }

                    if (IsWeaponRenderer(renderer, out Transform weaponRoot))
                    {
                        HideRenderer(renderer, weaponRoot);
                    }
                }
            }

            if (_log != null)
            {
                int moved = _originalLayers.Count - movedBefore;
                int hidden = _hidden.Count - hiddenBefore;
                if (moved > 0 || hidden > 0 || _feedHidden.Count > 0)
                {
                    _log("Own-aircraft isolation: moved=" + _originalLayers.Count +
                         " hidden=" + _hidden.Count +
                         " feedHidden=" + _feedHidden.Count +
                         " interiorHidden=" + FeedHiddenInteriorCount +
                         " exteriorHidden=" + FeedHiddenExteriorCount +
                         " (new moved=" + moved + ", new hidden=" + hidden + ")");
                }
            }
        }

        private void CollectRenderers()
        {
            _renderers.Clear();
            _rendererSet.Clear();

            AddRenderersUnder(_aircraft != null ? _aircraft.transform : null);
            AddRenderersUnder(_cockpitRoot);

            if (_scanAircraft != _aircraft ||
                Time.unscaledTime >= _nextFullScan)
            {
                _scanAircraft = _aircraft;
                _nextFullScan = Time.unscaledTime + 300f;
                RefreshExternalRenderers();
            }

            for (int i = 0; i < _externalRenderers.Count; i++)
            {
                Renderer renderer = _externalRenderers[i];
                if (renderer == null ||
                    !renderer.gameObject.activeInHierarchy ||
                    !IsStillAttached(renderer.transform))
                {
                    continue;
                }

                if (_rendererSet.Add(renderer))
                {
                    _renderers.Add(renderer);
                }
            }
        }

        private void AddRenderersUnder(Transform root)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && _rendererSet.Add(renderer))
                {
                    _renderers.Add(renderer);
                }
            }
        }

        private void RefreshExternalRenderers()
        {
            _externalRenderers.Clear();
            _externalSet.Clear();

            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null ||
                    !IsUnderScanRoots(renderer.transform) ||
                    IsUnderHierarchy(renderer.transform))
                {
                    continue;
                }

                if (_externalSet.Add(renderer))
                {
                    _externalRenderers.Add(renderer);
                }
            }
        }

        private bool IsUnderHierarchy(Transform transform)
        {
            if (transform == null)
            {
                return false;
            }

            if (_aircraft != null &&
                (transform == _aircraft.transform ||
                 transform.IsChildOf(_aircraft.transform)))
            {
                return true;
            }

            return _cockpitRoot != null &&
                   (transform == _cockpitRoot ||
                    transform.IsChildOf(_cockpitRoot));
        }

        public void BeginFeedRender()
        {
            if (_feedRenderActive)
            {
                return;
            }

            _feedRenderActive = true;
            ApplyFeedHiddenState();
        }

        public void EndFeedRender()
        {
            if (!_feedRenderActive)
            {
                return;
            }

            _feedRenderActive = false;
            ApplyFeedHiddenState();
        }

        public void BeginCockpitRender()
        {
            if (_cockpitRenderActive)
            {
                return;
            }

            _cockpitRenderActive = true;
            ApplyFeedHiddenState();
        }

        public void EndCockpitRender()
        {
            if (!_cockpitRenderActive)
            {
                return;
            }

            _cockpitRenderActive = false;
            ApplyFeedHiddenState();
        }

        private void ApplyFeedHiddenState()
        {
            bool feed = _feedRenderActive;
            bool cockpit = !feed && _cockpitRenderActive;
            for (int i = 0; i < _feedHidden.Count; i++)
            {
                FeedHiddenRenderer entry = _feedHidden[i];
                Renderer renderer = entry.Renderer;
                if (renderer == null || _hiddenSet.Contains(renderer))
                {
                    continue;
                }

                if (feed)
                {
                    renderer.enabled = _filterOwnAircraft
                        ? !entry.Interior
                        : false;
                }
                else if (cockpit)
                {
                    renderer.enabled = _filterOwnAircraft
                        ? entry.Interior && entry.Enabled
                        : entry.Enabled;
                }
                else
                {
                    renderer.enabled = entry.Enabled;
                }
            }
        }

        private void RestoreFeedHiddenRenderers()
        {
            for (int i = 0; i < _feedHidden.Count; i++)
            {
                FeedHiddenRenderer entry = _feedHidden[i];
                Renderer renderer = entry.Renderer;
                if (renderer == null || _hiddenSet.Contains(renderer))
                {
                    continue;
                }

                renderer.enabled = entry.Enabled;
            }
        }

        private static bool HasPhysics(GameObject go)
        {
            return go != null &&
                   (go.GetComponent<Collider>() != null ||
                    go.GetComponent<Rigidbody>() != null);
        }

        private void RegisterFeedHidden(
            GameObject go,
            List<Renderer> group)
        {
            if (go == null ||
                !_feedHiddenGroups.Add(go.GetInstanceID()))
            {
                return;
            }

            bool added = false;
            for (int i = 0; i < group.Count; i++)
            {
                Renderer renderer = group[i];
                if (renderer == null || !_feedHiddenSet.Add(renderer))
                {
                    continue;
                }

                bool interior = IsCockpitInteriorRenderer(renderer);
                _feedHidden.Add(new FeedHiddenRenderer
                {
                    Renderer = renderer,
                    Enabled = renderer.enabled,
                    Interior = interior
                });
                if (interior)
                {
                    FeedHiddenInteriorCount++;
                }
                else
                {
                    FeedHiddenExteriorCount++;
                }

                if (_logDetails && _log != null)
                {
                    _log("Feed-hidden renderer '" + renderer.name +
                         "' path='" + BuildTransformPath(renderer.transform) +
                         "' interior=" + interior);
                }

                added = true;
            }

            if (added)
            {
                ApplyFeedHiddenState();
            }
        }

        private bool IsCockpitInteriorRenderer(Renderer renderer)
        {
            if (renderer == null)
            {
                return false;
            }

            Transform transform = renderer.transform;
            if (_cockpitRoot != null && transform == _cockpitRoot)
            {
                return true;
            }

            if (renderer.GetComponentInParent<Pilot>() != null ||
                renderer.GetComponentInParent<Canopy>() != null)
            {
                return true;
            }

            Cockpit cockpit = renderer.GetComponentInParent<Cockpit>();
            if (cockpit != null &&
                (_cockpitRoot == null || cockpit.transform != _cockpitRoot))
            {
                return true;
            }

            if (IsInteriorName(transform.name))
            {
                return true;
            }

            Transform current = transform.parent;
            while (current != null)
            {
                if (IsInteriorName(current.name))
                {
                    return true;
                }

                if (current == _cockpitRoot ||
                    (_aircraft != null && current == _aircraft.transform))
                {
                    break;
                }

                current = current.parent;
            }

            return false;
        }

        private static string BuildTransformPath(Transform transform)
        {
            if (transform == null)
            {
                return string.Empty;
            }

            string path = transform.name;
            Transform parent = transform.parent;
            int depth = 0;
            while (parent != null && depth < 12)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
                depth++;
            }

            return path;
        }

        private static bool IsInteriorName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            string lower = name.ToLowerInvariant();
            switch (lower)
            {
                case "cockpit_int":
                case "cockpit_int_simple":
                    return true;
            }

            string[] terms =
            {
                "cockpit_int", "interior", "_int", "pilot", "copilot",
                "ejection", "seat", "headrest", "instrument", "panel",
                "display", "screen", "mfd", "console", "pedestal",
                "joystick", "collective", "throttle", "pedal", "hud",
                "warninglight", "tac", "canopy", "glass", "frame",
                "hinge", "door", "window", "cockpit_lod", "cockpit_",
                "wso"
            };
            for (int i = 0; i < terms.Length; i++)
            {
                if (lower.IndexOf(terms[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryMoveGameObject(GameObject go, List<Renderer> group)
        {
            if (go == null)
            {
                return;
            }

            int currentLayer = go.layer;
            if (currentLayer == PanelLayer ||
                currentLayer == CockpitExternalLayer ||
                currentLayer == WorldOnlyLayer ||
                currentLayer == FeedLayer ||
                HasCanvasParent(go))
            {
                return;
            }

            bool panel = _seeThroughCanopy && IsPanelGameObject(go);
            if (!panel && IsProtectedLayer(currentLayer))
            {
                return;
            }

            bool anyMainRendered = false;
            bool anyCockpitRendered = false;

            for (int i = 0; i < group.Count; i++)
            {
                Renderer renderer = group[i];
                if (renderer == null)
                {
                    continue;
                }

                int layer = renderer.gameObject.layer;
                bool mainRenders = (_mainMask & (1 << layer)) != 0;
                bool cockpitRenders = (_cockpitMask & (1 << layer)) != 0;

                if (mainRenders)
                {
                    anyMainRendered = true;
                    if (cockpitRenders)
                    {
                        anyCockpitRendered = true;
                    }
                }
            }

            if (!panel && !anyMainRendered)
            {
                return;
            }

            int targetLayer = panel
                ? PanelLayer
                : (anyCockpitRendered ? CockpitExternalLayer : WorldOnlyLayer);

            _originalLayers.Add(go, currentLayer);
            go.layer = targetLayer;

            if (_logDetails && _log != null)
            {
                _log("Moved own-aircraft renderer object '" + go.name +
                     "' from layer " + currentLayer + " to " + targetLayer + ".");
            }
        }

        private static bool IsPanelGameObject(GameObject go)
        {
            if (go == null)
            {
                return false;
            }

            string name = go.name.ToLowerInvariant();
            if (name.IndexOf("canopy", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("glass", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("frame", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("hinge", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("exterior", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("lod", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("pilot", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("seat", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("ejection", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("gear", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("door", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("ladder", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("chock", StringComparison.Ordinal) >= 0)
            {
                return false;
            }

            if (name.IndexOf("instrument", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("panel", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("display", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("screen", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("mfd", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("gauge", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("joystick", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("throttle", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("collective", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("targetscreen", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("warninglight", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("hotas", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("console", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("pedestal", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("radio", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("switch", StringComparison.Ordinal) >= 0 ||
                name.IndexOf("hud", StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            return name.IndexOf("cockpit", StringComparison.Ordinal) >= 0 &&
                   name.IndexOf("interior", StringComparison.Ordinal) >= 0;
        }

        private bool IsWeaponRenderer(Renderer renderer, out Transform root)
        {
            root = null;

            Weapon weapon = renderer.GetComponentInParent<Weapon>();
            if (weapon != null && weapon.attachedUnit == _aircraft)
            {
                root = weapon.transform;
                return true;
            }

            if (renderer.gameObject.layer == FeedLayer ||
                IsProtectedLayer(renderer.gameObject.layer))
            {
                return false;
            }

            Transform current = renderer.transform;
            while (current != null && IsUnderScanRoots(current))
            {
                string name = current.name.ToLowerInvariant();
                for (int i = 0; i < WeaponNameTerms.Length; i++)
                {
                    if (name.IndexOf(WeaponNameTerms[i], StringComparison.Ordinal) >= 0)
                    {
                        root = current;
                        return true;
                    }
                }

                if (current == _aircraft.transform || current == _cockpitRoot)
                {
                    break;
                }

                current = current.parent;
            }

            return false;
        }

        private bool IsUnderScanRoots(Transform transform)
        {
            if (transform == null || _aircraft == null)
            {
                return false;
            }

            if (transform == _aircraft.transform ||
                transform.IsChildOf(_aircraft.transform))
            {
                return true;
            }

            if (_cockpitRoot != null &&
                (transform == _cockpitRoot || transform.IsChildOf(_cockpitRoot)))
            {
                return true;
            }

            UnitPart part = transform.GetComponentInParent<UnitPart>();
            return part != null && part.parentUnit == _aircraft;
        }

        private bool IsStillAttached(Transform transform)
        {
            if (transform == null || _aircraft == null)
            {
                return false;
            }

            if (transform == _aircraft.transform ||
                transform.IsChildOf(_aircraft.transform))
            {
                return true;
            }

            if (_cockpitRoot != null &&
                (transform == _cockpitRoot || transform.IsChildOf(_cockpitRoot)))
            {
                return true;
            }

            UnitPart part = transform.GetComponentInParent<UnitPart>();
            return part != null && part.parentUnit == _aircraft;
        }

        private static bool HasCanvasParent(GameObject go)
        {
            return go != null && go.GetComponentInParent<Canvas>() != null;
        }

        private void HideRenderer(Renderer renderer, Transform root)
        {
            if (renderer == null || _hiddenSet.Contains(renderer))
            {
                return;
            }

            HiddenRenderer hidden = new HiddenRenderer
            {
                Renderer = renderer,
                Enabled = renderer.enabled,
                Root = root
            };

            renderer.enabled = false;
            _hidden.Add(hidden);
            _hiddenSet.Add(renderer);

            if (_logDetails && _log != null)
            {
                _log("Hidden own weapon/store renderer: " + renderer.gameObject.name);
            }
        }

        private void RestoreHiddenRenderers()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                HiddenRenderer hidden = _hidden[i];
                if (hidden.Renderer != null)
                {
                    hidden.Renderer.enabled = hidden.Enabled;
                }
            }

            _hidden.Clear();
            _hiddenSet.Clear();
        }

        private void RestoreDetachedWeapons()
        {
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                HiddenRenderer hidden = _hidden[i];
                bool detached = hidden.Renderer == null ||
                                !IsStillAttached(hidden.Root);

                if (!detached)
                {
                    continue;
                }

                if (hidden.Renderer != null)
                {
                    hidden.Renderer.enabled = hidden.Enabled;
                }

                _hiddenSet.Remove(hidden.Renderer);
                _hidden.RemoveAt(i);
            }
        }

        private static bool IsProtectedLayer(int layer)
        {
            for (int i = 0; i < ProtectedLayers.Length; i++)
            {
                if (ProtectedLayers[i] == layer)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
