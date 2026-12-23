using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class ThermalMaskRenderer
    {
        private const float RendererRefreshInterval = 5f;
        private const int MaxRenderersPerUnit = 512;
        private const int MaxTotalRenderers = 2048;
        private const int MaxMaskDimension = 1024;
        private const int MaxInstancesPerBatch = 1023;
        private const string ThermalInstancedHeatKeyword =
            "STA_INSTANCED_HEAT";

        private static readonly int ThermalInstancingVersionId =
            Shader.PropertyToID(
                "_PilotVisionThermalInstancingVersion");

        private struct BatchKey : IEquatable<BatchKey>
        {
            public Mesh Mesh;
            public int Submesh;
            public int Pass;

            public bool Equals(BatchKey other)
            {
                return ReferenceEquals(Mesh, other.Mesh) &&
                       Submesh == other.Submesh &&
                       Pass == other.Pass;
            }

            public override bool Equals(object obj)
            {
                return obj is BatchKey && Equals((BatchKey)obj);
            }

            public override int GetHashCode()
            {
                int hash = ReferenceEquals(Mesh, null)
                    ? 0
                    : Mesh.GetHashCode();
                hash = (hash * 397) ^ Submesh;
                hash = (hash * 397) ^ Pass;
                return hash;
            }
        }

        private sealed class HeatBatch
        {
            public readonly List<Matrix4x4> Matrices =
                new List<Matrix4x4>(64);
            public readonly List<float> Heats =
                new List<float>(64);
            public bool Active;
        }

        private readonly List<Unit> _units = new List<Unit>();
        private readonly List<float> _unitIntensities = new List<float>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<int> _rendererUnitIndices = new List<int>();
        private readonly List<int> _rendererSubmeshCounts = new List<int>();
        private readonly List<Mesh> _rendererMeshes = new List<Mesh>();
        private readonly List<bool> _rendererInstancedEligible =
            new List<bool>();
        private readonly List<float> _rendererHeatScales = new List<float>();
        private readonly List<bool> _rendererHotExhaust = new List<bool>();
        private readonly List<Material> _materialScratch =
            new List<Material>(8);
        private readonly List<Renderer> _candidateRenderers =
            new List<Renderer>();
        private readonly List<Renderer> _drawRenderers =
            new List<Renderer>();
        private readonly List<int> _drawRendererIndices =
            new List<int>();
        private readonly List<float> _drawIntensities =
            new List<float>();
        private readonly HashSet<Renderer> _rendererSet =
            new HashSet<Renderer>();
        private readonly CommandBuffer _commandBuffer =
            new CommandBuffer();
        private readonly List<uint> _signatureIds = new List<uint>(64);
        private readonly Dictionary<PersistentID, float> _intensityLookup =
            new Dictionary<PersistentID, float>();
        private readonly Dictionary<BatchKey, HeatBatch> _batches =
            new Dictionary<BatchKey, HeatBatch>();
        private readonly List<BatchKey> _activeBatchKeys =
            new List<BatchKey>();
        private readonly List<HeatBatch> _batchPool =
            new List<HeatBatch>();
        private readonly List<MaterialPropertyBlock> _batchBlocks =
            new List<MaterialPropertyBlock>();
        private readonly Matrix4x4[] _matrixScratch =
            new Matrix4x4[MaxInstancesPerBatch];
        private int _batchBlockIndex;

        private Shader _shader;
        private Material _material;
        private Material _instancedMaterial;
        private RenderTexture _texture;
        private Camera _camera;
        private bool _active;
        private bool _hasMaskViewProjection;
        private Matrix4x4 _maskViewProjection;
        private float _nextRendererRefresh;
        private ulong _signature;
        private bool _instancingChecked;
        private bool _instancingSupported;
        private bool _maskDirty;
        private int _lastBatchCount;
        private int _lastDrawCommands;
        private int _hotExhaustRendererCount;
        private float _lastMinIntensity;
        private float _lastMaxIntensity;
        private int _lastIntensityCount;
        private int _lastDrawnRenderers;
        private int _lastDrawnParts;
        private int _lastUnitCount;
        private int _lastPartCount;
        private int _lastHierarchyRenderers;
        private int _lastSkippedHull;
        private int _lastSkippedLayer;
        private int _lastSkippedCameraLayer;
        private int _lastSkippedCollisionProxy;
        private int _lastSkippedDuplicate;
        private int _lastSkippedOtherUnit;
        private int _lastCappedRenderers;
        private int _lastCappedUnits;
        private int _lastCameraLayerUnits;
        private int _lastDuplicateUnits;
        private int _lastHotExhaustRenderers;
        private readonly List<string> _lastUnitDiagnostics =
            new List<string>();
        private string _lastRendererNames = "none";
        private float _nextDiagnosticLog;

        public ThermalMaskRenderer()
        {
            _commandBuffer.name = "PilotVisionThermalMask";
        }

        public RenderTexture Texture => _texture;
        public Mesh AfterburnerPlumeMesh;
        public bool IsActive =>
            _active &&
            _texture != null &&
            _texture.IsCreated() &&
            _lastDrawnRenderers > 0;
        public int RendererCount => _renderers.Count;
        public int LastDrawnRenderers => _lastDrawnRenderers;
        public int LastDrawnParts => _lastDrawnParts;
        public bool HasHeatChannel =>
            _texture != null &&
            (_texture.format == RenderTextureFormat.RG16 ||
             _texture.format == RenderTextureFormat.ARGB32);
        public string MaskFormat =>
            _texture != null ? _texture.format.ToString() : "none";
        public float LastMinIntensity => _lastMinIntensity;
        public float LastMaxIntensity => _lastMaxIntensity;
        public int LastIntensityCount => _lastIntensityCount;
        public int LastUnitCount => _lastUnitCount;
        public int LastPartCount => _lastPartCount;
        public int LastHierarchyRenderers => _lastHierarchyRenderers;
        public int LastSkippedHull => _lastSkippedHull;
        public int LastSkippedLayer => _lastSkippedLayer;
        public int LastSkippedCameraLayer => _lastSkippedCameraLayer;
        public int LastSkippedCollisionProxy => _lastSkippedCollisionProxy;
        public int LastSkippedDuplicate => _lastSkippedDuplicate;
        public int LastSkippedOtherUnit => _lastSkippedOtherUnit;
        public int LastCappedRenderers => _lastCappedRenderers;
        public int LastCappedUnits => _lastCappedUnits;
        public int LastCameraLayerUnits => _lastCameraLayerUnits;
        public int LastDuplicateUnits => _lastDuplicateUnits;
        public int LastHotExhaustRenderers => _lastHotExhaustRenderers;
        public int LastBatchCount => _lastBatchCount;
        public int LastDrawCommands => _lastDrawCommands;
        public bool InstancingEnabled => _instancingSupported;
        public string LastUnitDiagnostics =>
            _lastUnitDiagnostics.Count > 0
                ? string.Join(" | ", _lastUnitDiagnostics)
                : "none";
        public string LastRendererNames => _lastRendererNames;

        public bool DiagnosticLog;
        public Action<string> Log;
        public float BodyPartGradient = 0.5f;
        public float GroundMinimumIntensity = 0f;

        public void Ensure(Shader shader)
        {
            if (_shader != shader)
            {
                _shader = shader;
                DisposeMaterial();
            }

            if (_shader != null && _material == null)
            {
                _material = new Material(_shader)
                {
                    name = "PilotVisionThermalMaskMaterial",
                    hideFlags = HideFlags.DontSave
                };
                _instancingChecked = false;
            }

            EnsureInstancingSupport();
        }

        private void EnsureInstancingSupport()
        {
            if (_instancingChecked ||
                _material == null ||
                _shader == null)
            {
                return;
            }

            _instancingChecked = true;
            bool platformSupported = SystemInfo.supportsInstancing;
            bool shaderSupported = _shader.isSupported;
            bool markerPresent =
                _material.HasProperty(ThermalInstancingVersionId);
            _instancingSupported =
                platformSupported && shaderSupported && markerPresent;
            if (!_instancingSupported)
            {
                if (Log != null)
                {
                    Log(
                        "Thermal mask: GPU instancing unavailable (" +
                        (!platformSupported
                            ? "platform"
                            : !shaderSupported
                                ? "shader unsupported"
                                : "old shader bundle") +
                        "); using per-renderer fallback.");
                }

                return;
            }

            if (_instancedMaterial == null)
            {
                // The keyword variant reads _PilotVisionThermalMaskIntensity
                // from the per-instance property buffer. The plain material
                // keeps using the global float for DrawRenderer fallbacks.
                _instancedMaterial = new Material(_shader)
                {
                    name = "PilotVisionThermalMaskInstancedMaterial",
                    hideFlags = HideFlags.DontSave
                };
                _instancedMaterial.EnableKeyword(
                    ThermalInstancedHeatKeyword);
                _instancedMaterial.enableInstancing = true;
            }
        }

        public void Update(
            Camera camera,
            RenderTexture feedTexture,
            float resolutionScale,
            List<Unit> units,
            List<float> intensities,
            bool enabled)
        {
            _camera = camera;
            EnsureTexture(feedTexture, resolutionScale);

            bool baseValid =
                enabled &&
                camera != null &&
                feedTexture != null &&
                _material != null &&
                _texture != null;
            if (!baseValid)
            {
                _active = false;
                ClearUnitState();
                ClearMaskTexture();
                return;
            }

            if (units == null || units.Count == 0)
            {
                ClearUnitState();
                _active = false;
                return;
            }

            ulong signature = BuildSignature(units);
            if (signature != _signature)
            {
                _signature = signature;
                _units.Clear();
                _units.AddRange(units);
                RebuildRenderers();
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
            }
            else if (Time.unscaledTime >= _nextRendererRefresh)
            {
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
                RebuildRenderers();
            }

            UpdateUnitIntensities(units, intensities);
            _active = _renderers.Count > 0;
        }

        private void ClearUnitState()
        {
            _units.Clear();
            _unitIntensities.Clear();
            _renderers.Clear();
            _rendererUnitIndices.Clear();
            _lastMinIntensity = 0f;
            _lastMaxIntensity = 0f;
            _lastIntensityCount = 0;
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _rendererHeatScales.Clear();
            _rendererHotExhaust.Clear();
            _rendererSet.Clear();
            _candidateRenderers.Clear();
            _signatureIds.Clear();
            _intensityLookup.Clear();
            ClearBatches();
            _lastUnitCount = 0;
            _lastPartCount = 0;
            _lastHierarchyRenderers = 0;
            _lastSkippedHull = 0;
            _lastSkippedLayer = 0;
            _lastSkippedCameraLayer = 0;
            _lastSkippedCollisionProxy = 0;
            _lastSkippedDuplicate = 0;
            _lastSkippedOtherUnit = 0;
            _lastCappedRenderers = 0;
            _lastCappedUnits = 0;
            _lastCameraLayerUnits = 0;
            _lastDuplicateUnits = 0;
            _lastHotExhaustRenderers = 0;
            _hotExhaustRendererCount = 0;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;
            _lastUnitDiagnostics.Clear();
            _lastRendererNames = "none";
            _lastDrawnRenderers = 0;
            _lastDrawnParts = 0;
            _signature = 0UL;
        }

        private void UpdateUnitIntensities(
            List<Unit> units,
            List<float> intensities)
        {
            _intensityLookup.Clear();
            if (units != null && intensities != null)
            {
                int count = Mathf.Min(units.Count, intensities.Count);
                for (int i = 0; i < count; i++)
                {
                    Unit unit = units[i];
                    if (unit != null)
                    {
                        _intensityLookup[unit.persistentID] =
                            intensities[i];
                    }
                }
            }

            // _units keeps a stable order while membership is unchanged, so
            // a distance reorder never invalidates _rendererUnitIndices.
            _unitIntensities.Clear();
            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                float intensity;
                if (unit == null ||
                    !_intensityLookup.TryGetValue(
                        unit.persistentID,
                        out intensity))
                {
                    intensity = 1f;
                }

                _unitIntensities.Add(intensity);
            }
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (!active)
            {
                AfterburnerPlumeMesh = null;
                ClearMaskTexture();
            }
        }

        private void ClearMaskTexture()
        {
            if (_texture == null ||
                !_texture.IsCreated() ||
                !_maskDirty)
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;
            try
            {
                _commandBuffer.Clear();
                _commandBuffer.SetRenderTarget(_texture);
                _commandBuffer.ClearRenderTarget(
                    true,
                    true,
                    Color.black,
                    MaskDepthPrefill.FarDepth);
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                _maskDirty = false;
            }
            catch (Exception)
            {
            }
            finally
            {
                _commandBuffer.Clear();
                RenderTexture.active = previous;
            }
        }

        public void SetBuildProjection(Matrix4x4 viewProjection)
        {
            _hasMaskViewProjection =
                viewProjection != default(Matrix4x4);
            if (_hasMaskViewProjection)
            {
                _maskViewProjection = viewProjection;
            }
        }

        public void Reset()
        {
            _active = false;
            AfterburnerPlumeMesh = null;
            _renderers.Clear();
            _rendererUnitIndices.Clear();
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _rendererHeatScales.Clear();
            _rendererHotExhaust.Clear();
            _rendererSet.Clear();
            _candidateRenderers.Clear();
            _materialScratch.Clear();
            _units.Clear();
            _unitIntensities.Clear();
            _signatureIds.Clear();
            _intensityLookup.Clear();
            ClearBatches();
            _signature = 0UL;
            _hotExhaustRendererCount = 0;
            _lastHotExhaustRenderers = 0;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;
            _batchBlockIndex = 0;
            ClearMaskTexture();
            _texture?.Release();
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
            _maskDirty = false;
        }

        public void Render()
        {
            _lastDrawnRenderers = 0;
            _lastDrawnParts = 0;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;
            _batchBlockIndex = 0;
            if (!_active ||
                _camera == null ||
                _texture == null ||
                !_texture.IsCreated() ||
                _material == null ||
                _renderers.Count == 0)
            {
                _active = false;
                ClearMaskTexture();
                return;
            }

            Matrix4x4 maskViewProjection = _hasMaskViewProjection
                ? _maskViewProjection
                : GL.GetGPUProjectionMatrix(_camera.projectionMatrix, true) *
                  _camera.worldToCameraMatrix;
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            _material.SetMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            if (_instancedMaterial != null)
            {
                _instancedMaterial.SetMatrix(
                    PilotVisionGlobals.TargetMaskVP,
                    maskViewProjection);
            }

            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(
                true,
                true,
                Color.black,
                MaskDepthPrefill.FarDepth);
            _lastMinIntensity = 1f;
            _lastMaxIntensity = 0f;
            _lastIntensityCount = 0;
            _drawRenderers.Clear();
            _drawRendererIndices.Clear();
            _drawIntensities.Clear();
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                int unitIndex = i < _rendererUnitIndices.Count
                    ? _rendererUnitIndices[i]
                    : -1;
                float intensity = 1f;
                if (unitIndex >= 0 &&
                    unitIndex < _unitIntensities.Count)
                {
                    intensity = Mathf.Clamp01(
                        _unitIntensities[unitIndex]);
                }

                if (i < _rendererHeatScales.Count)
                {
                    float gradient = Mathf.Clamp01(
                        BodyPartGradient * 2f);
                    float scale = Mathf.Lerp(
                        1f,
                        _rendererHeatScales[i],
                        gradient);
                    intensity = Mathf.Clamp01(intensity * scale);
                }

                if (GroundMinimumIntensity > 0f &&
                    unitIndex >= 0 &&
                    unitIndex < _units.Count &&
                    _units[unitIndex] is GroundVehicle)
                {
                    // Idle ground vehicles otherwise fall below the
                    // silhouette fill ramp and render as contour only.
                    intensity = Mathf.Max(
                        intensity,
                        Mathf.Clamp01(GroundMinimumIntensity));
                }

                if (intensity <= 0.0001f)
                {
                    continue;
                }

                if (intensity < _lastMinIntensity)
                {
                    _lastMinIntensity = intensity;
                }

                if (intensity > _lastMaxIntensity)
                {
                    _lastMaxIntensity = intensity;
                }

                _lastIntensityCount++;
                _drawRenderers.Add(renderer);
                _drawRendererIndices.Add(i);
                _drawIntensities.Add(intensity);
            }

            // Pass 0 writes a target-local depth buffer. Pass 1 fills only
            // fragments matching the nearest exterior surface, so internal
            // bays, nozzles, and gear cannot paint through the hull.
            // Older single-pass bundles fall back to their body pass.
            int passCount = _material.passCount;
            bool twoPassMask = passCount >= 3;
            int bodyPass = twoPassMask ? 1 : 0;
            int hotPass = twoPassMask ? 2 : 1;
            bool instancing =
                _instancingSupported && _instancedMaterial != null;
            if (twoPassMask)
            {
                if (instancing)
                {
                    _activeBatchKeys.Clear();
                    for (int i = 0; i < _drawRenderers.Count; i++)
                    {
                        Renderer renderer = _drawRenderers[i];
                        int rendererIndex = _drawRendererIndices[i];
                        int submeshes = GetSubmeshCount(rendererIndex);
                        if (submeshes <= 0)
                        {
                            continue;
                        }

                        Mesh mesh;
                        if (TryGetInstancedMesh(
                                rendererIndex,
                                renderer,
                                out mesh))
                        {
                            Matrix4x4 matrix =
                                renderer.localToWorldMatrix;
                            for (int submesh = 0;
                                 submesh < submeshes;
                                 submesh++)
                            {
                                AppendBatch(
                                    new BatchKey
                                    {
                                        Mesh = mesh,
                                        Submesh = submesh,
                                        Pass = 0
                                    },
                                    matrix,
                                    0f);
                            }
                        }
                        else
                        {
                            DrawFallback(renderer, submeshes, 0);
                        }
                    }

                    FlushBatches();
                }
                else
                {
                    for (int i = 0; i < _drawRenderers.Count; i++)
                    {
                        DrawFallback(
                            _drawRenderers[i],
                            GetSubmeshCount(
                                _drawRendererIndices[i]),
                            0);
                    }
                }
            }

            if (instancing)
            {
                _activeBatchKeys.Clear();
                for (int i = 0; i < _drawRenderers.Count; i++)
                {
                    Renderer renderer = _drawRenderers[i];
                    int rendererIndex = _drawRendererIndices[i];
                    int submeshes = GetSubmeshCount(rendererIndex);
                    if (submeshes <= 0)
                    {
                        continue;
                    }

                    float intensity = _drawIntensities[i];
                    Mesh mesh;
                    if (TryGetInstancedMesh(
                            rendererIndex,
                            renderer,
                            out mesh))
                    {
                        Matrix4x4 matrix = renderer.localToWorldMatrix;
                        for (int submesh = 0;
                             submesh < submeshes;
                             submesh++)
                        {
                            AppendBatch(
                                new BatchKey
                                {
                                    Mesh = mesh,
                                    Submesh = submesh,
                                    Pass = bodyPass
                                },
                                matrix,
                                intensity);
                        }
                    }
                    else
                    {
                        _commandBuffer.SetGlobalFloat(
                            PilotVisionGlobals.ThermalMaskIntensity,
                            intensity);
                        DrawFallback(renderer, submeshes, bodyPass);
                    }

                    _lastDrawnRenderers++;
                    _lastDrawnParts += submeshes;
                }

                FlushBatches();
            }
            else
            {
                for (int i = 0; i < _drawRenderers.Count; i++)
                {
                    Renderer renderer = _drawRenderers[i];
                    int submeshes = GetSubmeshCount(
                        _drawRendererIndices[i]);
                    if (submeshes <= 0)
                    {
                        continue;
                    }

                    _commandBuffer.SetGlobalFloat(
                        PilotVisionGlobals.ThermalMaskIntensity,
                        _drawIntensities[i]);
                    DrawFallback(renderer, submeshes, bodyPass);
                    _lastDrawnRenderers++;
                    _lastDrawnParts += submeshes;
                }
            }

            // Rear-view hot exhaust pass. This is a cheap third draw
            // pass for nozzle/exhaust/afterburner meshes only. It lets the
            // visible exhaust contour beat the large nacelle mesh without
            // letting nozzles paint through the aircraft from the front.
            // preserveParts is false today, so the list is empty and the
            // whole loop is skipped; it stays functional if re-enabled.
            if (_hotExhaustRendererCount > 0 && passCount > hotPass)
            {
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (i >= _rendererHotExhaust.Count ||
                        !_rendererHotExhaust[i])
                    {
                        continue;
                    }

                    Renderer renderer = _renderers[i];
                    if (renderer == null ||
                        !renderer.enabled ||
                        !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int unitIndex = i < _rendererUnitIndices.Count
                        ? _rendererUnitIndices[i]
                        : -1;
                    if (unitIndex < 0 ||
                        unitIndex >= _units.Count ||
                        unitIndex >= _unitIntensities.Count ||
                        _unitIntensities[unitIndex] <= 0.01f)
                    {
                        continue;
                    }

                    Unit unit = _units[unitIndex];
                    if (!IsRearView(unit))
                    {
                        continue;
                    }

                    _commandBuffer.SetGlobalFloat(
                        PilotVisionGlobals.ThermalMaskIntensity,
                        1f);
                    int submeshes = GetSubmeshCount(i);
                    DrawFallback(renderer, submeshes, hotPass);
                    if (submeshes > 0)
                    {
                        _lastDrawnRenderers++;
                        _lastDrawnParts += submeshes;
                    }
                }
            }

            if (AfterburnerPlumeMesh != null &&
                _lastIntensityCount > 0 &&
                passCount > 3)
            {
                _commandBuffer.DrawMesh(
                    AfterburnerPlumeMesh,
                    Matrix4x4.identity,
                    _material,
                    0,
                    3);
                _lastDrawnRenderers++;
                _lastDrawnParts++;
            }

            if (_lastIntensityCount == 0)
            {
                _lastMinIntensity = 0f;
            }

            Vector4 maskSize = new Vector4(
                1f / Mathf.Max(1, _texture.width),
                1f / Mathf.Max(1, _texture.height),
                _texture.width,
                _texture.height);
            Shader.SetGlobalVector(
                PilotVisionGlobals.MaskSize,
                maskSize);
            Shader.SetGlobalVector(
                PilotVisionGlobals.ThermalMaskSize,
                maskSize);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskHeatOnly,
                HasHeatChannel ? 0f : 1f);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                _maskDirty = _lastDrawnRenderers > 0;
            }
            catch (Exception)
            {
                _active = false;
                _maskDirty = true;
            }
            RenderTexture.active = previous;

            if (_lastDrawnRenderers <= 0)
            {
                _lastMinIntensity = 0f;
                _lastMaxIntensity = 0f;
                _active = false;
            }
        }

        private int GetSubmeshCount(int index)
        {
            return index >= 0 && index < _rendererSubmeshCounts.Count
                ? _rendererSubmeshCounts[index]
                : 0;
        }

        private bool TryGetInstancedMesh(
            int index,
            Renderer renderer,
            out Mesh mesh)
        {
            mesh = null;
            if (!_instancingSupported ||
                _instancedMaterial == null ||
                renderer == null ||
                renderer.forceRenderingOff ||
                index < 0 ||
                index >= _rendererMeshes.Count ||
                index >= _rendererInstancedEligible.Count ||
                !_rendererInstancedEligible[index])
            {
                return false;
            }

            mesh = _rendererMeshes[index];
            return mesh != null;
        }

        private void DrawFallback(
            Renderer renderer,
            int submeshes,
            int pass)
        {
            if (renderer == null || submeshes <= 0)
            {
                return;
            }

            for (int submesh = 0; submesh < submeshes; submesh++)
            {
                _commandBuffer.DrawRenderer(
                    renderer,
                    _material,
                    submesh,
                    pass);
                _lastDrawCommands++;
            }
        }

        private void ClearBatches()
        {
            _activeBatchKeys.Clear();
            foreach (HeatBatch batch in _batches.Values)
            {
                batch.Active = false;
                batch.Matrices.Clear();
                batch.Heats.Clear();
                _batchPool.Add(batch);
            }

            _batches.Clear();
        }

        private void AppendBatch(
            BatchKey key,
            Matrix4x4 matrix,
            float heat)
        {
            HeatBatch batch;
            if (!_batches.TryGetValue(key, out batch))
            {
                int poolCount = _batchPool.Count;
                if (poolCount > 0)
                {
                    batch = _batchPool[poolCount - 1];
                    _batchPool.RemoveAt(poolCount - 1);
                }
                else
                {
                    batch = new HeatBatch();
                }

                _batches.Add(key, batch);
            }

            if (!batch.Active)
            {
                batch.Active = true;
                batch.Matrices.Clear();
                batch.Heats.Clear();
                _activeBatchKeys.Add(key);
            }

            batch.Matrices.Add(matrix);
            batch.Heats.Add(heat);
            if (batch.Matrices.Count >= MaxInstancesPerBatch)
            {
                DrawBatch(key, batch);
                batch.Matrices.Clear();
                batch.Heats.Clear();
            }
        }

        private void FlushBatches()
        {
            for (int i = 0; i < _activeBatchKeys.Count; i++)
            {
                BatchKey key = _activeBatchKeys[i];
                HeatBatch batch;
                if (_batches.TryGetValue(key, out batch))
                {
                    DrawBatch(key, batch);
                    batch.Matrices.Clear();
                    batch.Heats.Clear();
                    batch.Active = false;
                }
            }

            _activeBatchKeys.Clear();
        }

        private void DrawBatch(BatchKey key, HeatBatch batch)
        {
            int count = batch.Matrices.Count;
            if (count <= 0 ||
                key.Mesh == null ||
                _instancedMaterial == null)
            {
                return;
            }

            // A fresh property block is used for each recorded command so a
            // reused command buffer can never see a later batch's heat.
            MaterialPropertyBlock block = GetBatchBlock();
            block.Clear();
            block.SetFloatArray(
                PilotVisionGlobals.ThermalMaskIntensity,
                batch.Heats);
            batch.Matrices.CopyTo(_matrixScratch);
            // Safety net for an unexpectedly stripped per-instance keyword
            // variant: the instanced material then reads this global, so
            // instances still get a full-intensity fill instead of a stale
            // fallback renderer's heat. The keyword variant ignores it.
            _commandBuffer.SetGlobalFloat(
                PilotVisionGlobals.ThermalMaskIntensity,
                1f);
            _commandBuffer.DrawMeshInstanced(
                key.Mesh,
                key.Submesh,
                _instancedMaterial,
                key.Pass,
                _matrixScratch,
                count,
                block);
            _lastBatchCount++;
            _lastDrawCommands++;
        }

        private MaterialPropertyBlock GetBatchBlock()
        {
            if (_batchBlockIndex < _batchBlocks.Count)
            {
                return _batchBlocks[_batchBlockIndex++];
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            _batchBlocks.Add(block);
            _batchBlockIndex++;
            return block;
        }

        private bool IsRearView(Unit unit)
        {
            if (unit == null ||
                unit.transform == null ||
                _camera == null)
            {
                return false;
            }

            Vector3 toCamera =
                _camera.transform.position - unit.transform.position;
            if (toCamera.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            return Vector3.Dot(
                unit.transform.forward,
                toCamera.normalized) < 0.25f;
        }

        public void Dispose()
        {
            ReleaseTexture();
            DisposeMaterial();
            _units.Clear();
            _unitIntensities.Clear();
            _renderers.Clear();
            _rendererUnitIndices.Clear();
            _lastMinIntensity = 0f;
            _lastMaxIntensity = 0f;
            _lastIntensityCount = 0;
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _rendererHeatScales.Clear();
            _rendererHotExhaust.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _materialScratch.Clear();
            _signatureIds.Clear();
            _intensityLookup.Clear();
            ClearBatches();
            _batchBlocks.Clear();
            _batchBlockIndex = 0;
            _shader = null;
            _camera = null;
            _active = false;
            _signature = 0UL;
            _hotExhaustRendererCount = 0;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;

            try
            {
                _commandBuffer.Release();
            }
            catch
            {
            }
        }

        private void RebuildRenderers()
        {
            _renderers.Clear();
            _rendererUnitIndices.Clear();
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _rendererHeatScales.Clear();
            _rendererHotExhaust.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            ClearBatches();
            _lastUnitCount = _units.Count;
            _lastPartCount = 0;
            _lastHierarchyRenderers = 0;
            _lastSkippedHull = 0;
            _lastSkippedLayer = 0;
            _lastSkippedCameraLayer = 0;
            _lastSkippedCollisionProxy = 0;
            _lastSkippedDuplicate = 0;
            _lastSkippedOtherUnit = 0;
            _lastCappedRenderers = 0;
            _lastCappedUnits = 0;
            _lastCameraLayerUnits = 0;
            _lastDuplicateUnits = 0;
            _lastUnitDiagnostics.Clear();
            _lastHotExhaustRenderers = 0;
            _hotExhaustRendererCount = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit == null)
                {
                    continue;
                }

                int remaining = MaxTotalRenderers - _renderers.Count;
                if (remaining <= 0)
                {
                    _lastCappedRenderers++;
                    break;
                }

                // Reserve budget for later units instead of letting one
                // carrier/large ship consume the entire 2048 renderer cap.
                int remainingUnits = Mathf.Max(1, _units.Count - i);
                int perUnitBudget = Mathf.Clamp(
                    remaining / remainingUnits,
                    16,
                    MaxRenderersPerUnit);
                UnitMeshStats stats;
                UnitMeshCollector.CollectAndAppend(
                    unit,
                    _renderers,
                    _rendererSet,
                    _rendererUnitIndices,
                    i,
                    Mathf.Min(perUnitBudget, remaining),
                    _camera != null ? _camera.cullingMask : 0,
                    out stats,
                    true);

                _lastPartCount += stats.PartCount;
                _lastHierarchyRenderers += stats.HierarchyRenderers;
                _lastSkippedHull += stats.SkippedHull;
                _lastSkippedLayer += stats.SkippedLayer;
                _lastSkippedCameraLayer += stats.SkippedCameraLayer;
                _lastSkippedCollisionProxy +=
                    stats.SkippedCollisionProxy;
                _lastSkippedDuplicate += stats.SkippedDuplicate;
                _lastSkippedOtherUnit += stats.SkippedOtherUnit;
                _lastCappedRenderers += stats.Capped;
                if (stats.Capped > 0)
                {
                    _lastCappedUnits++;
                }

                if (stats.SkippedCameraLayer > 0)
                {
                    _lastCameraLayerUnits++;
                }

                if (stats.SkippedDuplicate > 0)
                {
                    _lastDuplicateUnits++;
                }

                if ((stats.Capped > 0 ||
                     stats.SkippedCameraLayer > 0 ||
                     stats.SkippedDuplicate > 0) &&
                    _lastUnitDiagnostics.Count < 8)
                {
                    string unitName = !string.IsNullOrEmpty(unit.unitName)
                        ? unit.unitName
                        : unit.name;
                    _lastUnitDiagnostics.Add(
                        unitName +
                        "(r=" + stats.UniqueRenderers +
                        ",p=" + stats.PartCount +
                        ",cap=" + stats.Capped +
                        ",cam=" + stats.SkippedCameraLayer +
                        ",dup=" + stats.SkippedDuplicate + ")");
                }
            }

            // Cache submesh counts and static-mesh instancing inputs once
            // per rebuild so the draw loop never allocates a
            // sharedMaterials copy. Renderers without submeshes are
            // dropped here instead of being tested every frame.
            int write = 0;
            for (int read = 0; read < _renderers.Count; read++)
            {
                Renderer renderer = _renderers[read];
                if (renderer == null)
                {
                    continue;
                }

                _materialScratch.Clear();
                renderer.GetSharedMaterials(_materialScratch);
                int submeshes = _materialScratch.Count;
                if (submeshes <= 0)
                {
                    continue;
                }

                int unitIndex = read < _rendererUnitIndices.Count
                    ? _rendererUnitIndices[read]
                    : -1;
                Mesh mesh = null;
                bool instancedEligible = false;
                if (renderer is MeshRenderer &&
                    !renderer.isPartOfStaticBatch)
                {
                    MeshFilter filter =
                        renderer.GetComponent<MeshFilter>();
                    if (filter != null)
                    {
                        mesh = filter.sharedMesh;
                        instancedEligible =
                            mesh != null &&
                            submeshes <= mesh.subMeshCount;
                    }
                }

                if (write != read)
                {
                    _renderers[write] = renderer;
                    if (write < _rendererUnitIndices.Count &&
                        read < _rendererUnitIndices.Count)
                    {
                        _rendererUnitIndices[write] = unitIndex;
                    }
                }

                _rendererSubmeshCounts.Add(submeshes);
                _rendererMeshes.Add(mesh);
                _rendererInstancedEligible.Add(instancedEligible);
                write++;
            }

            if (write < _renderers.Count)
            {
                _renderers.RemoveRange(
                    write,
                    _renderers.Count - write);
            }

            if (write < _rendererUnitIndices.Count)
            {
                _rendererUnitIndices.RemoveRange(
                    write,
                    _rendererUnitIndices.Count - write);
            }

            if (_renderers.Count == 0)
            {
                _lastRendererNames = "none";
                return;
            }

            for (int i = 0; i < _renderers.Count; i++)
            {
                // Aircraft and ships use one uniform signature across the
                // whole airframe. Only ground vehicles keep the legacy
                // per-part heat gradient so their silhouettes stay
                // unchanged.
                // Uniform heat per unit: one solid thermal block, not
                // per-part patches.
                bool preserveParts = false;
                bool hotExhaust = false;
                float heatScale = preserveParts
                    ? PartHeatScale(_renderers[i], out hotExhaust)
                    : 1f;
                _rendererHeatScales.Add(heatScale);
                _rendererHotExhaust.Add(hotExhaust);
                if (hotExhaust)
                {
                    _lastHotExhaustRenderers++;
                    _hotExhaustRendererCount++;
                }
            }

            // Draw cool parts first and hot parts last. The mask now uses
            // ZWrite On with ZTest LEqual, so internal engine casings that
            // are behind the skin fail depth instead of painting a round
            // blob through the fuselage. Visible nozzle, exhaust, and
            // afterburner flame meshes still define the hot contour.
            for (int i = 1; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                int unitIndex = _rendererUnitIndices.Count > i
                    ? _rendererUnitIndices[i]
                    : -1;
                int submeshes = _rendererSubmeshCounts[i];
                Mesh mesh = _rendererMeshes[i];
                bool instancedEligible =
                    _rendererInstancedEligible[i];
                float heatScale = _rendererHeatScales[i];
                bool hotExhaust = _rendererHotExhaust[i];
                int j = i - 1;
                while (j >= 0 &&
                       _rendererHeatScales[j] > heatScale)
                {
                    _renderers[j + 1] = _renderers[j];
                    if (_rendererUnitIndices.Count > j + 1)
                    {
                        _rendererUnitIndices[j + 1] =
                            _rendererUnitIndices[j];
                    }

                    _rendererSubmeshCounts[j + 1] =
                        _rendererSubmeshCounts[j];
                    _rendererMeshes[j + 1] = _rendererMeshes[j];
                    _rendererInstancedEligible[j + 1] =
                        _rendererInstancedEligible[j];
                    _rendererHeatScales[j + 1] =
                        _rendererHeatScales[j];
                    _rendererHotExhaust[j + 1] =
                        _rendererHotExhaust[j];
                    j--;
                }

                _renderers[j + 1] = renderer;
                if (_rendererUnitIndices.Count > j + 1)
                {
                    _rendererUnitIndices[j + 1] = unitIndex;
                }

                _rendererSubmeshCounts[j + 1] = submeshes;
                _rendererMeshes[j + 1] = mesh;
                _rendererInstancedEligible[j + 1] =
                    instancedEligible;
                _rendererHeatScales[j + 1] = heatScale;
                _rendererHotExhaust[j + 1] = hotExhaust;
            }

            int shown = Mathf.Min(_renderers.Count, 8);
            var builder = new System.Text.StringBuilder(160);
            for (int i = 0; i < shown; i++)
            {
                Renderer renderer = _renderers[i];
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(renderer.gameObject.name);
                builder.Append("(L");
                builder.Append(renderer.gameObject.layer);
                builder.Append(',');
                builder.Append(renderer is SkinnedMeshRenderer
                    ? "skinned"
                    : "mesh");
                builder.Append(renderer.enabled ? ",on)" : ",off)");
            }

            if (_renderers.Count > shown)
            {
                builder.Append(" +").Append(_renderers.Count - shown);
            }

            _lastRendererNames = builder.ToString();

            if (DiagnosticLog &&
                Log != null &&
                Time.unscaledTime >= _nextDiagnosticLog)
            {
                _nextDiagnosticLog = Time.unscaledTime + 1f;
                Log("[ThermalMask] " + BuildRendererDump());
            }
        }

        private static float PartHeatScale(
            Renderer renderer,
            out bool hotExhaust)
        {
            hotExhaust = false;
            if (renderer == null)
            {
                return 0.55f;
            }

            string name = renderer.gameObject.name;
            if (Contains(name, "nozzle") ||
                Contains(name, "exhaust") ||
                Contains(name, "thrust") ||
                Contains(name, "afterburn") ||
                Contains(name, "burner"))
            {
                hotExhaust = true;
                return 1.00f;
            }

            if (Contains(name, "engine"))
            {
                return 0.60f;
            }

            if (Contains(name, "fuselage") ||
                Contains(name, "body") ||
                Contains(name, "hull") ||
                Contains(name, "nose"))
            {
                return 0.70f;
            }

            if (Contains(name, "intake"))
            {
                return 0.25f;
            }

            if (Contains(name, "turbine") ||
                Contains(name, "compressor") ||
                Contains(name, "fan"))
            {
                return 0.35f;
            }

            if (Contains(name, "rotor") ||
                Contains(name, "prop"))
            {
                return 0.45f;
            }

            if (Contains(name, "wing") ||
                Contains(name, "tail") ||
                Contains(name, "fin") ||
                Contains(name, "stabilizer") ||
                Contains(name, "canard") ||
                Contains(name, "aileron") ||
                Contains(name, "flap") ||
                Contains(name, "rudder") ||
                Contains(name, "elevator"))
            {
                return 0.35f;
            }

            if (Contains(name, "cockpit") ||
                Contains(name, "canopy") ||
                Contains(name, "glass"))
            {
                return 0.45f;
            }

            return 0.55f;
        }

        private static bool Contains(string value, string term)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(
                       term,
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string BuildRendererDump()
        {
            var builder = new System.Text.StringBuilder(320);
            builder.Append("units=").Append(_units.Count)
                .Append(" parts=").Append(_lastPartCount)
                .Append(" hierarchy=").Append(_lastHierarchyRenderers)
                .Append(" renderers=").Append(_renderers.Count)
                .Append(" batches=").Append(_lastBatchCount)
                .Append(" draws=").Append(_lastDrawCommands)
                .Append(" hotExhaust=").Append(_lastHotExhaustRenderers)
                .Append(" skippedHull=").Append(_lastSkippedHull)
                .Append(" skippedLayer=").Append(_lastSkippedLayer)
                .Append(" skippedCamera=")
                .Append(_lastSkippedCameraLayer)
                .Append(" skippedCollision=")
                .Append(_lastSkippedCollisionProxy)
                .Append(" skippedDuplicate=")
                .Append(_lastSkippedDuplicate)
                .Append(" skippedUnit=").Append(_lastSkippedOtherUnit)
                .Append(" capped=").Append(_lastCappedRenderers);

            int lastUnit = -2;
            int perUnit = 0;
            for (int i = 0;
                 i < _renderers.Count && i < 32;
                 i++)
            {
                int unitIndex = i < _rendererUnitIndices.Count
                    ? _rendererUnitIndices[i]
                    : -1;
                if (unitIndex != lastUnit)
                {
                    if (perUnit > 0)
                    {
                        builder.Append(']');
                    }

                    Unit unit = unitIndex >= 0 &&
                                unitIndex < _units.Count
                        ? _units[unitIndex]
                        : null;
                    builder.Append(" | ");
                    builder.Append(unit != null ? unit.unitName : "?");
                    builder.Append('[');
                    lastUnit = unitIndex;
                    perUnit = 0;
                }

                if (perUnit >= 6)
                {
                    continue;
                }

                Renderer renderer = _renderers[i];
                if (perUnit > 0)
                {
                    builder.Append(',');
                }

                builder.Append(renderer.gameObject.name);
                builder.Append(":L").Append(renderer.gameObject.layer);
                builder.Append(":h")
                    .Append((i < _rendererHeatScales.Count
                        ? _rendererHeatScales[i]
                        : 0f).ToString("0.00"));
                if (i < _rendererHotExhaust.Count &&
                    _rendererHotExhaust[i])
                {
                    builder.Append(":hot");
                }
                perUnit++;
            }

            if (perUnit > 0)
            {
                builder.Append(']');
            }

            return builder.ToString();
        }

        private void EnsureTexture(
            RenderTexture feedTexture,
            float resolutionScale)
        {
            if (feedTexture == null)
            {
                ReleaseTexture();
                return;
            }

            float scale = Mathf.Clamp(resolutionScale, 0.25f, 1f);
            float scaledWidth = Mathf.Max(1f, feedTexture.width * scale);
            float scaledHeight = Mathf.Max(1f, feedTexture.height * scale);
            float fit = Mathf.Min(
                1f,
                MaxMaskDimension / Mathf.Max(scaledWidth, scaledHeight));
            int width = Mathf.Clamp(
                Mathf.RoundToInt(scaledWidth * fit),
                1,
                MaxMaskDimension);
            int height = Mathf.Clamp(
                Mathf.RoundToInt(scaledHeight * fit),
                1,
                MaxMaskDimension);

            if (_texture != null &&
                _texture.IsCreated() &&
                _texture.width == width &&
                _texture.height == height)
            {
                return;
            }

            ReleaseTexture();
            _texture =
                CreateMaskTexture(
                    width,
                    height,
                    RenderTextureFormat.RG16) ??
                CreateMaskTexture(
                    width,
                    height,
                    RenderTextureFormat.ARGB32) ??
                CreateMaskTexture(
                    width,
                    height,
                    RenderTextureFormat.R8);
            _maskDirty = true;
            ClearMaskTexture();
        }

        private static RenderTexture CreateMaskTexture(
            int width,
            int height,
            RenderTextureFormat format)
        {
            RenderTexture texture = new RenderTexture(
                width,
                height,
                24,
                format,
                RenderTextureReadWrite.Linear)
            {
                name = "PilotVisionThermalMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };

            if (texture.Create() && texture.IsCreated())
            {
                return texture;
            }

            texture.Release();
            UnityEngine.Object.Destroy(texture);
            return null;
        }

        private void ReleaseTexture()
        {
            _maskDirty = false;
            if (_texture == null)
            {
                return;
            }

            _texture.Release();
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        private void DisposeMaterial()
        {
            _instancingChecked = false;
            _instancingSupported = false;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            if (_instancedMaterial != null)
            {
                UnityEngine.Object.Destroy(_instancedMaterial);
                _instancedMaterial = null;
            }
        }

        private ulong BuildSignature(List<Unit> units)
        {
            // Sort persistent IDs so a distance reorder does not change the
            // membership hash. 64-bit FNV-1a over the ID set.
            _signatureIds.Clear();
            if (units != null)
            {
                for (int i = 0; i < units.Count; i++)
                {
                    Unit unit = units[i];
                    if (unit != null)
                    {
                        _signatureIds.Add(unit.persistentID.Id);
                    }
                }
            }

            if (_signatureIds.Count == 0)
            {
                return 0UL;
            }

            _signatureIds.Sort();
            ulong hash = 14695981039346656037UL;
            hash ^= (ulong)_signatureIds.Count;
            hash *= 1099511628211UL;
            for (int i = 0; i < _signatureIds.Count; i++)
            {
                hash ^= _signatureIds[i];
                hash *= 1099511628211UL;
            }

            return hash == 0UL ? 1UL : hash;
        }
    }
}
