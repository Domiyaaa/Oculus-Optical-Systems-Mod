using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class PodGameHudSuppression : IDisposable
    {
        private sealed class HiddenObject
        {
            public GameObject GameObject;
            public bool Active;
        }

        private readonly Action<string> _log;
        private static readonly FieldInfo TurretUiField =
            typeof(CombatHUD).GetField(
                "TurretUI",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
        private readonly List<HiddenObject> _hidden =
            new List<HiddenObject>();
        private readonly HashSet<int> _hiddenIds = new HashSet<int>();
        private bool _active;
        private float _nextScan;
        private string _lastError = string.Empty;

        public bool IsActive => _active;
        public bool FoundCombatHud { get; private set; }
        public int HiddenCount => _hidden.Count;
        public string LastError => _lastError;

        public PodGameHudSuppression(Action<string> log)
        {
            _log = log;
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
                    "TGP game turret HUD suppression failed: " +
                    exception.Message);
            }
        }

        public void Deactivate()
        {
            Restore();
            _active = false;
            _nextScan = 0f;
            FoundCombatHud = false;
        }

        public void Dispose()
        {
            Deactivate();
        }

        private void Apply()
        {
            FoundCombatHud = false;
            CombatHUD[] huds = UnityEngine.Object.FindObjectsOfType<CombatHUD>(
                true);
            for (int i = 0; i < huds.Length; i++)
            {
                CombatHUD hud = huds[i];
                if (hud == null)
                {
                    continue;
                }

                FoundCombatHud = true;
                FieldInfo field = TurretUiField;
                if (field != null)
                {
                    Hide(field.GetValue(hud) as GameObject);
                }
            }
        }

        private void Hide(GameObject gameObject)
        {
            if (gameObject == null || !gameObject.activeSelf)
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
