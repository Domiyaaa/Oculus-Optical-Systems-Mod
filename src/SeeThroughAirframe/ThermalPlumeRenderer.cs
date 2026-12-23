using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    // Draws a camera-facing procedural exhaust column for aircraft that are
    // actually in afterburner. The game's heat-haze particles remain the
    // detail layer; this pass provides the long turbulent plume seen in a
    // real FLIR exhaust image.
    internal sealed class ThermalPlumeRenderer : IDisposable
    {
        private const int RingCount = 6;
        private const int MaxPlumes = 24;
        private const int MaskMaxDimension = 512;

        private sealed class Plume
        {
            public Unit SourceUnit;
            public Vector3 Start;
            public Vector3 Forward;
            public float Amount;
            public float Length;
            public float Width;
            public float Fade;
            public float Heat;
            public bool BodyMask;
            public bool Missile;
        }

        public Func<Unit, float> UnitHeatResolver;
        public Func<Unit, bool> BodyMaskUnitFilter;
        public Mesh MaskMesh => _mesh;
        public bool MaskReady => _mesh != null && _lastPlumeCount > 0;

        private static readonly FieldInfo AfterburnersField =
            typeof(JetNozzle).GetField(
                "afterburners",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ThrustTransformField =
            typeof(JetNozzle).GetField(
                "thrustTransform",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo AfterburnerAmountField =
            AfterburnersField != null
                ? AfterburnersField.FieldType.GetElementType()?.GetField(
                    "afterburnerAmount",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                : null;
        private static readonly FieldInfo IrSourceField =
            typeof(JetNozzle).GetField(
                "irSource",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Action<string> _log;
        private readonly List<Plume> _plumes = new List<Plume>();
        private readonly List<Vector3> _vertices =
            new List<Vector3>(256);
        private readonly List<Vector2> _uvs =
            new List<Vector2>(256);
        private readonly List<int> _indices =
            new List<int>(384);
        private readonly List<Color32> _colors =
            new List<Color32>(256);
        private readonly RaycastHit[] _losHits = new RaycastHit[32];
        private readonly CommandBuffer _commandBuffer =
            new CommandBuffer();

        private Shader _shader;
        private Material _material;
        private Mesh _mesh;
        private RenderTexture _texture;
        private Camera _camera;
        private float _nextScan;
        private float _maxRange = 15000f;
        private bool _enabled;
        private bool _active;
        private int _lastPlumeCount;
        private int _lastMissilePlumeCount;
        private int _lastMissileCandidates;
        private int _lastMissileEngines;
        private float _lastBuildMs;
        private float _lastDrawMs;

        public Aircraft LocalAircraft;
        public float PlumeLength = 6f;
        public float PlumeWidth = 1.2f;
        public float MissilePlumeLength = 2.5f;
        public float MissilePlumeWidth = 0.4f;
        public float PlumeTurbulence = 0.65f;

        public RenderTexture Texture => _texture;
        public bool IsActive => _active && _texture != null;
        public int PlumeCount => _lastPlumeCount;
        public int MissilePlumeCount => _lastMissilePlumeCount;
        public int MissileCandidates => _lastMissileCandidates;
        public int MissileEngines => _lastMissileEngines;
        public float LastBuildMs => _lastBuildMs;
        public float LastDrawMs => _lastDrawMs;

        public ThermalPlumeRenderer(Action<string> log = null)
        {
            _log = log;
            _commandBuffer.name = "PilotVisionThermalPlume";
        }

        public void Ensure(Shader shader)
        {
            if (_shader != shader)
            {
                _shader = shader;
                if (_material != null)
                {
                    UnityEngine.Object.Destroy(_material);
                    _material = null;
                }
            }

            if (_shader != null && _material == null)
            {
                _material = new Material(_shader)
                {
                    name = "PilotVisionThermalPlumeMaterial",
                    hideFlags = HideFlags.DontSave
                };
            }
        }

        public void Update(
            Camera camera,
            RenderTexture feedTexture,
            float resolutionScale,
            float maxRange,
            Aircraft localAircraft,
            bool enabled)
        {
            _camera = camera;
            _maxRange = Mathf.Max(500f, maxRange);
            LocalAircraft = localAircraft;
            _enabled = enabled;
            if (!enabled ||
                camera == null ||
                feedTexture == null ||
                _material == null)
            {
                _active = false;
                _lastPlumeCount = 0;
                _lastMissilePlumeCount = 0;
                _lastMissileCandidates = 0;
                _lastMissileEngines = 0;
                return;
            }

            EnsureTexture(feedTexture, resolutionScale);
            float now = Time.unscaledTime;
            if (now >= _nextScan)
            {
                _nextScan = now + 0.5f;
                ScanPlumes(camera);
            }

            BuildMesh(camera);
            _active = _lastPlumeCount > 0;
        }

        public void Render()
        {
            if (!IsActive || _mesh == null || _material == null)
            {
                return;
            }

            long started = Stopwatch.GetTimestamp();
            Matrix4x4 viewProjection =
                GL.GetGPUProjectionMatrix(
                    _camera.projectionMatrix,
                    true) *
                _camera.worldToCameraMatrix;
            _material.SetMatrix(
                PilotVisionGlobals.ThermalPlumeVP,
                viewProjection);
            _material.SetFloat(
                PilotVisionGlobals.ThermalPlumeOpacity,
                Mathf.Clamp01(PlumeOpacity));
            _material.SetFloat(
                PilotVisionGlobals.ThermalPlumeTurbulence,
                Mathf.Clamp01(PlumeTurbulence));

            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(
                true,
                true,
                Color.black,
                MaskDepthPrefill.FarDepth);
            if (!MaskDepthPrefill.Prefill(
                    _commandBuffer,
                    _texture))
            {
                _commandBuffer.Clear();
                _commandBuffer.SetRenderTarget(_texture);
                _commandBuffer.ClearRenderTarget(
                    true,
                    true,
                    Color.black,
                    MaskDepthPrefill.FarDepth);
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                _commandBuffer.Clear();
                return;
            }

            _commandBuffer.DrawMesh(
                _mesh,
                Matrix4x4.identity,
                _material,
                0,
                0);
            Shader.SetGlobalVector(
                PilotVisionGlobals.MaskSize,
                new Vector4(
                    1f / Mathf.Max(1, _texture.width),
                    1f / Mathf.Max(1, _texture.height),
                    _texture.width,
                    _texture.height));
            Graphics.ExecuteCommandBuffer(_commandBuffer);
            _lastDrawMs = ElapsedMs(started);
        }

        public float PlumeOpacity = 0.85f;

        public void SetActive(bool active)
        {
            _enabled = active;
            if (!active)
            {
                _active = false;
                _lastPlumeCount = 0;
                _lastMissilePlumeCount = 0;
                _lastMissileCandidates = 0;
                _lastMissileEngines = 0;
            }
        }

        private void ScanPlumes(Camera camera)
        {
            _plumes.Clear();
            _lastMissilePlumeCount = 0;
            _lastMissileCandidates = 0;
            _lastMissileEngines = 0;

            // Missiles are short-lived; scan them first so a busy
            // afterburner scene cannot crowd out their plumes.
            Missile[] missiles =
                UnityEngine.Object.FindObjectsByType<Missile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < missiles.Length; i++)
            {
                Missile missile = missiles[i];
                if (missile == null ||
                    !missile.gameObject.activeInHierarchy ||
                    missile.disabled)
                {
                    continue;
                }

                _lastMissileCandidates++;
                bool engineOn = false;
                float remainingBurn = 0f;
                try
                {
                    engineOn = missile.EngineOn();
                    remainingBurn = missile.GetRemainingBurnTime();
                }
                catch
                {
                    engineOn = false;
                    remainingBurn = 0f;
                }

                if (engineOn || remainingBurn > 0.05f)
                {
                    _lastMissileEngines++;
                }

                float sinceSpawn = missile.timeSinceSpawn;
                bool motorPlume = engineOn ||
                                  remainingBurn > 0.05f;
                if (!motorPlume && sinceSpawn > 6f)
                {
                    // Let the motor plume linger briefly after burnout;
                    // the smoke trail remains native smoke.
                    continue;
                }

                float distance = Vector3.Distance(
                    camera.transform.position,
                    missile.transform.position);
                if (distance > _maxRange + missile.maxRadius)
                {
                    continue;
                }

                Vector3 forward = missile.transform.forward;
                Vector3 start = missile.transform.position -
                                forward * Mathf.Max(
                                    0.4f,
                                    missile.maxRadius * 0.35f);
                if (!IsVisible(camera, start, missile))
                {
                    continue;
                }

                float fade = 1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        _maxRange * 0.8f,
                        _maxRange,
                        distance));
                float burn = motorPlume
                    ? (engineOn
                        ? 1f
                        : Mathf.Clamp01(remainingBurn / 4f))
                    : Mathf.Clamp01(1f - sinceSpawn / 6f) * 0.5f;
                _plumes.Add(new Plume
                {
                    SourceUnit = missile,
                    Start = start,
                    Forward = -forward,
                    Amount = burn,
                    Length = Mathf.Max(
                        0.5f,
                        MissilePlumeLength * Mathf.Lerp(
                            0.75f,
                            1.25f,
                            burn)),
                    Width = Mathf.Max(
                        0.05f,
                        MissilePlumeWidth),
                    Fade = fade,
                    Heat = 0f,
                    BodyMask = false,
                    Missile = true
                });
                _lastMissilePlumeCount++;
                if (_plumes.Count >= MaxPlumes)
                {
                    return;
                }
            }

            Aircraft[] aircraft =
                UnityEngine.Object.FindObjectsByType<Aircraft>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < aircraft.Length; i++)
            {
                Aircraft candidate = aircraft[i];
                if (candidate == null ||
                    candidate == LocalAircraft ||
                    !candidate.gameObject.activeInHierarchy)
                {
                    continue;
                }

                float distance = Vector3.Distance(
                    camera.transform.position,
                    candidate.transform.position);
                if (distance > _maxRange + candidate.maxRadius)
                {
                    continue;
                }

                JetNozzle[] nozzles =
                    candidate.GetComponentsInChildren<JetNozzle>(true);
                for (int n = 0; n < nozzles.Length; n++)
                {
                    JetNozzle nozzle = nozzles[n];
                    if (nozzle == null)
                    {
                        continue;
                    }

                    float amount = GetAfterburnerAmount(nozzle);
                    if (amount <= 0.04f)
                    {
                        continue;
                    }

                    Transform direction = ThrustTransformField != null
                        ? ThrustTransformField.GetValue(nozzle)
                            as Transform
                        : null;
                    if (direction == null)
                    {
                        direction = nozzle.transform;
                    }

                    if (!IsVisible(
                            camera,
                            direction.position,
                            candidate))
                    {
                        continue;
                    }

                    Vector3 forward = direction.forward;
                    if (Vector3.Dot(
                            forward,
                            candidate.transform.forward) > 0f)
                    {
                        forward = -forward;
                    }

                    _plumes.Add(new Plume
                    {
                        SourceUnit = candidate,
                        Start = direction.position,
                        Forward = forward,
                        Amount = Mathf.Clamp01(amount),
                        Length = Mathf.Max(
                            1f,
                            PlumeLength * Mathf.Lerp(
                                0.65f,
                                1.8f,
                                Mathf.Clamp01(amount))),
                        Width = Mathf.Max(
                            0.1f,
                            PlumeWidth * Mathf.Lerp(
                                0.7f,
                                1.5f,
                                Mathf.Clamp01(amount))),
                        Fade = 1f - Mathf.SmoothStep(
                            0f,
                            1f,
                            Mathf.InverseLerp(
                                _maxRange * 0.8f,
                                _maxRange,
                                distance)),
                        Heat = Mathf.Max(
                            Mathf.Clamp01(amount) * 0.85f,
                            UnitHeatResolver != null
                                ? Mathf.Clamp01(
                                    UnitHeatResolver(candidate))
                                : 0f),
                        BodyMask = BodyMaskUnitFilter == null ||
                                   BodyMaskUnitFilter(candidate),
                        Missile = false
                    });
                    if (_plumes.Count >= MaxPlumes)
                    {
                        return;
                    }
                }
            }
        }

        private float GetAfterburnerAmount(JetNozzle nozzle)
        {
            float amount = 0f;
            if (AfterburnersField != null &&
                AfterburnerAmountField != null)
            {
                Array afterburners =
                    AfterburnersField.GetValue(nozzle) as Array;
                if (afterburners != null)
                {
                    for (int i = 0; i < afterburners.Length; i++)
                    {
                        object entry = afterburners.GetValue(i);
                        if (entry == null)
                        {
                            continue;
                        }

                        object value =
                            AfterburnerAmountField.GetValue(entry);
                        if (value is float)
                        {
                            amount = Mathf.Max(amount, (float)value);
                        }
                    }
                }
            }

            if (amount > 0.04f || IrSourceField == null)
            {
                return Mathf.Clamp01(amount);
            }

            // Fallback for aircraft mods whose afterburner array shape
            // differs: use the nozzle IR source between its dry and max
            // values.
            IRSource source = IrSourceField.GetValue(nozzle) as IRSource;
            if (source == null)
            {
                return 0f;
            }

            float min = nozzle.GetIRMin();
            float max = nozzle.GetIRMax();
            if (max <= min + 0.01f)
            {
                return 0f;
            }

            return Mathf.Clamp01(
                (source.intensity - min) / (max - min));
        }

        private bool IsVisible(
            Camera camera,
            Vector3 position,
            Unit sourceUnit)
        {
            Vector3 start = camera.transform.position +
                camera.transform.forward *
                (camera.nearClipPlane + 0.25f);
            float distance = Vector3.Distance(start, position);
            if (distance <= camera.nearClipPlane + 0.3f)
            {
                return true;
            }

            int mask = ~((1 << OwnAircraftIsolation.PanelLayer) |
                         (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                         (1 << OwnAircraftIsolation.FeedLayer) |
                         (1 << OwnAircraftIsolation.WorldOnlyLayer) |
                         (1 << 5));
            int hitCount = Physics.RaycastNonAlloc(
                start,
                (position - start) / Mathf.Max(distance, 0.0001f),
                _losHits,
                distance,
                mask,
                QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Unit nearestUnit = null;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _losHits[i];
                Unit hitUnit = hit.collider != null
                    ? hit.collider.GetComponentInParent<Unit>()
                    : null;
                if (hitUnit != null && hitUnit == LocalAircraft)
                {
                    continue;
                }

                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    nearestUnit = hitUnit;
                }
            }

            return nearestUnit == null ||
                   nearestUnit == sourceUnit ||
                   nearest >= distance - 1.5f;
        }

        private void BuildMesh(Camera camera)
        {
            long started = Stopwatch.GetTimestamp();
            _vertices.Clear();
            _uvs.Clear();
            _indices.Clear();
            _colors.Clear();
            _lastPlumeCount = Mathf.Min(
                _plumes.Count,
                MaxPlumes);
            if (_lastPlumeCount == 0)
            {
                _active = false;
                _lastBuildMs = ElapsedMs(started);
                return;
            }

            for (int p = 0; p < _lastPlumeCount; p++)
            {
                Plume plume = _plumes[p];
                if (plume == null ||
                    plume.Forward.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                Vector3 direction = plume.Forward;
                Vector3 side = Vector3.Cross(
                    direction,
                    camera.transform.forward);
                if (side.sqrMagnitude < 0.0001f)
                {
                    side = camera.transform.right;
                }

                side.Normalize();
                Vector3 side2 = Vector3.Cross(
                    direction,
                    side).normalized;
                AddRibbon(
                    plume.Start,
                    direction,
                    side,
                    plume.Length,
                    plume.Width,
                    plume.Fade,
                    plume.Heat,
                    plume.BodyMask);
                AddRibbon(
                    plume.Start,
                    direction,
                    side2,
                    plume.Length,
                    plume.Width * 0.75f,
                    plume.Fade,
                    plume.Heat,
                    plume.BodyMask);
            }

            if (_vertices.Count == 0)
            {
                _active = false;
                _lastBuildMs = ElapsedMs(started);
                return;
            }

            if (_mesh == null)
            {
                _mesh = new Mesh
                {
                    name = "PilotVisionThermalPlumeMesh",
                    hideFlags = HideFlags.DontSave,
                    indexFormat = IndexFormat.UInt16
                };
                _mesh.MarkDynamic();
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);
            _mesh.RecalculateBounds();
            _lastBuildMs = ElapsedMs(started);
        }

        private void AddRibbon(
            Vector3 start,
            Vector3 direction,
            Vector3 side,
            float length,
            float width,
            float fade,
            float heat,
            bool bodyMask)
        {
            byte alpha = (byte)Mathf.RoundToInt(
                Mathf.Clamp01(fade) * 255f);
            // R carries IR heat for the body-mask resolve; G marks
            // aircraft plumes so missiles never join the hull silhouette.
            Color32 color = new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(heat) * 255f),
                (byte)(bodyMask ? 255 : 0),
                0,
                alpha);
            int baseIndex = _vertices.Count;
            for (int i = 0; i <= RingCount; i++)
            {
                float t = i / (float)RingCount;
                Vector3 center = start + direction * (length * t);
                float taper = Mathf.Lerp(1f, 0.35f, t);
                Vector3 offset = side * (width * taper);
                _vertices.Add(center - offset);
                _vertices.Add(center + offset);
                _uvs.Add(new Vector2(0f, t));
                _uvs.Add(new Vector2(1f, t));
                _colors.Add(color);
                _colors.Add(color);
            }

            for (int i = 0; i < RingCount; i++)
            {
                int index = baseIndex + i * 2;
                _indices.Add(index);
                _indices.Add(index + 1);
                _indices.Add(index + 2);
                _indices.Add(index + 1);
                _indices.Add(index + 3);
                _indices.Add(index + 2);
            }
        }

        private void EnsureTexture(
            RenderTexture feedTexture,
            float resolutionScale)
        {
            float scale = Mathf.Clamp(resolutionScale, 0.25f, 1f);
            int width = Mathf.Max(
                64,
                Mathf.RoundToInt(feedTexture.width * scale * 0.5f));
            int height = Mathf.Max(
                64,
                Mathf.RoundToInt(feedTexture.height * scale * 0.5f));
            int largest = Mathf.Max(width, height);
            if (largest > MaskMaxDimension)
            {
                float cap = MaskMaxDimension / (float)largest;
                width = Mathf.Max(1, Mathf.RoundToInt(width * cap));
                height = Mathf.Max(1, Mathf.RoundToInt(height * cap));
            }

            if (_texture != null &&
                _texture.width == width &&
                _texture.height == height)
            {
                return;
            }

            ReleaseTexture();
            _texture = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.R8,
                RenderTextureReadWrite.Linear)
            {
                name = "PilotVisionThermalPlumeMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _texture.Create();
        }

        private void ReleaseTexture()
        {
            if (_texture == null)
            {
                return;
            }

            _texture.Release();
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        private static float ElapsedMs(long start)
        {
            return (float)(
                (Stopwatch.GetTimestamp() - start) * 1000.0 /
                Stopwatch.Frequency);
        }

        public void Dispose()
        {
            ReleaseTexture();
            if (_mesh != null)
            {
                UnityEngine.Object.Destroy(_mesh);
                _mesh = null;
            }

            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            _shader = null;
            _camera = null;
            _plumes.Clear();
            try
            {
                _commandBuffer.Release();
            }
            catch
            {
            }
        }
    }
}
