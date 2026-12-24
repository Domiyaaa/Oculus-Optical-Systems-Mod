using System;
using System.Collections.Generic;
using System.Text;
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
            public bool ModHidden;
        }

        private sealed class FeedHiddenCanvas
        {
            public Canvas Canvas;
            public bool Enabled;
            public bool ModHidden;
        }

        private sealed class CockpitDisplayRendererState
        {
            public Renderer Renderer;
            public bool Enabled;
            public bool ModDisabled;
            public string Name;
            public int Queue;
        }

        private sealed class CockpitDisplayCanvasState
        {
            public Canvas Canvas;
            public bool Enabled;
            public bool ModDisabled;
            public string Name;
        }

        private static readonly int[] ProtectedLayers =
        {
            3, 5, 7, 8, 9, 17
        };

        private static readonly string[] WeaponHardwareTerms =
        {
            "pylon", "plug", "hardpoint", "adapter", "rail", "rack", "bay",
            "door", "hinge", "mount", "weaponmount", "weaponbay", "launcherbox",
            "interior", "internal", "frame", "panel", "fairing", "turretbase"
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
        private readonly List<FeedHiddenCanvas> _feedHiddenCanvases =
            new List<FeedHiddenCanvas>();
        private readonly HashSet<Canvas> _feedHiddenCanvasSet =
            new HashSet<Canvas>();
        private readonly List<Canvas> _canvases = new List<Canvas>();
        private readonly HashSet<Canvas> _canvasSet = new HashSet<Canvas>();
        private readonly HashSet<Renderer> _rendererSet = new HashSet<Renderer>();
        private readonly HashSet<Renderer> _protectedWeaponRenderers =
            new HashSet<Renderer>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Renderer> _externalRenderers = new List<Renderer>();
        private readonly HashSet<Renderer> _externalSet = new HashSet<Renderer>();
        private readonly Dictionary<GameObject, List<Renderer>> _groupedRenderers =
            new Dictionary<GameObject, List<Renderer>>();
        private readonly List<CockpitDisplayRendererState> _cockpitDisplayRenderers =
            new List<CockpitDisplayRendererState>();
        private readonly List<CockpitDisplayCanvasState> _cockpitDisplayCanvases =
            new List<CockpitDisplayCanvasState>();
        private readonly HashSet<Renderer> _cockpitDisplayRendererSet =
            new HashSet<Renderer>();
        private readonly HashSet<Renderer> _cockpitDisplaySuppressed =
            new HashSet<Renderer>();
        private readonly HashSet<Canvas> _cockpitDisplaySuppressedCanvases =
            new HashSet<Canvas>();
        private readonly Vector3[] _displayCorners = new Vector3[8];
        private readonly Vector3[] _canvasCorners = new Vector3[4];

        private Aircraft _aircraft;
        private Aircraft _scanAircraft;
        private Transform _cockpitRoot;
        private float _nextFullScan;
        private bool _active;
        private bool _feedRenderActive;
        private bool _cockpitRenderActive;
        private bool _seeThroughCanopy;
        private bool _logDetails;
        private bool _reportedScan;
        private bool _cockpitDisplaysHidden;
        private int _cockpitDisplayMaxQueue;
        private string _cockpitDisplayNames = "none";
        private Action<string> _log;
        private int _mainMask;
        private int _cockpitMask;
        private int _lastWeaponCandidateCount;
        private int _protectedWeaponModelCount;
        private int _protectedGunFxCount;
        private int _hardwareExcludedCount;
        private int _mixedWeaponGroupCount;

        public bool IsActive => _active;
        public Aircraft Aircraft => _aircraft;
        public int MovedCount => _originalLayers.Count;
        public int HiddenCount => _hidden.Count;
        public int WeaponRendererCount => _protectedWeaponRenderers.Count;
        public int WeaponCandidateCount => _lastWeaponCandidateCount;
        public int ProtectedWeaponModelCount => _protectedWeaponModelCount;
        public int ProtectedGunFxCount => _protectedGunFxCount;
        public int HardwareExcludedCount => _hardwareExcludedCount;
        public int MixedWeaponGroupCount => _mixedWeaponGroupCount;
        public string CockpitRootName =>
            _cockpitRoot != null ? _cockpitRoot.name : "none";
        public int WeaponProtectedGroupCount { get; private set; }
        public int WeaponVisibleCount { get; private set; }
        public string WeaponSamples { get; private set; } = "none";
        public string WeaponHardwareTermsSummary =>
            string.Join(",", WeaponHardwareTerms);

        public string GetProtectedWeaponPaths()
        {
            StringBuilder builder = new StringBuilder(256);
            int count = 0;
            foreach (Renderer renderer in _protectedWeaponRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (count > 0)
                {
                    builder.Append("; ");
                }

                Transform current = renderer.transform;
                string path = string.Empty;
                int depth = 0;
                while (current != null && depth < 8)
                {
                    path = string.IsNullOrEmpty(path)
                        ? current.name
                        : current.name + "/" + path;
                    if (current == _aircraft.transform)
                    {
                        break;
                    }

                    current = current.parent;
                    depth++;
                }

                builder.Append(path);
                builder.Append("(L");
                builder.Append(renderer.gameObject.layer);
                builder.Append(renderer.enabled ? ",on)" : ",off)");
                count++;
                if (count >= 12)
                {
                    break;
                }
            }

            return builder.Length > 0 ? builder.ToString() : "none";
        }
        public int FeedHiddenCount => _feedHidden.Count;
        public int FeedHiddenInteriorCount { get; private set; }
        public int FeedHiddenExteriorCount { get; private set; }
        public int CockpitDisplayRendererCount =>
            _cockpitDisplayRenderers.Count;
        public int CockpitDisplayCanvasCount =>
            _cockpitDisplayCanvases.Count;
        public int CockpitDisplayMaxQueue =>
            _cockpitDisplayMaxQueue;
        public bool CockpitDisplaysHidden =>
            _cockpitDisplaysHidden;
        public int CockpitDisplaysSuppressed =>
            _cockpitDisplaySuppressed.Count +
            _cockpitDisplaySuppressedCanvases.Count;
        public Rect LastDisplayFeedRect { get; private set; }
        public bool LastDisplayOverlapOnly { get; private set; }
        public string CockpitDisplayNames =>
            _cockpitDisplayNames;
        public string DisplayNameFilters { get; set; } =
            "mfd,display,screen,instrument,targetscreen";

        public void Apply(
            Aircraft aircraft,
            Transform cockpitRoot,
            int mainMask,
            int cockpitMask,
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

        public void Restore()
        {
            SetCockpitDisplaysHidden(false);
            EndFeedRender();
            EndCockpitRender();
            foreach (KeyValuePair<GameObject, int> entry in _originalLayers)
            {
                if (entry.Key != null)
                {
                    entry.Key.layer = entry.Value;
                }
            }

            _originalLayers.Clear();
            RestoreHiddenRenderers();
            for (int i = 0; i < _feedHidden.Count; i++)
            {
                FeedHiddenRenderer entry = _feedHidden[i];
                if (entry.Renderer != null && entry.ModHidden)
                {
                    entry.Renderer.enabled = entry.Enabled;
                    entry.ModHidden = false;
                }
            }
            _feedHidden.Clear();
            _feedHiddenSet.Clear();
            _feedHiddenGroups.Clear();
            for (int i = 0; i < _feedHiddenCanvases.Count; i++)
            {
                FeedHiddenCanvas entry = _feedHiddenCanvases[i];
                if (entry.Canvas != null && entry.ModHidden)
                {
                    entry.Canvas.enabled = entry.Enabled;
                    entry.ModHidden = false;
                }
            }
            _feedHiddenCanvases.Clear();
            _feedHiddenCanvasSet.Clear();
            _canvases.Clear();
            _canvasSet.Clear();
            _feedRenderActive = false;
            _cockpitRenderActive = false;
            FeedHiddenInteriorCount = 0;
            FeedHiddenExteriorCount = 0;
            _cockpitDisplayRenderers.Clear();
            _cockpitDisplayCanvases.Clear();
            _cockpitDisplayRendererSet.Clear();
            _cockpitDisplayMaxQueue = 0;
            _cockpitDisplayNames = "none";
            _cockpitDisplaysHidden = false;
            _groupedRenderers.Clear();
            _renderers.Clear();
            _rendererSet.Clear();
            _protectedWeaponRenderers.Clear();
            WeaponProtectedGroupCount = 0;
            WeaponVisibleCount = 0;
            WeaponSamples = "none";
            _externalRenderers.Clear();
            _externalSet.Clear();
            _scanAircraft = null;
            _nextFullScan = 0f;
            _aircraft = null;
            _cockpitRoot = null;
            _active = false;
            _seeThroughCanopy = false;
            _reportedScan = false;
        }

        private void ApplyRenderers()
        {
            if (_aircraft == null)
            {
                return;
            }

            CollectRenderers();
            CollectProtectedWeaponRenderers();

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

            int protectedGroups = 0;
            int mixedGroups = 0;
            int weaponCandidates = 0;
            foreach (KeyValuePair<GameObject, List<Renderer>> entry in _groupedRenderers)
            {
                int protectedInGroup = 0;
                int totalInGroup = 0;
                for (int i = 0; i < entry.Value.Count; i++)
                {
                    Renderer renderer = entry.Value[i];
                    if (renderer == null)
                    {
                        continue;
                    }

                    totalInGroup++;
                    if (_protectedWeaponRenderers.Contains(renderer))
                    {
                        protectedInGroup++;
                    }
                    else if (IsWeaponRenderer(renderer, out Transform ignored))
                    {
                        weaponCandidates++;
                    }
                }

                if (totalInGroup > 0 && protectedInGroup == totalInGroup)
                {
                    protectedGroups++;
                }
                else if (protectedInGroup > 0)
                {
                    mixedGroups++;
                }
            }

            WeaponProtectedGroupCount = protectedGroups;
            _mixedWeaponGroupCount = mixedGroups;
            _lastWeaponCandidateCount = weaponCandidates;
            CollectCockpitDisplays();
            int movedBefore = _originalLayers.Count;
            int hiddenBefore = _hidden.Count;

            if (!_reportedScan && _log != null)
            {
                _reportedScan = true;

                _log("Isolation scan: aircraft='" + _aircraft.name +
                     "' cockpitRoot='" + (_cockpitRoot != null ? _cockpitRoot.name : "null") +
                     "' renderers=" + _renderers.Count +
                     " groups=" + _groupedRenderers.Count +
                     " weaponRenderers=" + weaponCandidates +
                     " protectedWeaponRenderers=" + _protectedWeaponRenderers.Count +
                     " feedHidden=" + _feedHidden.Count);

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

                if (IsProtectedWeaponGroup(group))
                {
                    RestoreProtectedWeaponGroup(go, group);
                    continue;
                }

                if (_originalLayers.ContainsKey(go))
                {
                    continue;
                }

                bool needsRegistration =
                    !_feedHiddenGroups.Contains(go.GetInstanceID());
                if (!needsRegistration)
                {
                    for (int i = 0; i < group.Count; i++)
                    {
                        Renderer renderer = group[i];
                        if (renderer != null &&
                            !_feedHiddenSet.Contains(renderer))
                        {
                            needsRegistration = true;
                            break;
                        }
                    }
                }

                if (needsRegistration)
                {
                    // Hide own-aircraft renderers only for the feed camera
                    // render. Never move modded-aircraft objects to mod
                    // layers: custom hierarchies, LODs and external camera
                    // setups must remain untouched in main/cockpit views.
                    RegisterFeedHidden(go, group);
                }
            }

            RegisterMissingFeedCanvases();

            if (_log != null)
            {
                int moved = _originalLayers.Count - movedBefore;
                int hidden = _hidden.Count - hiddenBefore;
                if (moved > 0 || hidden > 0 || _feedHidden.Count > 0)
                {
                    _log("Own-aircraft isolation: moved=" + _originalLayers.Count +
                         " hidden=" + _hidden.Count +
                         " feedHidden=" + _feedHidden.Count +
                         " (new moved=" + moved + ", new hidden=" + hidden + ")");
                }
            }
        }

        private void CollectRenderers()
        {
            _renderers.Clear();
            _rendererSet.Clear();
            _canvases.Clear();
            _canvasSet.Clear();

            AddRenderersUnder(_aircraft != null ? _aircraft.transform : null);
            AddRenderersUnder(_cockpitRoot);
            if (_aircraft != null)
            {
                List<UnitPart> parts = _aircraft.GetAllParts();
                if (parts != null)
                {
                    for (int i = 0; i < parts.Count; i++)
                    {
                        UnitPart part = parts[i];
                        if (part != null && part.transform != null)
                        {
                            AddRenderersUnder(part.transform);
                        }
                    }
                }
            }

            if (_scanAircraft != _aircraft ||
                Time.unscaledTime >= _nextFullScan)
            {
                _scanAircraft = _aircraft;
                _nextFullScan = Time.unscaledTime + 60f;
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

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && _rendererSet.Add(renderer))
                {
                    _renderers.Add(renderer);
                }
            }

            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas != null && _canvasSet.Add(canvas))
                {
                    _canvases.Add(canvas);
                }
            }
        }

        private void CollectProtectedWeaponRenderers()
        {
            _protectedWeaponRenderers.Clear();
            _protectedWeaponModelCount = 0;
            _protectedGunFxCount = 0;
            _hardwareExcludedCount = 0;
            WeaponVisibleCount = 0;
            WeaponSamples = "none";

            if (_aircraft == null)
            {
                return;
            }

            Weapon[] weapons =
                _aircraft.GetComponentsInChildren<Weapon>(true);
            for (int i = 0; i < weapons.Length; i++)
            {
                Weapon weapon = weapons[i];
                if (weapon == null ||
                    weapon.attachedUnit != _aircraft)
                {
                    continue;
                }

                Transform weaponTransform = weapon.transform;
                if (weaponTransform == null ||
                    weaponTransform == _aircraft.transform ||
                    (_cockpitRoot != null &&
                     (weaponTransform == _cockpitRoot ||
                      weaponTransform.IsChildOf(_cockpitRoot))))
                {
                    continue;
                }

                string typeName = weapon.GetType().Name;
                if (typeName == "MountedCargo" ||
                    typeName == "MountedTroops" ||
                    typeName == "MountedRadar" ||
                    typeName == "MountedJATO")
                {
                    continue;
                }

                if (weapon.GetComponent<Gun>() != null)
                {
                    AddProtectedGunFxRenderers(weapon);
                }

                AddProtectedWeaponModelRenderers(weapon);
            }

            int visible = 0;
            StringBuilder samples = new StringBuilder(96);
            int sampleCount = 0;
            foreach (Renderer renderer in _protectedWeaponRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (renderer.enabled &&
                    (_mainMask & (1 << renderer.gameObject.layer)) != 0)
                {
                    visible++;
                }

                if (sampleCount < 3)
                {
                    if (sampleCount > 0)
                    {
                        samples.Append("; ");
                    }

                    samples.Append(renderer.gameObject.name);
                    samples.Append(" L");
                    samples.Append(renderer.gameObject.layer);
                    samples.Append(renderer.enabled ? " on" : " off");
                    sampleCount++;
                }
            }

            WeaponVisibleCount = visible;
            if (sampleCount > 0)
            {
                WeaponSamples = samples.ToString();
            }
        }

        private void AddProtectedGunFxRenderers(Weapon weapon)
        {
            if (weapon == null)
            {
                return;
            }

            Renderer[] renderers =
                weapon.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || IsCockpitInteriorRenderer(renderer))
                {
                    continue;
                }

                bool isFx =
                    renderer is ParticleSystemRenderer ||
                    renderer is TrailRenderer ||
                    renderer is LineRenderer;
                if (!isFx)
                {
                    continue;
                }

                string objectName = renderer.gameObject.name;
                if (renderer is ParticleSystemRenderer &&
                    objectName.IndexOf(
                        "muzzle",
                        StringComparison.OrdinalIgnoreCase) < 0 &&
                    objectName.IndexOf(
                        "flash",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (_protectedWeaponRenderers.Add(renderer))
                {
                    _protectedGunFxCount++;
                }
            }
        }

        private void AddProtectedWeaponModelRenderers(Weapon weapon)
        {
            if (weapon == null || weapon.transform == null)
            {
                return;
            }

            Transform root = weapon.transform;
            Renderer[] renderers =
                root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (IsCockpitInteriorRenderer(renderer) ||
                    renderer.GetComponentInParent<Weapon>() != weapon)
                {
                    continue;
                }

                if (IsWeaponHardwareRenderer(renderer.transform, root))
                {
                    _hardwareExcludedCount++;
                    continue;
                }

                if (_protectedWeaponRenderers.Add(renderer))
                {
                    _protectedWeaponModelCount++;
                }
            }
        }

        private static bool IsWeaponHardwareRenderer(
            Transform rendererTransform,
            Transform weaponRoot)
        {
            Transform current = rendererTransform;
            while (current != null)
            {
                string name = current.name.ToLowerInvariant();
                for (int i = 0; i < WeaponHardwareTerms.Length; i++)
                {
                    if (name.IndexOf(
                            WeaponHardwareTerms[i],
                            StringComparison.Ordinal) >= 0)
                    {
                        return true;
                    }
                }

                if (current == weaponRoot)
                {
                    break;
                }

                current = current.parent;
            }

            return false;
        }

        private bool IsProtectedWeaponGroup(List<Renderer> group)
        {
            if (group == null)
            {
                return false;
            }

            bool any = false;
            for (int i = 0; i < group.Count; i++)
            {
                Renderer renderer = group[i];
                if (renderer == null)
                {
                    continue;
                }

                if (!_protectedWeaponRenderers.Contains(renderer))
                {
                    return false;
                }

                any = true;
            }

            return any;
        }

        private void RestoreProtectedWeaponGroup(
            GameObject go,
            List<Renderer> group)
        {
            if (go == null)
            {
                return;
            }

            int originalLayer;
            if (_originalLayers.TryGetValue(go, out originalLayer))
            {
                go.layer = originalLayer;
                _originalLayers.Remove(go);
            }

            if (!_feedHiddenGroups.Remove(go.GetInstanceID()))
            {
                return;
            }

            for (int i = 0; i < group.Count; i++)
            {
                Renderer renderer = group[i];
                if (renderer == null ||
                    !_feedHiddenSet.Remove(renderer))
                {
                    continue;
                }

                for (int hiddenIndex = _feedHidden.Count - 1;
                     hiddenIndex >= 0;
                     hiddenIndex--)
                {
                    FeedHiddenRenderer hidden = _feedHidden[hiddenIndex];
                    if (hidden.Renderer != renderer)
                    {
                        continue;
                    }

                    if (renderer != null && hidden.ModHidden)
                    {
                        renderer.enabled = hidden.Enabled;
                        hidden.ModHidden = false;
                    }

                    if (hidden.Interior)
                    {
                        FeedHiddenInteriorCount = Mathf.Max(
                            0,
                            FeedHiddenInteriorCount - 1);
                    }
                    else
                    {
                        FeedHiddenExteriorCount = Mathf.Max(
                            0,
                            FeedHiddenExteriorCount - 1);
                    }

                    _feedHidden.RemoveAt(hiddenIndex);
                    break;
                }
            }
        }

        private void RefreshExternalRenderers()
        {
            _externalRenderers.Clear();
            _externalSet.Clear();

            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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

        public void RefreshFeedTargets()
        {
            if (!_active || _aircraft == null)
            {
                return;
            }

            CollectRenderers();
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null ||
                    _feedHiddenSet.Contains(renderer) ||
                    _hiddenSet.Contains(renderer) ||
                    _protectedWeaponRenderers.Contains(renderer))
                {
                    continue;
                }

                RegisterSingleFeedHidden(renderer);
            }

            RegisterMissingFeedCanvases();
        }

        public void BeginFeedRender()
        {
            if (_feedRenderActive)
            {
                return;
            }

            RefreshFeedTargets();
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
                    if (!entry.ModHidden)
                    {
                        entry.Enabled = renderer.enabled;
                        entry.ModHidden = true;
                    }
                    renderer.enabled = false;
                }
                else if (entry.ModHidden)
                {
                    renderer.enabled = entry.Enabled;
                    entry.ModHidden = false;
                }
            }

            for (int i = 0; i < _feedHiddenCanvases.Count; i++)
            {
                FeedHiddenCanvas entry = _feedHiddenCanvases[i];
                Canvas canvas = entry.Canvas;
                if (canvas == null)
                {
                    continue;
                }

                if (feed)
                {
                    if (!entry.ModHidden)
                    {
                        entry.Enabled = canvas.enabled;
                        entry.ModHidden = true;
                    }
                    canvas.enabled = false;
                }
                else if (entry.ModHidden)
                {
                    canvas.enabled = entry.Enabled;
                    entry.ModHidden = false;
                }
            }
        }

        public void SetCockpitDisplaysHidden(bool hidden)
        {
            SetCockpitDisplaysHidden(
                hidden,
                null,
                default,
                false);
        }

        public void SetCockpitDisplaysHidden(
            bool hidden,
            Camera camera,
            Rect feedRect,
            bool overlapOnly)
        {
            if (hidden &&
                _cockpitDisplayRenderers.Count == 0 &&
                _cockpitDisplayCanvases.Count == 0)
            {
                CollectCockpitDisplays();
            }

            bool changed = _cockpitDisplaysHidden != hidden;
            int previousSuppressed = CockpitDisplaysSuppressed;
            _cockpitDisplaysHidden = hidden;
            LastDisplayOverlapOnly = overlapOnly;
            LastDisplayFeedRect = feedRect;
            _cockpitDisplaySuppressed.Clear();
            _cockpitDisplaySuppressedCanvases.Clear();

            // Fail-safe: overlap mode with a missing/invalid/off-screen rect
            // suppresses nothing instead of suppressing every display.
            bool validRect = feedRect.width > 1f &&
                             feedRect.height > 1f;
            for (int i = 0; i < _cockpitDisplayRenderers.Count; i++)
            {
                CockpitDisplayRendererState state =
                    _cockpitDisplayRenderers[i];
                if (state.Renderer == null)
                {
                    continue;
                }

                bool suppress = hidden &&
                    (!overlapOnly ||
                     (validRect &&
                      RendererOverlapsFeed(
                          state.Renderer,
                          camera,
                          feedRect)));
                if (suppress)
                {
                    _cockpitDisplaySuppressed.Add(state.Renderer);
                    if (state.Renderer.enabled)
                    {
                        state.Renderer.enabled = false;
                        state.ModDisabled = true;
                    }
                }
                else if (state.ModDisabled)
                {
                    // Only restore the pre-suppression game state; never
                    // clobber game-owned enable/disable transitions.
                    state.Renderer.enabled = state.Enabled;
                    state.ModDisabled = false;
                }
            }

            // Cockpit UI canvases are never disabled: the physical cockpit
            // display mesh is the single visible surface for all MFD pages
            // (the Canvas renders into a RenderTexture), so disabling it
            // blanks every screen. Restore any stale mod-disabled state from
            // an older build and leave game-owned canvas state alone.
            for (int i = 0; i < _cockpitDisplayCanvases.Count; i++)
            {
                CockpitDisplayCanvasState state =
                    _cockpitDisplayCanvases[i];
                if (state.Canvas == null)
                {
                    continue;
                }

                if (state.ModDisabled)
                {
                    state.Canvas.enabled = state.Enabled;
                    state.ModDisabled = false;
                }
            }

            if (_log != null &&
                (changed ||
                 (previousSuppressed == 0 &&
                  CockpitDisplaysSuppressed > 0) ||
                 (previousSuppressed > 0 &&
                  CockpitDisplaysSuppressed == 0)) &&
                (_cockpitDisplayRenderers.Count > 0 ||
                 _cockpitDisplayCanvases.Count > 0))
            {
                _log(
                    "Cockpit displays " +
                    (hidden ? "suppressed" : "restored") +
                    ": suppressed=" +
                    CockpitDisplaysSuppressed +
                    " renderers=" +
                    _cockpitDisplayRenderers.Count +
                    " canvases=" +
                    _cockpitDisplayCanvases.Count +
                    " overlap=" +
                    overlapOnly +
                    " rect=" +
                    feedRect.width.ToString("0") +
                    "x" +
                    feedRect.height.ToString("0") +
                    " maxQueue=" +
                    _cockpitDisplayMaxQueue);
            }
        }

        private bool RendererOverlapsFeed(
            Renderer renderer,
            Camera camera,
            Rect feedRect)
        {
            if (renderer == null)
            {
                return false;
            }

            if (camera == null ||
                feedRect.width <= 1f ||
                feedRect.height <= 1f)
            {
                return false;
            }

            // Use renderer local bounds transformed to world space, never
            // renderer.bounds: a disabled renderer's cached world bounds
            // collapse, which previously fed back into the overlap test and
            // toggled the shared cockpit screen renderer every frame.
            Bounds local = renderer.localBounds;
            Vector3 min = local.min;
            Vector3 max = local.max;
            Matrix4x4 matrix = renderer.transform.localToWorldMatrix;
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            bool any = false;
            bool anyBehind = false;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                _displayCorners[i] =
                    matrix.MultiplyPoint3x4(corner);
                Vector3 screen = camera.WorldToScreenPoint(
                    _displayCorners[i]);
                if (screen.z <= 0.01f)
                {
                    anyBehind = true;
                    continue;
                }

                any = true;
                float x = screen.x;
                float y = Screen.height - screen.y;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }

            if (!any || anyBehind)
            {
                // Cannot prove the whole display is inside the feed if a
                // corner is behind the near plane.
                return false;
            }

            Rect display = Rect.MinMaxRect(
                minX,
                minY,
                maxX,
                maxY);
            return display.xMin >= feedRect.xMin &&
                   display.xMax <= feedRect.xMax &&
                   display.yMin >= feedRect.yMin &&
                   display.yMax <= feedRect.yMax;
        }

        private static bool RectsOverlap(
            Rect feedRect,
            Rect display)
        {
            return display.xMin <= feedRect.xMax &&
                   display.xMax >= feedRect.xMin &&
                   display.yMin <= feedRect.yMax &&
                   display.yMax >= feedRect.yMin;
        }

        private bool CanvasOverlapsFeed(
            Canvas canvas,
            Camera camera,
            Rect feedRect)
        {
            if (canvas == null)
            {
                return false;
            }

            if (camera == null ||
                feedRect.width <= 1f ||
                feedRect.height <= 1f)
            {
                return false;
            }

            // ScreenSpaceCamera canvases rendered into a RenderTexture
            // (e.g. TacScreen's canvas + screenCam -> TacScreenRenderer)
            // operate in RT pixel space. Suppress their display mesh
            // renderer instead; never project this canvas through screenCam.
            Camera canvasCamera = canvas.worldCamera;
            if (canvasCamera != null &&
                canvasCamera.targetTexture != null)
            {
                return false;
            }

            RectTransform[] rects =
                canvas.GetComponentsInChildren<RectTransform>(true);
            if (rects == null || rects.Length == 0)
            {
                return false;
            }

            Camera projectCamera = canvasCamera != null
                ? canvasCamera
                : camera;
            float screenArea = Mathf.Max(
                1f,
                (float)Screen.width * Screen.height);
            for (int i = 0; i < rects.Length; i++)
            {
                RectTransform rect = rects[i];
                if (rect == null ||
                    !rect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                rect.GetWorldCorners(_canvasCorners);
                float rectMinX = float.PositiveInfinity;
                float rectMinY = float.PositiveInfinity;
                float rectMaxX = float.NegativeInfinity;
                float rectMaxY = float.NegativeInfinity;
                bool rectAny = false;
                bool rectBehind = false;
                for (int c = 0; c < 4; c++)
                {
                    Vector3 screen;
                    if (canvas.renderMode ==
                        RenderMode.ScreenSpaceOverlay)
                    {
                        screen = RectTransformUtility
                            .WorldToScreenPoint(
                                null,
                                _canvasCorners[c]);
                        screen.z = 1f;
                    }
                    else
                    {
                        if (projectCamera == null)
                        {
                            return false;
                        }

                        screen = projectCamera.WorldToScreenPoint(
                            _canvasCorners[c]);
                    }

                    if (screen.z <= 0.01f)
                    {
                        rectBehind = true;
                        continue;
                    }

                    rectAny = true;
                    float x = screen.x;
                    float y = Screen.height - screen.y;
                    rectMinX = Mathf.Min(rectMinX, x);
                    rectMaxX = Mathf.Max(rectMaxX, x);
                    rectMinY = Mathf.Min(rectMinY, y);
                    rectMaxY = Mathf.Max(rectMaxY, y);
                }

                if (!rectAny)
                {
                    continue;
                }

                if (rectBehind)
                {
                    return true;
                }

                float rectWidth = rectMaxX - rectMinX;
                float rectHeight = rectMaxY - rectMinY;
                if (rectWidth <= 0.5f || rectHeight <= 0.5f)
                {
                    continue;
                }

                // Ignore full-screen backdrop images. The useful display
                // panels are the smaller child rects.
                if (rectWidth * rectHeight > screenArea * 0.5f)
                {
                    continue;
                }

                if (RectsOverlap(
                        feedRect,
                        Rect.MinMaxRect(
                            rectMinX,
                            rectMinY,
                            rectMaxX,
                            rectMaxY)))
                {
                    return true;
                }
            }

            return false;
        }

        private void CollectCockpitDisplays()
        {
            if (_cockpitDisplaysHidden)
            {
                return;
            }

            _cockpitDisplayRenderers.Clear();
            _cockpitDisplayCanvases.Clear();
            _cockpitDisplayRendererSet.Clear();
            _cockpitDisplayMaxQueue = 0;
            string[] terms = ParseDisplayTerms();
            StringBuilder names = new StringBuilder(160);
            int shown = 0;

            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null ||
                    !IsUnderCockpitOrAircraft(renderer.transform) ||
                    _hiddenSet.Contains(renderer) ||
                    IsWeaponRenderer(renderer, out Transform ignored))
                {
                    continue;
                }

                string chain = BuildDisplayNameChain(
                    renderer.transform,
                    4);
                if (ContainsDisplayExclusion(chain))
                {
                    continue;
                }

                int queue = GetDisplayQueue(renderer);
                bool nameMatch = IsDisplayName(chain, terms);
                bool queueMatch =
                    queue >= 4000 &&
                    _cockpitRoot != null &&
                    (renderer.transform == _cockpitRoot ||
                     renderer.transform.IsChildOf(_cockpitRoot));
                if (!nameMatch && !queueMatch)
                {
                    continue;
                }

                _cockpitDisplayRenderers.Add(
                    new CockpitDisplayRendererState
                    {
                        Renderer = renderer,
                        Enabled = renderer.enabled,
                        Name = renderer.gameObject.name,
                        Queue = queue
                    });
                _cockpitDisplayRendererSet.Add(renderer);
                if (queue > _cockpitDisplayMaxQueue)
                {
                    _cockpitDisplayMaxQueue = queue;
                }

                AppendDisplayName(
                    names,
                    renderer.gameObject.name,
                    renderer.gameObject.layer,
                    queue,
                    ref shown);
            }

            HashSet<Canvas> seenCanvases = new HashSet<Canvas>();
            CollectDisplayCanvases(
                _cockpitRoot,
                terms,
                seenCanvases,
                names,
                ref shown);
            CollectDisplayCanvases(
                _aircraft != null ? _aircraft.transform : null,
                terms,
                seenCanvases,
                names,
                ref shown);

            _cockpitDisplayNames = names.Length > 0
                ? names.ToString()
                : "none";
            if (_logDetails && _log != null)
            {
                _log(
                    "Cockpit displays: renderers=" +
                    _cockpitDisplayRenderers.Count +
                    " canvases=" +
                    _cockpitDisplayCanvases.Count +
                    " maxQueue=" +
                    _cockpitDisplayMaxQueue +
                    " names=" + _cockpitDisplayNames);
            }
        }

        private void CollectDisplayCanvases(
            Transform root,
            string[] terms,
            HashSet<Canvas> seen,
            StringBuilder names,
            ref int shown)
        {
            if (root == null)
            {
                return;
            }

            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !seen.Add(canvas))
                {
                    continue;
                }

                string chain = BuildDisplayNameChain(
                    canvas.transform,
                    4);
                if (ContainsDisplayExclusion(chain))
                {
                    continue;
                }

                bool nameMatch = IsDisplayName(chain, terms) ||
                                 CanvasHasDisplayChild(canvas, terms);
                if (!nameMatch)
                {
                    continue;
                }

                _cockpitDisplayCanvases.Add(
                    new CockpitDisplayCanvasState
                    {
                        Canvas = canvas,
                        Enabled = canvas.enabled,
                        Name = canvas.gameObject.name
                    });
                AppendDisplayName(
                    names,
                    canvas.gameObject.name + "(canvas)",
                    canvas.gameObject.layer,
                    0,
                    ref shown);
            }
        }

        private bool CanvasHasDisplayChild(
            Canvas canvas,
            string[] terms)
        {
            Transform[] transforms =
                canvas.GetComponentsInChildren<Transform>(true);
            int count = Mathf.Min(transforms.Length, 64);
            for (int i = 0; i < count; i++)
            {
                Transform transform = transforms[i];
                if (transform == null)
                {
                    continue;
                }

                if (IsDisplayName(transform.name, terms))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsUnderCockpitOrAircraft(Transform transform)
        {
            if (transform == null)
            {
                return false;
            }

            if (_cockpitRoot != null &&
                (transform == _cockpitRoot ||
                 transform.IsChildOf(_cockpitRoot)))
            {
                return true;
            }

            return _aircraft != null &&
                   _aircraft.transform != null &&
                   (transform == _aircraft.transform ||
                    transform.IsChildOf(_aircraft.transform));
        }

        private string[] ParseDisplayTerms()
        {
            string text = DisplayNameFilters;
            if (string.IsNullOrWhiteSpace(text))
            {
                text = "mfd,display,screen,instrument,targetscreen";
            }

            string[] parts = text.Split(',');
            List<string> terms = new List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                string term = parts[i].Trim();
                if (term.Length > 0)
                {
                    terms.Add(term);
                }
            }

            return terms.ToArray();
        }

        private static bool IsDisplayName(
            string value,
            string[] terms)
        {
            if (string.IsNullOrEmpty(value) ||
                ContainsDisplayExclusion(value))
            {
                return false;
            }

            for (int i = 0; i < terms.Length; i++)
            {
                if (value.IndexOf(
                        terms[i],
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsDisplayExclusion(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value.IndexOf(
                       "canopy",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "glass",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "frame",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "hinge",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "seat",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "pilot",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "ejection",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "exterior",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "gear",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "door",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "ladder",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "chock",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "weapon",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "missile",
                       StringComparison.OrdinalIgnoreCase) >= 0 ||
                   value.IndexOf(
                       "pylon",
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildDisplayNameChain(
            Transform transform,
            int depth)
        {
            StringBuilder builder = new StringBuilder(64);
            Transform current = transform;
            int levels = 0;
            while (current != null && levels < depth)
            {
                if (builder.Length > 0)
                {
                    builder.Append('/');
                }

                builder.Append(current.name);
                current = current.parent;
                levels++;
            }

            return builder.ToString();
        }

        private static int GetDisplayQueue(Renderer renderer)
        {
            Material[] materials = renderer.sharedMaterials;
            if (materials == null)
            {
                return 0;
            }

            int queue = 0;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material != null)
                {
                    queue = Mathf.Max(queue, material.renderQueue);
                }
            }

            return queue;
        }

        private static void AppendDisplayName(
            StringBuilder builder,
            string name,
            int layer,
            int queue,
            ref int shown)
        {
            if (shown >= 8)
            {
                return;
            }

            if (shown > 0)
            {
                builder.Append(", ");
            }

            builder.Append(name);
            builder.Append(":L").Append(layer);
            if (queue > 0)
            {
                builder.Append(":q").Append(queue);
            }

            shown++;
        }

        private static bool HasPhysics(GameObject go)
        {
            return go != null &&
                   (go.GetComponent<Collider>() != null ||
                    go.GetComponent<Rigidbody>() != null);
        }

        private bool ResolveFeedHiddenBaseline(Renderer renderer)
        {
            if (renderer == null)
            {
                return true;
            }

            for (int i = 0; i < _cockpitDisplayRenderers.Count; i++)
            {
                CockpitDisplayRendererState state =
                    _cockpitDisplayRenderers[i];
                if (state != null &&
                    ReferenceEquals(state.Renderer, renderer) &&
                    state.ModDisabled)
                {
                    // Do not capture the temporary mod-disabled state as the
                    // permanent restore baseline.
                    return state.Enabled;
                }
            }

            return renderer.enabled;
        }

        private void RegisterFeedHidden(
            GameObject go,
            List<Renderer> group)
        {
            if (go == null)
            {
                return;
            }

            _feedHiddenGroups.Add(go.GetInstanceID());
            for (int i = 0; i < group.Count; i++)
            {
                RegisterSingleFeedHidden(group[i]);
            }
        }

        private void RegisterSingleFeedHidden(Renderer renderer)
        {
            if (renderer == null || !_feedHiddenSet.Add(renderer))
            {
                return;
            }

            bool interior = IsCockpitInteriorRenderer(renderer);
            _feedHidden.Add(new FeedHiddenRenderer
            {
                Renderer = renderer,
                Enabled = ResolveFeedHiddenBaseline(renderer),
                Interior = interior,
                ModHidden = false
            });
            if (interior)
            {
                FeedHiddenInteriorCount++;
            }
            else
            {
                FeedHiddenExteriorCount++;
            }
        }

        private void RegisterMissingFeedCanvases()
        {
            for (int i = 0; i < _canvases.Count; i++)
            {
                Canvas canvas = _canvases[i];
                if (canvas == null ||
                    !_feedHiddenCanvasSet.Add(canvas))
                {
                    continue;
                }

                _feedHiddenCanvases.Add(new FeedHiddenCanvas
                {
                    Canvas = canvas,
                    Enabled = canvas.enabled,
                    ModHidden = false
                });
            }
        }

        private bool IsCockpitInteriorRenderer(Renderer renderer)
        {
            if (renderer == null)
            {
                return false;
            }

            Transform transform = renderer.transform;
            if (transform.gameObject.layer == 3)
            {
                return true;
            }

            if (_cockpitRoot != null &&
                (transform == _cockpitRoot ||
                 transform.IsChildOf(_cockpitRoot)))
            {
                return true;
            }

            if (renderer.GetComponentInParent<Pilot>() != null ||
                renderer.GetComponentInParent<Canopy>() != null ||
                renderer.GetComponentInParent<Cockpit>() != null)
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
                    (_aircraft != null &&
                     current == _aircraft.transform))
                {
                    break;
                }

                current = current.parent;
            }

            return false;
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
                "hinge", "door", "window", "cockpit", "slimelights",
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
            if (renderer == null)
            {
                return false;
            }

            Weapon weapon = renderer.GetComponentInParent<Weapon>();
            if (weapon != null &&
                weapon.attachedUnit == _aircraft &&
                !IsCockpitInteriorRenderer(renderer) &&
                !IsWeaponHardwareRenderer(renderer.transform, weapon.transform))
            {
                root = weapon.transform;
                return true;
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
