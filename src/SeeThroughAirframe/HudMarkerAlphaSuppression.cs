using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace SeeThroughAirframe
{
    // Hides the base HUD marker sprites visually without deactivating the
    // marker objects. CombatHUD's target selector still sees image.enabled
    // and the marker transforms, so selection and the target list keep working.
    internal sealed class HudMarkerAlphaSuppression
    {
        private static readonly FieldInfo MarkerListField =
            typeof(CombatHUD).GetField(
                "markers",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        private readonly Dictionary<Image, CanvasGroup> _groups =
            new Dictionary<Image, CanvasGroup>();
        private float _nextRefresh;
        private bool _hidden;

        public void Update(bool hide)
        {
            if (!hide)
            {
                if (_hidden)
                {
                    Restore();
                }

                return;
            }

            _hidden = true;
            if (Time.unscaledTime < _nextRefresh)
            {
                return;
            }

            _nextRefresh = Time.unscaledTime + 0.25f;
            Apply();
        }

        public void Restore()
        {
            foreach (KeyValuePair<Image, CanvasGroup> pair in _groups)
            {
                if (pair.Value != null)
                {
                    pair.Value.alpha = 1f;
                }
            }

            _groups.Clear();
            _hidden = false;
            _nextRefresh = 0f;
        }

        private void Apply()
        {
            if (MarkerListField == null)
            {
                return;
            }

            CombatHUD hud = SceneSingleton<CombatHUD>.i;
            if (hud == null)
            {
                return;
            }

            List<HUDUnitMarker> markers =
                MarkerListField.GetValue(hud) as List<HUDUnitMarker>;
            if (markers == null)
            {
                return;
            }

            List<Image> remove = null;
            foreach (KeyValuePair<Image, CanvasGroup> pair in _groups)
            {
                if (pair.Key == null)
                {
                    if (remove == null)
                    {
                        remove = new List<Image>();
                    }

                    remove.Add(pair.Key);
                }
            }

            if (remove != null)
            {
                for (int i = 0; i < remove.Count; i++)
                {
                    _groups.Remove(remove[i]);
                }
            }

            for (int i = 0; i < markers.Count; i++)
            {
                HUDUnitMarker marker = markers[i];
                if (marker == null || marker.image == null)
                {
                    continue;
                }

                CanvasGroup group;
                if (!_groups.TryGetValue(marker.image, out group) ||
                    group == null)
                {
                    group = marker.image.GetComponent<CanvasGroup>();
                    if (group == null)
                    {
                        group = marker.image.gameObject.AddComponent<CanvasGroup>();
                    }

                    _groups[marker.image] = group;
                }

                group.alpha = 0f;
            }
        }
    }
}
