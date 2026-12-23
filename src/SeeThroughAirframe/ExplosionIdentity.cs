using UnityEngine;

namespace SeeThroughAirframe
{
    internal static class ExplosionIdentity
    {
        // Game explosion prefabs are instantiated under Datum.origin, so
        // transform.root is Datum for every effect. Walk up only until the
        // first child of Datum (the actual explosion prefab instance).
        public static Transform ResolveEffectRoot(Transform transform)
        {
            if (transform == null)
            {
                return null;
            }

            Transform current = transform;
            for (int i = 0; i < 12; i++)
            {
                Transform parent = current.parent;
                if (parent == null ||
                    parent == Datum.origin ||
                    parent.name.IndexOf(
                        "Datum",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    break;
                }

                current = parent;
            }

            return IsInvalidEffectRoot(current) ? null : current;
        }

        public static bool IsInvalidEffectRoot(Transform root)
        {
            if (root == null)
            {
                return true;
            }

            string name = root.name;
            return string.Equals(
                       name,
                       "datum",
                       System.StringComparison.OrdinalIgnoreCase) ||
                   name.IndexOf(
                       "terrain",
                       System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf(
                       "map",
                       System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf(
                       "world",
                       System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf(
                       "scene",
                       System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf(
                       "level",
                       System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf(
                       "gameworld",
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Explosions parented to a moving Unit cannot be trusted as a
        // world anchor: their transform drifts with the vehicle. Callers
        // snapshot the position once and never re-anchor from a merge.
        public static bool TryResolveUnit(
            Transform root,
            out Transform unitRoot)
        {
            unitRoot = null;
            if (root == null)
            {
                return false;
            }

            Transform current = root;
            for (int i = 0; i < 8 && current != null; i++)
            {
                if (current == Datum.origin)
                {
                    break;
                }

                try
                {
                    if (current.GetComponent<Unit>() != null)
                    {
                        unitRoot = current;
                        return true;
                    }
                }
                catch
                {
                    // Stripped object; keep walking up.
                }

                current = current.parent;
            }

            return false;
        }

        public static string NameChain(Transform transform, int depth)
        {
            if (transform == null)
            {
                return string.Empty;
            }

            System.Text.StringBuilder builder =
                new System.Text.StringBuilder(96);
            Transform current = transform;
            for (int i = 0; i < depth && current != null; i++)
            {
                builder.Append(current.name.ToLowerInvariant())
                    .Append('/');
                current = current.parent;
            }

            return builder.ToString();
        }

        public static bool HasExplosionTerm(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value.Contains("explosion") ||
                   value.Contains("fireball") ||
                   value.Contains("detonation") ||
                   value.Contains("blast") ||
                   value.Contains("flash") ||
                   value.Contains("mushroom");
        }

        public static bool HasFireTerm(string value)
        {
            return !string.IsNullOrEmpty(value) &&
                   (value.Contains("fire") ||
                    value.Contains("flame") ||
                    value.Contains("fireball") ||
                    value.Contains("flash"));
        }

        public static bool HasSmokeTerm(string value)
        {
            return !string.IsNullOrEmpty(value) &&
                   (value.Contains("smoke") ||
                    value.Contains("dust") ||
                    value.Contains("ash") ||
                    value.Contains("steam"));
        }

        public static bool IsChildEffectRoot(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            System.StringComparison comparison =
                System.StringComparison.OrdinalIgnoreCase;
            return name.StartsWith("fireball_", comparison) ||
                   name.StartsWith("fire_", comparison) ||
                   name.StartsWith("smoke_", comparison) ||
                   name.StartsWith("explosion_smoke", comparison) ||
                   name.StartsWith("explosion_flash", comparison);
        }

        public static bool NameChainContainsAny(
            Transform transform,
            int depth,
            string[] terms)
        {
            if (transform == null || terms == null)
            {
                return false;
            }

            Transform current = transform;
            System.StringComparison comparison =
                System.StringComparison.OrdinalIgnoreCase;
            for (int i = 0; i < depth && current != null; i++)
            {
                string name = current.name;
                if (!string.IsNullOrEmpty(name))
                {
                    for (int t = 0; t < terms.Length; t++)
                    {
                        string term = terms[t];
                        if (!string.IsNullOrEmpty(term) &&
                            name.IndexOf(term, comparison) >= 0)
                        {
                            return true;
                        }
                    }
                }

                current = current.parent;
            }

            return false;
        }
    }
}
