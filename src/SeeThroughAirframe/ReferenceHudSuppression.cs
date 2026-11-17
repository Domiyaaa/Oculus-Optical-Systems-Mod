using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    // Hides the base game flight/combat HUD while the Reference HUD owns the
    // canopy display. Missile warnings, damage feedback, chat, kill feed, and
    // the RWR threat list stay untouched. Every hidden object is restored when
    // the reference HUD is disabled or the player leaves the cockpit.
    internal sealed class ReferenceHudSuppression : IDisposable
    {
        private sealed class HiddenObject
        {
            public GameObject GameObject;
            public bool Active;
        }

        private static readonly string[] CombatHudFieldNames =
        {
            "MissileUI",
            "BoresightUI",
            "BombingUI",
            "TurretUI",
            "CargoUI",
            "LaserGuidedUI",
            "SlingUI",
            "aircraftActionsReportAnchor",
            "objectiveOverlay",
            "rearmerDisplay"
        };
        private static readonly string[] TargetSelectionFieldNames =
        {
            "iconLayer",
            "targetDesignator",
            "targetArrow",
            "targetArrowTail",
            "targetText",
            "targetInfo"
        };
        private static readonly FieldInfo[] CombatHudFields =
            ResolveCombatHudFields(CombatHudFieldNames);
        private static readonly FieldInfo[] TargetSelectionFields =
            ResolveCombatHudFields(TargetSelectionFieldNames);

        private static readonly FieldInfo FlightHudCanvasField =
            typeof(FlightHud).GetField(
                "canvas",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
        private static readonly FieldInfo HudAppsField =
            typeof(HUDAppManager).GetField(
                "apps",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
        private readonly Action<string> _log;
        private readonly List<HiddenObject> _hidden =
            new List<HiddenObject>();
        private readonly HashSet<int> _hiddenIds = new HashSet<int>();
        private bool _active;
        private float _nextScan;
        private string _lastError = string.Empty;

        public bool IsActive => _active;
        public int HiddenCount => _hidden.Count;
        public string LastError => _lastError;

        public ReferenceHudSuppression(Action<string> log)
        {
            _log = log;
        }

        private static FieldInfo[] ResolveCombatHudFields(string[] names)
        {
            FieldInfo[] fields = new FieldInfo[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                fields[i] = typeof(CombatHUD).GetField(
                    names[i],
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            }

            return fields;
        }

        public void Update(Aircraft aircraft, bool hide)
        {
            if (!hide)
            {
                Deactivate();
                return;
            }

            _active = true;
            _nextScan -= Time.unscaledDeltaTime;
            if (_nextScan > 0f)
            {
                return;
            }

            _nextScan = 0.1f;
            try
            {
                Apply();
                _lastError = string.Empty;
            }
            catch (Exception exception)
            {
                _lastError = exception.Message;
                _log?.Invoke(
                    "Reference HUD game HUD suppression failed: " +
                    exception.Message);
            }
        }

        public void Deactivate()
        {
            Restore();
            _active = false;
            _nextScan = 0f;
        }

        public void Dispose()
        {
            Deactivate();
        }

        private void Apply()
        {
            HideFlightHud();
            HideCombatHud();
            HideHudApps();
        }

        private void HideFlightHud()
        {
            FlightHud hud = SceneSingleton<FlightHud>.i;
            if (hud == null)
            {
                return;
            }

            Canvas canvas = FlightHudCanvasField != null
                ? FlightHudCanvasField.GetValue(hud) as Canvas
                : null;
            Transform canvasTransform = canvas != null
                ? canvas.transform
                : null;
            if (canvasTransform == null)
            {
                return;
            }

            Transform center = hud.GetHUDCenter();
            Transform hmdCenter = hud.HMDCenter;
            Transform statusAnchor = hud.statusAnchor;
            CombatHUD combatHud = SceneSingleton<CombatHUD>.i;
            for (int i = 0; i < canvasTransform.childCount; i++)
            {
                Transform child = canvasTransform.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                if (child == center ||
                    child == hmdCenter ||
                    IsPreservedHudObject(child, statusAnchor) ||
                    IsTargetSelectionObject(child, combatHud) ||
                    child.GetComponent<RadialMenuMain>() != null)
                {
                    continue;
                }

                Hide(child.gameObject);
            }

            if (hmdCenter != null)
            {
                for (int i = 0; i < hmdCenter.childCount; i++)
                {
                    Transform child = hmdCenter.GetChild(i);
                    if (child == null)
                    {
                        continue;
                    }

                    // LowerLeftPanel hosts the RWR threat list,
                    // LowerRightPanel hosts the damage model, and
                    // TopRightPanel hosts the base weapon status.
                    if (IsPreservedHudObject(child, statusAnchor) ||
                        IsTargetSelectionObject(child, combatHud) ||
                        HasWarningComponent(child.gameObject))
                    {
                        continue;
                    }

                    Hide(child.gameObject);
                }
            }

            if (center == null)
            {
                return;
            }

            for (int i = 0; i < center.childCount; i++)
            {
                Transform child = center.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                if (string.Equals(
                        child.name,
                        "HUDMessage",
                        StringComparison.OrdinalIgnoreCase) ||
                    IsPreservedHudObject(child, statusAnchor) ||
                    IsTargetSelectionObject(child, combatHud))
                {
                    continue;
                }

                if (HasWarningComponent(child.gameObject))
                {
                    continue;
                }

                Hide(child.gameObject);
            }
        }

        private static bool IsPreservedHudObject(
            Transform child,
            Transform statusAnchor)
        {
            if (child == null)
            {
                return true;
            }

            if (statusAnchor != null &&
                (child == statusAnchor || child.IsChildOf(statusAnchor)))
            {
                return true;
            }

            string name = child.name;
            return string.Equals(
                       name,
                       "LowerLeftPanel",
                       StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       name,
                       "LowerRightPanel",
                       StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       name,
                       "TopRightPanel",
                       StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       name,
                       "RadialMenu",
                       StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       name,
                       "missileWarning",
                       StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(
                       name,
                       "hurt",
                       StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTargetSelectionObject(
            Transform child,
            CombatHUD hud)
        {
            if (child == null || hud == null)
            {
                return false;
            }

            for (int i = 0; i < TargetSelectionFields.Length; i++)
            {
                FieldInfo field = TargetSelectionFields[i];
                if (field == null)
                {
                    continue;
                }

                object value = field.GetValue(hud);
                GameObject gameObject = value as GameObject;
                if (gameObject == null && value is Component component)
                {
                    gameObject = component.gameObject;
                }

                if (gameObject == null)
                {
                    continue;
                }

                Transform targetTransform = gameObject.transform;
                if (child == targetTransform ||
                    child.IsChildOf(targetTransform))
                {
                    return true;
                }
            }

            return false;
        }

        private void HideCombatHud()
        {
            CombatHUD[] huds = UnityEngine.Object.FindObjectsOfType<CombatHUD>(
                true);
            for (int i = 0; i < huds.Length; i++)
            {
                CombatHUD hud = huds[i];
                if (hud == null)
                {
                    continue;
                }

                for (int j = 0; j < CombatHudFields.Length; j++)
                {
                    FieldInfo field = CombatHudFields[j];
                    if (field == null)
                    {
                        continue;
                    }

                    HideValue(field.GetValue(hud));
                }
            }
        }

        private void HideHudApps()
        {
            HUDAppManager manager = SceneSingleton<HUDAppManager>.i;
            if (manager == null || HudAppsField == null)
            {
                return;
            }

            HUDApp[] apps = HudAppsField.GetValue(manager) as HUDApp[];
            if (apps == null)
            {
                return;
            }

            FlightHud flightHud = SceneSingleton<FlightHud>.i;
            Transform statusAnchor = flightHud != null
                ? flightHud.statusAnchor
                : null;
            for (int i = 0; i < apps.Length; i++)
            {
                HUDApp app = apps[i];
                if (app == null)
                {
                    continue;
                }

                string appName = app.gameObject.name;
                if (HasWarningComponent(app.gameObject) ||
                    IsPreservedHudObject(app.transform, statusAnchor) ||
                    appName.IndexOf(
                        "Radial",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    appName.IndexOf(
                        "Weapon",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    appName.IndexOf(
                        "Countermeasure",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    appName.IndexOf(
                        "Status",
                        StringComparison.OrdinalIgnoreCase) >= 0 ||
                    appName.IndexOf(
                        "Damage",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                Hide(app.gameObject);
            }
        }

        private static bool HasWarningComponent(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return false;
            }

            if (gameObject.name.IndexOf(
                    "Warning",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            MonoBehaviour[] behaviours =
                gameObject.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour != null &&
                    behaviour.GetType().Name.IndexOf(
                        "Warning",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void HideValue(object value)
        {
            GameObject gameObject = value as GameObject;
            if (gameObject == null)
            {
                Component component = value as Component;
                if (component != null)
                {
                    gameObject = component.gameObject;
                }
            }

            Hide(gameObject);
        }

        private void Hide(GameObject gameObject)
        {
            // Never deactivate prefab assets. CombatHUD stores prefab templates
            // in several of its public fields; the live copies are children of
            // HUDCenter and are hidden by the hierarchy sweep.
            if (gameObject == null ||
                !gameObject.scene.IsValid() ||
                !gameObject.activeSelf)
            {
                return;
            }

            int id = gameObject.GetInstanceID();
            if (_hiddenIds.Add(id))
            {
                _hidden.Add(new HiddenObject
                {
                    GameObject = gameObject,
                    Active = true
                });
            }

            gameObject.SetActive(false);
        }

        private void Restore()
        {
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                HiddenObject hidden = _hidden[i];
                if (hidden.GameObject != null)
                {
                    hidden.GameObject.SetActive(hidden.Active);
                }
            }

            _hidden.Clear();
            _hiddenIds.Clear();
        }
    }
}
