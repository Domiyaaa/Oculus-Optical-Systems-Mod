using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    // Renders layered explosion effects into a compact RGBA mask:
    // R = core heat, G = smoke density, B = dust, A = shockwave.
    internal sealed class ExplosionMaskRenderer : IDisposable
    {
        private const int MaxQuads = 768;
        private const int MaxLayers = 7;

        private sealed class MeshBuffers
        {
            public readonly List<Vector3> Vertices =
                new List<Vector3>(256);
            public readonly List<Vector2> Uvs =
                new List<Vector2>(256);
            public readonly List<Color32> Colors =
                new List<Color32>(256);
            public readonly List<int> Indices =
                new List<int>(384);
            public Mesh Mesh;

            public void Clear()
            {
                Vertices.Clear();
                Uvs.Clear();
                Colors.Clear();
                Indices.Clear();
            }

            public void Apply()
            {
                if (Vertices.Count == 0)
                {
                    return;
                }

                if (Mesh == null)
                {
                    Mesh = new Mesh
                    {
                        name = "PilotVisionExplosionMask",
                        hideFlags = HideFlags.DontSave,
                        indexFormat = IndexFormat.UInt16
                    };
                    Mesh.MarkDynamic();
                }

                Mesh.Clear();
                Mesh.SetVertices(Vertices);
                Mesh.SetUVs(0, Uvs);
                Mesh.SetColors(Colors);
                Mesh.SetTriangles(Indices, 0);
                Mesh.RecalculateBounds();
            }

            public void Release()
            {
                if (Mesh != null)
                {
                    UnityEngine.Object.Destroy(Mesh);
                    Mesh = null;
                }

                Clear();
            }
        }

        private sealed class MaskLayer
        {
            public string Name;
            public MeshBuffers Buffers = new MeshBuffers();
            public Texture Texture;
            public int Channel;
            public float Mode;
            public float Intensity = 1f;
            public float RingInner = 0.78f;
            public float RingOuter = 1f;
            public float Softness = 0.08f;
            public float Turbulence;
            public int QuadCount;
            public Vector3 BoundsMin;
            public Vector3 BoundsMax;
            public bool HasBounds;
        }

        private sealed class LiveSource
        {
            public ParticleSystemRenderer Renderer;
            public ParticleSystem System;
            public Material Material;
            public Texture Texture;
            public int Channel;
            public float Intensity;
            public string Name;
            public bool IsChildVisual;
            public bool IsUnitBound;
            public int EffectRootId;
        }

        private static readonly int MainTexId =
            Shader.PropertyToID("_MainTex");
        private static readonly int HasTextureId =
            Shader.PropertyToID("_HasTexture");
        private static readonly int ChannelId =
            Shader.PropertyToID("_Channel");
        private static readonly int IntensityId =
            Shader.PropertyToID("_Intensity");
        private static readonly int ModeId =
            Shader.PropertyToID("_Mode");
        private static readonly int RingInnerId =
            Shader.PropertyToID("_RingInner");
        private static readonly int RingOuterId =
            Shader.PropertyToID("_RingOuter");
        private static readonly int SoftnessId =
            Shader.PropertyToID("_Softness");
        private static readonly int TurbulenceId =
            Shader.PropertyToID("_Turbulence");
        private static readonly int AlphaOnlyId =
            Shader.PropertyToID("_AlphaOnly");
        private static readonly int ViewProjectionId =
            Shader.PropertyToID("_PilotVisionExplosionVP");

        private readonly MaskLayer[] _layers =
        {
            new MaskLayer
            {
                Name = "Fire",
                Channel = 0,
                Mode = 0f,
                Turbulence = 0.65f
            },
            new MaskLayer
            {
                Name = "Flash",
                Channel = 0,
                Mode = 2f,
                Turbulence = 0f
            },
            new MaskLayer
            {
                Name = "Smoke",
                Channel = 1,
                Mode = 0f,
                Turbulence = 0.35f
            },
            new MaskLayer
            {
                Name = "Dust",
                Channel = 2,
                Mode = 0f,
                Turbulence = 0.20f
            },
            new MaskLayer
            {
                Name = "Shock",
                Channel = 3,
                Mode = 1f,
                Intensity = 0.75f
            },
            new MaskLayer
            {
                Name = "Debris",
                Channel = 0,
                Mode = 3f,
                Turbulence = 0f
            }
        };

        private readonly CommandBuffer _commandBuffer =
            new CommandBuffer();
        private readonly MaterialPropertyBlock _properties =
            new MaterialPropertyBlock();
        private readonly List<ParticleSystemRenderer> _liveRenderers =
            new List<ParticleSystemRenderer>(64);
        private readonly List<LiveSource> _liveSources =
            new List<LiveSource>(24);

        private Shader _shader;
        private Material _material;
        private RenderTexture _texture;
        private Camera _camera;
        private float _tanHalfFov = 0.5f;
        private float _maxRange = 20000f;
        private float _lastBuildMs;
        private float _lastDrawMs;
        private float _lastTextureScan;
        private float _nextLiveScan;
        private bool _liveEnabled;
        private int _liveSourceCount;
        private int _liveParticleCount;
        private int _liveRejectedCount;
        private int _quadCount;
        private Vector3 _maskCameraPosition;
        private Quaternion _maskCameraRotation;
        private int _rejectedCount;
        private int _rejectedDistance;
        private int _rejectedViewport;
        private int _visibleGroups;
        private int _suppressedStale;
        private ExplosionInstance _currentInstance;
        public bool PrefabMode;
        public bool NaturalMode;
        private readonly List<PrefabParticleSource> _prefabDraw =
            new List<PrefabParticleSource>(128);
        private int _prefabSourceCount;
        private int _prefabParticleCount;
        private bool _prefabHasBounds;
        private Vector3 _prefabBoundsMin;
        private Vector3 _prefabBoundsMax;
        private Vector3 _prefabCenterWorld;
        private float _prefabFlash;
        private int _prefabOversizeRejected;
        private float _prefabLargestScreenFraction;
        private string _prefabLargestSourceName = "none";
        private float _prefabCoverage;
        private int _prefabCapped;
        private int _prefabSkippedTrail;
        private int _prefabSkippedTextureless;
        private int _prefabSkippedTank;
        private int _prefabSkippedFlash;
        private int _prefabSkippedNaturalSmoke;
        private int _prefabGlobalAttenuated;
        private int _prefabFirstSourceClamped;
        private int _prefabInvalidProjection;
        private string _prefabFirstSourceName = "none";
        private string _prefabFirstSourceClass = "none";
        private float _prefabFirstSourceScreen;
        private float _prefabFirstSourceArea;
        private readonly HashSet<int> _prefabFireInstances =
            new HashSet<int>();
        private readonly HashSet<int> _prefabSmokeInstances =
            new HashSet<int>();
        private readonly HashSet<int> _prefabDustInstances =
            new HashSet<int>();
        private readonly HashSet<int> _prefabDrawIds =
            new HashSet<int>();
        private readonly MaterialPropertyBlock _layerProperties =
            new MaterialPropertyBlock();
        private int _profileFallbackCount;
        private Matrix4x4 _buildViewProjection;
        private Vector3 _buildRight;
        private Vector3 _buildUp;
        private bool _hasBuildProjection;
        private Matrix4x4 _pendingViewProjection;
        private Vector3 _pendingRight;
        private Vector3 _pendingUp;
        private bool _pendingProjection;
        private Vector3 _quadCenterSum;
        private int _quadCenterCount;
        private Vector3 _quadMin;
        private Vector3 _quadMax;
        private bool _quadHasBounds;
        private float _maskRadius;
        private Vector3 _maskCenterWorld;
        private Vector3 _maskCenterViewport;
        private Vector3 _maskCenterPrevWorld;
        private Vector3 _maskCenterPrevViewport;
        private Vector3 _maskCenterDeltaWorld;
        private Vector2 _maskCenterDeltaScreen;
        private float _maskCenterProbeTime;
        private string _maskAnchorKind = "none";
        private Texture _fireTexture;
        private Texture _smokeTexture;
        private Texture _dustTexture;
        private Texture _flashTexture;
        private Texture _generatedFire;
        private Texture _generatedSmoke;
        private Texture _generatedFlash;

        public RenderTexture Texture
        {
            get { return _texture; }
        }

        public int TextureDepthBits
        {
            get { return _texture != null ? _texture.depth : 0; }
        }

        public bool IsActive
        {
            get { return HasContent; }
        }

        public bool HasContent
        {
            get
            {
                return _texture != null &&
                       (_quadCount > 0 ||
                        _liveSourceCount > 0);
            }
        }

        public int QuadCount
        {
            get { return _quadCount; }
        }

        public int RejectedCount
        {
            get { return _rejectedCount; }
        }

        public Vector3 MaskCenterWorld
        {
            get { return _maskCenterWorld; }
        }

        public Vector3 MaskCenterDeltaWorld
        {
            get { return _maskCenterDeltaWorld; }
        }

        public Vector2 MaskCenterDeltaScreen
        {
            get { return _maskCenterDeltaScreen; }
        }

        public string MaskAnchorKind
        {
            get { return _maskAnchorKind; }
        }

        public float MaskRadius
        {
            get { return _maskRadius; }
        }

        public Vector3 MaskCenterViewport
        {
            get { return _maskCenterViewport; }
        }

        public int LayerQuads(int index)
        {
            return index >= 0 && index < _layers.Length
                ? _layers[index].QuadCount
                : 0;
        }

        public float LayerExtent(int index)
        {
            if (index < 0 || index >= _layers.Length)
            {
                return 0f;
            }

            MaskLayer layer = _layers[index];
            return layer.HasBounds
                ? (layer.BoundsMax - layer.BoundsMin).magnitude * 0.5f
                : 0f;
        }

        public int RejectedDistance
        {
            get { return _rejectedDistance; }
        }

        public int RejectedViewport
        {
            get { return _rejectedViewport; }
        }

        public int VisibleGroups
        {
            get { return _visibleGroups; }
        }

        public int SuppressedStale
        {
            get { return _suppressedStale; }
        }

        public int PrefabSourceCount
        {
            get { return _prefabSourceCount; }
        }

        public bool IsPrefabSourceAccepted(Renderer renderer)
        {
            return renderer != null &&
                   _prefabDrawIds.Contains(renderer.GetInstanceID());
        }

        public int PrefabParticleCount
        {
            get { return _prefabParticleCount; }
        }

        public float PrefabFlash
        {
            get { return _prefabFlash; }
        }

        public int PrefabOversizeRejected
        {
            get { return _prefabOversizeRejected; }
        }

        public string PrefabLargestSourceName
        {
            get { return _prefabLargestSourceName; }
        }

        public float PrefabLargestScreenFraction
        {
            get { return _prefabLargestScreenFraction; }
        }

        public float PrefabCoverage
        {
            get { return _prefabCoverage; }
        }

        public int PrefabCapped
        {
            get { return _prefabCapped; }
        }

        public int PrefabSkippedFlash
        {
            get { return _prefabSkippedFlash; }
        }

        public int PrefabSkippedNaturalSmoke
        {
            get { return _prefabSkippedNaturalSmoke; }
        }

        public int PrefabGlobalAttenuated
        {
            get { return _prefabGlobalAttenuated; }
        }

        public int PrefabFirstSourceClamped
        {
            get { return _prefabFirstSourceClamped; }
        }

        public int PrefabInvalidProjection
        {
            get { return _prefabInvalidProjection; }
        }

        public string PrefabFirstSourceName
        {
            get { return _prefabFirstSourceName; }
        }

        public string PrefabFirstSourceClass
        {
            get { return _prefabFirstSourceClass; }
        }

        public float PrefabFirstSourceScreen
        {
            get { return _prefabFirstSourceScreen; }
        }

        public float PrefabFirstSourceArea
        {
            get { return _prefabFirstSourceArea; }
        }

        public int ProfileFallbackCount
        {
            get { return _profileFallbackCount; }
        }

        public int PrefabSkippedTrail
        {
            get { return _prefabSkippedTrail; }
        }

        public int PrefabSkippedTextureless
        {
            get { return _prefabSkippedTextureless; }
        }

        public int PrefabSkippedTank
        {
            get { return _prefabSkippedTank; }
        }

        private float Limited(float value, float fraction)
        {
            if (MaskExtentLimit <= 0.01f)
            {
                return value;
            }

            return Mathf.Min(value, MaskExtentLimit * fraction);
        }

        public int LiveSourceCount
        {
            get { return _liveSourceCount; }
        }

        public int LiveParticleCount
        {
            get { return _liveParticleCount; }
        }

        public int LiveRejectedCount
        {
            get { return _liveRejectedCount; }
        }

        public bool AllowHeavyLive = false;
        public bool AllowStrategicLive = false;
        public bool DebugMode = false;
        public bool NukeGlowEnabled = true;
        public float NukeGlowOpacity = 0.18f;
        public float SmokeRiseLimit = 0.15f;
        public float MaskExtentLimit = 90f;
        public float MaxSourceScreenFraction = 0.75f;
        public HashSet<int> SuppressedPrefabRendererIds;
        public float DustRadiusScale = 0.35f;
        public float DebrisExtentScale = 0.45f;
        public float MaskDrawMaxAge = 12f;
        public HashSet<int> ClaimedRootIds;

        public Vector3 MaskCameraPosition
        {
            get { return _maskCameraPosition; }
        }

        public Quaternion MaskCameraRotation
        {
            get { return _maskCameraRotation; }
        }

        public float LastBuildMs
        {
            get { return _lastBuildMs; }
        }

        public float LastDrawMs
        {
            get { return _lastDrawMs; }
        }

        public string MaskSize
        {
            get
            {
                return _texture != null
                    ? _texture.width + "x" + _texture.height
                    : "none";
            }
        }

        public void Ensure(Shader shader)
        {
            if (shader == null)
            {
                return;
            }

            if (_shader == shader && _material != null)
            {
                return;
            }

            _shader = shader;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            _material = new Material(shader)
            {
                name = "PilotVisionExplosionMaskMaterial",
                hideFlags = HideFlags.DontSave
            };
            _commandBuffer.name = "PilotVisionExplosionMask";

            if (_generatedFire == null)
            {
                _generatedFire = CreateSoftTexture(
                    "PilotVisionExplosionFire",
                    1.75f,
                    0.55f,
                    17);
            }

            if (_generatedSmoke == null)
            {
                _generatedSmoke = CreateSoftTexture(
                    "PilotVisionExplosionSmoke",
                    1.15f,
                    0.28f,
                    41);
            }

            if (_generatedFlash == null)
            {
                _generatedFlash = CreateSoftTexture(
                    "PilotVisionExplosionFlash",
                    2.8f,
                    0.05f,
                    73);
            }
        }

        public void SetActive(bool active)
        {
            if (!active)
            {
                _quadCount = 0;
                _liveSourceCount = 0;
                _quadCenterCount = 0;
                _quadHasBounds = false;
                _maskCenterWorld = Vector3.zero;
                _maskCenterDeltaWorld = Vector3.zero;
                _maskCenterDeltaScreen = Vector2.zero;
                _maskAnchorKind = "none";
                _maskRadius = 0f;
                PrefabMode = false;
                NaturalMode = false;
                DebugMode = false;
                SuppressedPrefabRendererIds?.Clear();
                ClaimedRootIds = null;
                _prefabDrawIds.Clear();
            }
        }

        public void SetBuildProjection(
            Matrix4x4 viewProjection,
            Vector3 right,
            Vector3 up)
        {
            _pendingViewProjection = viewProjection;
            _pendingRight = right;
            _pendingUp = up;
            _pendingProjection = true;
        }

        public void Reset()
        {
            _quadCount = 0;
            _rejectedCount = 0;
            _liveSourceCount = 0;
            _liveParticleCount = 0;
            _liveRejectedCount = 0;
            _liveEnabled = false;
            _nextLiveScan = 0f;
            _lastTextureScan = 0f;
            ClearLayers();
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Buffers.Clear();
            }

            for (int i = 0; i < _liveSources.Count; i++)
            {
                DestroyLiveMaterial(_liveSources[i]);
            }

            _liveSources.Clear();
            ReleaseTexture();
            ClaimedRootIds = null;
            _maskCameraPosition = Vector3.zero;
            _maskCameraRotation = Quaternion.identity;
            _quadCenterSum = Vector3.zero;
            _quadCenterCount = 0;
            _quadHasBounds = false;
            _maskCenterWorld = Vector3.zero;
            _maskCenterDeltaWorld = Vector3.zero;
            _maskCenterDeltaScreen = Vector2.zero;
            _maskCenterPrevWorld = Vector3.zero;
            _maskCenterPrevViewport = Vector3.zero;
            _maskCenterProbeTime = 0f;
            _maskAnchorKind = "none";
            _maskRadius = 0f;
            _prefabDraw.Clear();
            _prefabDrawIds.Clear();
            _prefabSourceCount = 0;
            _prefabParticleCount = 0;
            _prefabHasBounds = false;
            _prefabFlash = 0f;
            _prefabOversizeRejected = 0;
            _prefabLargestScreenFraction = 0f;
            _prefabLargestSourceName = "none";
            _prefabCoverage = 0f;
            _prefabCapped = 0;
            _prefabSkippedTrail = 0;
            _prefabSkippedTextureless = 0;
            _prefabSkippedTank = 0;
            _prefabSkippedFlash = 0;
            _prefabSkippedNaturalSmoke = 0;
            _prefabGlobalAttenuated = 0;
            _prefabFirstSourceClamped = 0;
            _prefabInvalidProjection = 0;
            _prefabFirstSourceName = "none";
            _prefabFirstSourceClass = "none";
            _prefabFirstSourceScreen = 0f;
            _prefabFirstSourceArea = 0f;
            _prefabFireInstances.Clear();
            _prefabSmokeInstances.Clear();
            _prefabDustInstances.Clear();
            _profileFallbackCount = 0;
            PrefabMode = false;
            NaturalMode = false;
            DebugMode = false;
            SuppressedPrefabRendererIds?.Clear();
            ClaimedRootIds = null;
        }

        public void Update(
            Camera camera,
            RenderTexture feedTexture,
            float resolutionScale,
            ExplosionDirector director,
            bool enabled,
            bool liveEnabled,
            bool allowStrategicLive,
            float intensity,
            float shockwaveStrength)
        {
            _camera = camera;
            _hasBuildProjection = _pendingProjection;
            if (_pendingProjection)
            {
                _buildViewProjection = _pendingViewProjection;
                _buildRight = _pendingRight.normalized;
                _buildUp = _pendingUp.normalized;
            }
            else if (camera != null)
            {
                _buildRight = camera.transform.right;
                _buildUp = camera.transform.up;
            }

            _pendingProjection = false;
            _quadCount = 0;
            _rejectedCount = 0;
            _rejectedDistance = 0;
            _rejectedViewport = 0;
            _visibleGroups = 0;
            _suppressedStale = 0;
            _currentInstance = null;
            _quadCenterSum = Vector3.zero;
            _quadCenterCount = 0;
            _quadHasBounds = false;
            _liveSourceCount = 0;
            _liveParticleCount = 0;
            _liveRejectedCount = 0;
            _liveEnabled = liveEnabled;
            AllowStrategicLive = allowStrategicLive;
            if (camera != null)
            {
                _maskCameraPosition = camera.transform.position;
                _maskCameraRotation = camera.transform.rotation;
            }

            if (!enabled ||
                camera == null ||
                feedTexture == null ||
                director == null ||
                _material == null)
            {
                return;
            }

            long buildStart = Stopwatch.GetTimestamp();
            EnsureTexture(feedTexture, resolutionScale);
            BuildPrefabSources(director, intensity);
            BuildProfileFallback(director, intensity);
            FinalizeMaskCenter(director);

            _lastBuildMs = ElapsedMs(buildStart);
            long drawStart = Stopwatch.GetTimestamp();
            Draw(feedTexture);
            _lastDrawMs = ElapsedMs(drawStart);
            director.SetLiveCounts(
                _liveSourceCount,
                _liveParticleCount);
        }

        private void FinalizeMaskCenter(ExplosionDirector director)
        {
            if (PrefabMode)
            {
                if (_prefabHasBounds)
                {
                    _prefabCenterWorld =
                        (_prefabBoundsMin + _prefabBoundsMax) * 0.5f;
                    _quadCenterSum = _prefabCenterWorld;
                    _quadCenterCount = 1;
                    _quadMin = _prefabBoundsMin;
                    _quadMax = _prefabBoundsMax;
                    _quadHasBounds = true;
                }
                else
                {
                    _quadCenterCount = 0;
                }
            }

            if (_quadCenterCount <= 0)
            {
                _maskCenterWorld = Vector3.zero;
                _maskCenterDeltaWorld = Vector3.zero;
                _maskCenterDeltaScreen = Vector2.zero;
                _maskAnchorKind = "none";
                _maskRadius = 0f;
                _maskCenterPrevWorld = Vector3.zero;
                _maskCenterPrevViewport = Vector3.zero;
                _maskCenterProbeTime = 0f;
                return;
            }

            _maskCenterWorld = _quadCenterSum / _quadCenterCount;
            _maskRadius = _quadHasBounds
                ? (_quadMax - _quadMin).magnitude * 0.5f
                : 0f;
            Vector3 viewport = _camera.WorldToViewportPoint(
                _maskCenterWorld);
            _maskCenterViewport = new Vector3(
                viewport.x,
                viewport.y,
                viewport.z);

            float deltaTime = _maskCenterProbeTime <= 0f
                ? 0f
                : Time.time - _maskCenterProbeTime;
            if (deltaTime > 0.0001f)
            {
                _maskCenterDeltaWorld =
                    (_maskCenterWorld - _maskCenterPrevWorld) /
                    deltaTime;
                Vector2 screen =
                    new Vector2(viewport.x, viewport.y) -
                    new Vector2(
                        _maskCenterPrevViewport.x,
                        _maskCenterPrevViewport.y);
                _maskCenterDeltaScreen = screen / deltaTime;
            }

            _maskCenterPrevWorld = _maskCenterWorld;
            _maskCenterPrevViewport = _maskCenterViewport;
            _maskCenterProbeTime = Time.time;

            // A correct mask sits on an explosion group position.
            // A camera distance this small means the mask is following
            // the sensor instead of the world.
            float nearest = float.MaxValue;
            if (director != null)
            {
                ExplosionInstance anchorGroup = director.Strongest;
                if (anchorGroup != null)
                {
                    nearest = Vector3.Distance(
                        anchorGroup.Position,
                        _maskCenterWorld);
                }
                else
                {
                    IReadOnlyList<ExplosionInstance> active =
                        director.Active;
                    for (int i = 0; i < active.Count; i++)
                    {
                        float distance = Vector3.Distance(
                            active[i].Position,
                            _maskCenterWorld);
                        if (distance < nearest)
                        {
                            nearest = distance;
                        }
                    }
                }
            }

            float cameraDistance = Vector3.Distance(
                _camera.transform.position,
                _maskCenterWorld);
            _maskAnchorKind = cameraDistance < 50f
                ? "camera"
                : nearest <= 25f
                    ? "group"
                    : "offset";
        }

        private float GetMaskMaxAge(ExplosionInstance instance)
        {
            if (instance == null || instance.Profile == null)
            {
                return MaskDrawMaxAge;
            }

            return Mathf.Clamp(
                Mathf.Max(
                    45f,
                    Mathf.Max(
                        MaskDrawMaxAge,
                        instance.Profile.MaxLifetime)),
                0f,
                60f);
        }

        private void BuildLayers(
            ExplosionDirector director,
            float intensity,
            float shockwaveStrength)
        {
            IReadOnlyList<ExplosionInstance> active = director.Active;
            if (active == null || active.Count == 0)
            {
                director.SetLiveCounts(0, 0);
                return;
            }

            for (int r = 0; r < active.Count; r++)
            {
                ExplosionInstance reset = active[r];
                if (reset == null)
                {
                    continue;
                }

                reset.CloudQuads = 0;
                reset.HasCloudBounds = false;
                reset.CloudExtent = 0f;
            }

            ExplosionInstance strongestGroup = director.Strongest;
            Vector3 cameraPosition = _camera.transform.position;
            Vector3 cameraRight = _camera.transform.right;
            Vector3 cameraUp = _camera.transform.up;
            _tanHalfFov = Mathf.Max(
                0.01f,
                Mathf.Tan(
                    _camera.fieldOfView *
                    0.5f *
                    Mathf.Deg2Rad));

            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance instance = active[i];
                if (instance == null ||
                    instance.Profile == null ||
                    _quadCount >= MaxQuads)
                {
                    continue;
                }

                if (MaskDrawMaxAge > 0.01f &&
                    !instance.Profile.Strategic &&
                    instance != strongestGroup &&
                    instance.Age > GetMaskMaxAge(instance))
                {
                    _suppressedStale++;
                    continue;
                }

                _currentInstance = instance;

                float distance = Vector3.Distance(
                    cameraPosition,
                    instance.Position);
                if (distance > _maxRange ||
                    distance < _camera.nearClipPlane + 0.25f)
                {
                    _rejectedCount++;
                    _rejectedDistance++;
                    continue;
                }

                float halfHeight = distance * _tanHalfFov;
                if (halfHeight <= 0.001f)
                {
                    continue;
                }

                Vector3 viewport = _camera.WorldToViewportPoint(
                    instance.Position);
                if (viewport.z <= 0f ||
                    viewport.x < -0.4f ||
                    viewport.x > 1.4f ||
                    viewport.y < -0.4f ||
                    viewport.y > 1.4f)
                {
                    _rejectedCount++;
                    _rejectedViewport++;
                    continue;
                }

                // Strategic effects are already represented by the game's
                // mushroom cloud in the raw feed. Only the game shockwave is
                // added here, preventing a second thermal overlay of doom.
                if (instance.Profile.Strategic)
                {
                    if (NukeGlowEnabled &&
                        NukeGlowOpacity > 0.001f)
                    {
                        AddNukeGlow(
                            instance,
                            halfHeight,
                            intensity);
                    }

                    if (shockwaveStrength > 0.001f &&
                        instance.ShockwaveLinked &&
                        instance.Shock > 0.01f)
                    {
                        AddShock(
                            instance,
                            halfHeight,
                            intensity,
                            shockwaveStrength);
                    }

                    continue;
                }

                float expansion = instance.Fireball;
                if (instance.Profile.NoFireball)
                {
                    expansion = 0f;
                }

                if (expansion > 0.005f)
                {
                    AddFireball(
                        instance,
                        distance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                }

                if (instance.Smoke > 0.005f)
                {
                    AddSmoke(
                        instance,
                        distance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                }

                if (!instance.Profile.NoDust &&
                    instance.Dust > 0.005f)
                {
                    AddDust(
                        instance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                }

                if (instance.Profile.DebrisCount > 0 &&
                    instance.Debris > 0.01f)
                {
                    AddDebris(instance, halfHeight, intensity);
                }

                if (shockwaveStrength > 0.001f &&
                    instance.ShockwaveLinked &&
                    instance.Shock > 0.01f &&
                    !instance.Profile.Underwater)
                {
                    AddShock(
                        instance,
                        halfHeight,
                        intensity,
                        shockwaveStrength);
                }

                _visibleGroups++;
                instance.CloudExtent = instance.HasCloudBounds
                    ? (instance.CloudMax - instance.CloudMin)
                        .magnitude * 0.5f
                    : 0f;
                _currentInstance = null;
            }
        }

        private void BuildLiveSources(
            ExplosionDirector director,
            float intensity)
        {
            _liveSourceCount = 0;
            _liveParticleCount = 0;
            _liveRejectedCount = 0;
            if (!_liveEnabled ||
                director == null ||
                director.ActiveCount == 0)
            {
                return;
            }

            if (Time.unscaledTime >= _nextLiveScan)
            {
                _nextLiveScan = Time.unscaledTime + 0.75f;
                RebuildLiveSources();
            }

            IReadOnlyList<ExplosionInstance> active = director.Active;
            for (int i = _liveSources.Count - 1; i >= 0; i--)
            {
                LiveSource source = _liveSources[i];
                if (source == null ||
                    source.Renderer == null ||
                    source.System == null ||
                    source.Material == null ||
                    !source.Renderer.enabled ||
                    !source.Renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                int count = source.System.particleCount;
                if (count <= 0)
                {
                    continue;
                }

                ExplosionInstance nearest = null;
                float nearestDistance = float.MaxValue;
                Vector3 rendererPosition =
                    source.Renderer.transform.position;
                for (int j = 0; j < active.Count; j++)
                {
                    ExplosionInstance instance = active[j];
                    if (instance == null)
                    {
                        continue;
                    }

                    float limit = 100f +
                        instance.Profile.FireballRadius * 6f;
                    float distance = Vector3.Distance(
                        rendererPosition,
                        instance.Position);
                    if (distance <= limit &&
                        distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = instance;
                    }
                }

                if (nearest == null)
                {
                    continue;
                }

                if (DebugMode ||
                    source.IsUnitBound ||
                    !IsClaimedLiveRoot(source) ||
                    !IsLiveSourceOnScreen(source))
                {
                    _liveRejectedCount++;
                    continue;
                }

                bool strategicLive =
                    nearest.Profile.Strategic &&
                    AllowStrategicLive;
                if ((nearest.Profile.Strategic && !strategicLive) ||
                    (nearest.Profile.Class == ExplosionClass.Heavy &&
                     !AllowHeavyLive) ||
                    (nearest.Profile.NoLiveParticles &&
                     !strategicLive) ||
                    source.IsChildVisual)
                {
                    _liveRejectedCount++;
                    continue;
                }

                int budget = nearest.Profile.Strategic
                    ? 2
                    : nearest.Profile.Class == ExplosionClass.Heavy
                        ? 4
                        : nearest.Profile.Class == ExplosionClass.Large
                            ? 6
                            : 4;
                if (_liveSourceCount >= budget)
                {
                    _liveRejectedCount++;
                    continue;
                }

                float phase = source.Channel == 0
                    ? nearest.Fireball
                    : nearest.Smoke;
                if (phase <= 0.01f)
                {
                    continue;
                }

                source.Intensity = Mathf.Clamp01(
                    phase * intensity);
                _liveSourceCount++;
                _liveParticleCount += count;
            }
        }

        private bool IsClaimedLiveRoot(LiveSource source)
        {
            return source != null &&
                   ClaimedRootIds != null &&
                   ClaimedRootIds.Count > 0 &&
                   ClaimedRootIds.Contains(source.EffectRootId);
        }

        private bool IsLiveSourceOnScreen(LiveSource source)        {
            if (source == null ||
                source.Renderer == null ||
                _camera == null)
            {
                return false;
            }

            Bounds bounds = source.Renderer.bounds;
            Vector3 center = bounds.size.sqrMagnitude > 0.01f
                ? bounds.center
                : source.Renderer.transform.position;
            Vector3 viewport = _camera.WorldToViewportPoint(center);
            if (viewport.z <= 0f ||
                viewport.x < -0.5f ||
                viewport.x > 1.5f ||
                viewport.y < -0.5f ||
                viewport.y > 1.5f)
            {
                return false;
            }

            if (bounds.Contains(_camera.transform.position))
            {
                return false;
            }

            Vector3 edge = _camera.WorldToViewportPoint(
                bounds.center +
                _camera.transform.right * bounds.extents.x +
                _camera.transform.up * bounds.extents.y);
            float width = Mathf.Abs(edge.x - viewport.x) * 2f;
            float height = Mathf.Abs(edge.y - viewport.y) * 2f;
            return Mathf.Max(width, height) <= 0.8f;
        }

        private void RebuildLiveSources()
        {
            ParticleSystemRenderer[] renderers =
                UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                ParticleSystemRenderer renderer = renderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy ||
                    renderer.renderMode == ParticleSystemRenderMode.None ||
                    renderer.sharedMaterial == null)
                {
                    continue;
                }

                string chain = NameChain(renderer.transform, 5);
                if (!chain.Contains("explosion") &&
                    !chain.Contains("fireball") &&
                    !chain.Contains("detonation") &&
                    !chain.Contains("storage") &&
                    !chain.Contains("ammo") &&
                    !chain.Contains("cookoff"))
                {
                    continue;
                }

                Transform effectRoot =
                    ExplosionIdentity.ResolveEffectRoot(
                        renderer.transform);
                if (effectRoot == null)
                {
                    continue;
                }

                int effectRootId = effectRoot.GetInstanceID();
                if (ClaimedRootIds == null ||
                    ClaimedRootIds.Count == 0 ||
                    !ClaimedRootIds.Contains(effectRootId))
                {
                    continue;
                }

                bool unitBound =
                    renderer.GetComponentInParent<Unit>() != null;
                if (unitBound)
                {
                    continue;
                }

                bool childVisual =
                    ExplosionIdentity.IsChildEffectRoot(
                        effectRoot.name);

                int channel = -1;
                if (chain.Contains("smoke") ||
                    chain.Contains("dust"))
                {
                    channel = 1;
                }
                else if (chain.Contains("fire") ||
                         chain.Contains("flame") ||
                         chain.Contains("fireball") ||
                         chain.Contains("flash"))
                {
                    channel = 0;
                }

                if (channel < 0)
                {
                    continue;
                }

                Texture texture =
                    renderer.sharedMaterial.mainTexture;
                if (texture == null)
                {
                    continue;
                }

                LiveSource source = FindLiveSource(renderer);
                if (source == null)
                {
                    if (_liveSources.Count >= 24)
                    {
                        continue;
                    }

                    source = new LiveSource
                    {
                        Renderer = renderer,
                        System = renderer.GetComponent<ParticleSystem>(),
                        Name = chain,
                        IsChildVisual = childVisual,
                        IsUnitBound = unitBound,
                        EffectRootId = effectRootId
                    };
                    _liveSources.Add(source);
                }

                source.System = renderer.GetComponent<ParticleSystem>();
                source.Texture = texture;
                source.IsChildVisual = childVisual;
                source.IsUnitBound = unitBound;
                source.EffectRootId = effectRootId;
                if (source.Channel != channel ||
                    source.Material == null)
                {
                    DestroyLiveMaterial(source);
                    source.Channel = channel;
                    source.Material = new Material(_shader)
                    {
                        name = "PilotVisionExplosionLiveMask",
                        hideFlags = HideFlags.DontSave
                    };
                    source.Material.SetFloat(ChannelId, channel);
                    source.Material.SetFloat(ModeId, 0f);
                    source.Material.SetFloat(IntensityId, 1f);
                    source.Material.SetFloat(SoftnessId, 0.08f);
                    source.Material.SetFloat(TurbulenceId, 0.12f);
                }
            }

            for (int i = _liveSources.Count - 1; i >= 0; i--)
            {
                LiveSource source = _liveSources[i];
                if (source == null ||
                    source.Renderer == null ||
                    source.System == null)
                {
                    if (source != null)
                    {
                        DestroyLiveMaterial(source);
                    }

                    _liveSources.RemoveAt(i);
                }
            }
        }

        private LiveSource FindLiveSource(
            ParticleSystemRenderer renderer)
        {
            for (int i = 0; i < _liveSources.Count; i++)
            {
                if (_liveSources[i] != null &&
                    _liveSources[i].Renderer == renderer)
                {
                    return _liveSources[i];
                }
            }

            return null;
        }

        private static string NameChain(
            Transform transform,
            int depth)
        {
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

        private static void DestroyLiveMaterial(LiveSource source)
        {
            if (source != null && source.Material != null)
            {
                UnityEngine.Object.Destroy(source.Material);
                source.Material = null;
            }
        }

        private void DrawLiveSources(Matrix4x4 viewProjection)
        {
            if (!_liveEnabled)
            {
                return;
            }

            for (int i = 0; i < _liveSources.Count; i++)
            {
                LiveSource source = _liveSources[i];
                if (source == null ||
                    source.Renderer == null ||
                    source.Material == null ||
                    source.Texture == null ||
                    source.Intensity <= 0.001f)
                {
                    continue;
                }

                Material material = source.Material;
                material.SetMatrix(ViewProjectionId, viewProjection);
                material.SetTexture(MainTexId, source.Texture);
                material.SetFloat(HasTextureId, 1f);
                material.SetFloat(ChannelId, source.Channel);
                material.SetFloat(IntensityId, source.Intensity);
                int submeshes =
                    source.Renderer.sharedMaterials != null
                        ? Mathf.Max(
                            1,
                            source.Renderer.sharedMaterials.Length)
                        : 1;
                for (int submesh = 0; submesh < submeshes; submesh++)
                {
                    _commandBuffer.DrawRenderer(
                        source.Renderer,
                        material,
                        submesh,
                        0);
                }
            }
        }

        private void AddNukeGlow(
            ExplosionInstance instance,
            float halfHeight,
            float intensity)
        {
            if (_quadCount >= MaxQuads)
            {
                return;
            }

            float radius = Mathf.Min(
                halfHeight * 0.30f,
                Mathf.Max(
                    instance.FireballRadius * 2f,
                    40f));
            float alpha = NukeGlowOpacity *
                Mathf.Clamp01(
                    0.35f + instance.Smoke + instance.Flash) *
                intensity;
            AddQuad(
                _layers[3],
                instance.Position,
                radius,
                alpha,
                0f,
                _flashTexture);
        }

        private void AddFireball(            ExplosionInstance instance,
            float distance,
            float halfHeight,
            float intensity,
            Vector3 cameraRight,
            Vector3 cameraUp)
        {
            int lobeCount = instance.Profile.Class >= ExplosionClass.Large
                ? 4
                : 3;
            if (instance.Profile.Strategic)
            {
                lobeCount = 2;
            }
            float maxRadius = halfHeight * 0.55f;
            for (int i = 0; i < lobeCount; i++)
            {
                if (_quadCount >= MaxQuads)
                {
                    break;
                }

                float offsetScale = instance.FireballRadius *
                    (0.12f + 0.12f * instance.Random01(10 + i));
                offsetScale = Limited(offsetScale, 0.25f);
                Vector3 offset =
                    instance.CloudOffset(i) * offsetScale;
                Vector3 world = instance.Position +
                    Vector3.up *
                    instance.FireballRadius *
                    instance.Random01(20 + i) *
                    0.15f +
                    offset;
                float radius = Mathf.Min(
                    maxRadius,
                    instance.FireballRadius *
                    (0.58f + 0.14f * i) *
                    (0.7f + 0.3f * instance.Fireball));
                radius = Limited(radius, 0.45f);
                float alpha = instance.Fireball *
                    (0.92f - i * 0.12f) *
                    intensity;
                AddQuad(
                    _layers[0],
                    world,
                    radius,
                    alpha,
                    instance.Random01(30 + i) * Mathf.PI * 2f,
                    _fireTexture);
            }
        }

        private void AddFlash(
            ExplosionInstance instance,
            float halfHeight,
            float intensity)
        {
            if (_quadCount >= MaxQuads)
            {
                return;
            }

            float radius = Mathf.Min(
                halfHeight * 0.75f,
                Mathf.Max(
                    instance.FireballRadius * 1.8f,
                    instance.FlashIntensity * 2f));
            float alpha = instance.Flash * 0.9f * intensity;
            AddQuad(
                _layers[1],
                instance.Position,
                radius,
                alpha,
                0f,
                _flashTexture);
        }

        private static void TrackSmokeOffset(
            ExplosionInstance instance,
            Vector3 offset)
        {
            float now = Time.time;
            instance.SmokeOffsetDelta =
                instance.SmokeOffsetTime > 0f
                    ? (offset - instance.SmokeOffsetWorld) /
                      Mathf.Max(
                          0.0001f,
                          now - instance.SmokeOffsetTime)
                    : Vector3.zero;
            instance.SmokeOffsetWorld = offset;
            instance.SmokeOffsetTime = now;
        }

        private void AddSmoke(
            ExplosionInstance instance,
            float distance,
            float halfHeight,
            float intensity,
            Vector3 cameraRight,
            Vector3 cameraUp)
        {
            int puffs = instance.Profile.Class >= ExplosionClass.Heavy
                ? 5
                : 3;
            if (instance.Profile.Strategic)
            {
                puffs = 2;
            }
            float maxRadius = halfHeight * 0.75f;
            for (int i = 0; i < puffs; i++)
            {
                if (_quadCount >= MaxQuads)
                {
                    break;
                }

                float offsetScale = instance.SmokeRadius * 0.20f;
                offsetScale = Limited(offsetScale, 0.25f);
                Vector3 puffOffset =
                    instance.CloudOffset(50 + i) * offsetScale;
                float rise = Mathf.Min(
                    instance.SmokeRise,
                    instance.Profile.SmokeRadius *
                    Mathf.Max(0f, SmokeRiseLimit));
                rise = Limited(rise, 0.20f);
                Vector3 riseOffset = Vector3.up *
                    (rise *
                     (0.25f + 0.35f * i / Mathf.Max(1, puffs - 1)) +
                     instance.SmokeRadius * 0.10f);
                if (i == 0)
                {
                    TrackSmokeOffset(
                        instance,
                        puffOffset + riseOffset);
                }

                Vector3 world = instance.Position +
                    instance.SmokeDrift +
                    puffOffset +
                    riseOffset;
                float radius = Mathf.Min(
                    maxRadius,
                    instance.SmokeRadius *
                    (0.45f + 0.16f * i) *
                    (0.6f + 0.4f * instance.Smoke));
                radius = Limited(radius, 0.55f);
                float alpha = instance.Smoke *
                    (0.52f - i * 0.05f) *
                    intensity;
                if (instance.Profile.Strategic)
                {
                    alpha *= 0.55f;
                }

                AddQuad(
                    _layers[2],
                    world,
                    radius,
                    alpha,
                    instance.Random01(60 + i) * Mathf.PI * 2f,
                    _smokeTexture);
            }
        }

        private void AddDust(
            ExplosionInstance instance,
            float halfHeight,
            float intensity,
            Vector3 cameraRight,
            Vector3 cameraUp)
        {
            if (instance.Profile.Strategic ||
                instance.Profile.NoDust)
            {
                return;
            }

            int puffs = instance.Profile.Class >= ExplosionClass.Large
                ? 14
                : 8;
            float maxRadius = halfHeight * 0.65f;
            for (int i = 0; i < puffs; i++)
            {
                if (_quadCount >= MaxQuads)
                {
                    break;
                }

                float angle = (i / (float)Mathf.Max(1, puffs)) *
                               Mathf.PI * 2f +
                               instance.Random01(70 + i) * 0.7f;
                float radial = instance.DustRadius *
                    Mathf.Clamp(DustRadiusScale, 0.1f, 1f) *
                    (0.55f + 0.45f * instance.Random01(80 + i));
                radial = Limited(radial, 0.45f);
                Vector3 radialDirection = new Vector3(
                    Mathf.Cos(angle),
                    0f,
                    Mathf.Sin(angle));
                Vector3 world = instance.Position +
                    instance.DustDrift +
                    radialDirection * radial +
                    Vector3.up * (instance.DustRadius * 0.05f);
                float radius = Mathf.Min(
                    maxRadius,
                    instance.DustRadius *
                    (0.22f + 0.12f * instance.Random01(90 + i)));
                radius = Limited(
                    radius * Mathf.Clamp(DustRadiusScale, 0.2f, 1f),
                    0.25f);
                float alpha = instance.Dust *
                    (0.42f - 0.015f * i) *
                    intensity;
                AddQuad(
                    _layers[3],
                    world,
                    radius,
                    alpha,
                    instance.Random01(100 + i) * Mathf.PI * 2f,
                    _dustTexture);
            }
        }

        private void AddDebris(
            ExplosionInstance instance,
            float halfHeight,
            float intensity)
        {
            int count = Mathf.Clamp(
                Mathf.RoundToInt(
                    instance.Profile.DebrisCount *
                    instance.Debris *
                    0.25f),
                0,
                instance.Profile.Strategic ? 16 : 24);
            float maxRadius = halfHeight * 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (_quadCount >= MaxQuads)
                {
                    break;
                }

                float angle = instance.Random01(120 + i) *
                               Mathf.PI * 2f;
                float radial = instance.FireballRadius *
                    Mathf.Clamp(DebrisExtentScale, 0.1f, 1f) *
                    (0.4f + 1.8f * instance.Random01(140 + i));
                radial = Limited(radial, 0.60f);
                float height = instance.Random01(160 + i) *
                    instance.FireballRadius * 0.5f *
                    Mathf.Clamp(DebrisExtentScale, 0.1f, 1f);
                height = Limited(height, 0.10f);
                Vector3 world = instance.Position +
                    new Vector3(
                        Mathf.Cos(angle) * radial,
                        height,
                        Mathf.Sin(angle) * radial);
                float radius = Mathf.Min(
                    maxRadius,
                    instance.FireballRadius *
                    (0.06f + 0.08f * instance.Random01(180 + i)));
                radius = Limited(radius, 0.08f);
                float alpha = instance.Debris *
                    0.75f *
                    intensity;
                AddQuad(
                    _layers[5],
                    world,
                    radius,
                    alpha,
                    instance.Random01(200 + i) * Mathf.PI * 2f,
                    _fireTexture);
            }
        }

        private void AddShock(
            ExplosionInstance instance,
            float halfHeight,
            float intensity,
            float shockwaveStrength)
        {
            if (_quadCount >= MaxQuads)
            {
                return;
            }

            float radius = Mathf.Min(
                halfHeight * 0.95f,
                instance.ShockRadius);
            _layers[4].Intensity = shockwaveStrength;
            AddQuad(
                _layers[4],
                instance.Position,
                radius,
                instance.Shock * 0.9f * intensity,
                0f,
                null);
        }

        private void AddQuad(
            MaskLayer layer,
            Vector3 center,
            float radius,
            float alpha,
            float rotation,
            Texture texture)
        {
            if (layer == null ||
                layer.Buffers == null ||
                radius <= 0.0001f ||
                alpha <= 0.001f)
            {
                return;
            }

            if (texture != null)
            {
                layer.Texture = texture;
            }

            _quadCenterSum += center;
            _quadCenterCount++;
            layer.QuadCount++;
            if (!layer.HasBounds)
            {
                layer.BoundsMin = center;
                layer.BoundsMax = center;
                layer.HasBounds = true;
            }
            else
            {
                layer.BoundsMin = Vector3.Min(layer.BoundsMin, center);
                layer.BoundsMax = Vector3.Max(layer.BoundsMax, center);
            }
            if (!_quadHasBounds)
            {
                _quadMin = center;
                _quadMax = center;
                _quadHasBounds = true;
            }
            else
            {
                _quadMin = Vector3.Min(_quadMin, center);
                _quadMax = Vector3.Max(_quadMax, center);
            }

            if (_currentInstance != null)
            {
                _currentInstance.CloudQuads++;
                if (!_currentInstance.HasCloudBounds)
                {
                    _currentInstance.CloudMin = center;
                    _currentInstance.CloudMax = center;
                    _currentInstance.HasCloudBounds = true;
                }
                else
                {
                    _currentInstance.CloudMin = Vector3.Min(
                        _currentInstance.CloudMin,
                        center);
                    _currentInstance.CloudMax = Vector3.Max(
                        _currentInstance.CloudMax,
                        center);
                }
            }

            Vector3 right = _buildRight;
            Vector3 up = _buildUp;
            if (!Mathf.Approximately(rotation, 0f))
            {
                float cos = Mathf.Cos(rotation);
                float sin = Mathf.Sin(rotation);
                Vector3 rotatedRight = right * cos + up * sin;
                Vector3 rotatedUp = up * cos - right * sin;
                right = rotatedRight;
                up = rotatedUp;
            }

            Vector3 rx = right * radius;
            Vector3 uy = up * radius;
            int index = layer.Buffers.Vertices.Count;
            layer.Buffers.Vertices.Add(center - rx - uy);
            layer.Buffers.Vertices.Add(center - rx + uy);
            layer.Buffers.Vertices.Add(center + rx + uy);
            layer.Buffers.Vertices.Add(center + rx - uy);
            layer.Buffers.Uvs.Add(new Vector2(0f, 0f));
            layer.Buffers.Uvs.Add(new Vector2(0f, 1f));
            layer.Buffers.Uvs.Add(new Vector2(1f, 1f));
            layer.Buffers.Uvs.Add(new Vector2(1f, 0f));
            Color32 color = new Color32(
                255,
                (byte)layer.Channel,
                0,
                (byte)Mathf.Clamp(
                    Mathf.RoundToInt(alpha * 255f),
                    0,
                    255));
            layer.Buffers.Colors.Add(color);
            layer.Buffers.Colors.Add(color);
            layer.Buffers.Colors.Add(color);
            layer.Buffers.Colors.Add(color);
            layer.Buffers.Indices.Add(index);
            layer.Buffers.Indices.Add(index + 1);
            layer.Buffers.Indices.Add(index + 2);
            layer.Buffers.Indices.Add(index);
            layer.Buffers.Indices.Add(index + 2);
            layer.Buffers.Indices.Add(index + 3);
            _quadCount++;
        }

        private static int ComparePrefabPriority(
            PrefabParticleSource first,
            PrefabParticleSource second)
        {
            return second.Priority.CompareTo(first.Priority);
        }

        private bool ProjectViewport(
            Vector3 world,
            out Vector3 viewport)
        {
            if (_hasBuildProjection)
            {
                Vector4 clip = _buildViewProjection * new Vector4(
                    world.x,
                    world.y,
                    world.z,
                    1f);
                if (clip.w <= 0.0001f)
                {
                    viewport = Vector3.zero;
                    return false;
                }

                viewport = new Vector3(
                    (clip.x / clip.w) * 0.5f + 0.5f,
                    1f - ((clip.y / clip.w) * 0.5f + 0.5f),
                    0f);
                return true;
            }

            viewport = _camera.WorldToViewportPoint(world);
            return viewport.z > 0f;
        }

        private float SourceScreenMetrics(
            Bounds bounds,
            out float area,
            out bool invalidProjection)
        {
            area = 0f;
            invalidProjection = false;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float minX = 1f;
            float minY = 1f;
            float maxX = 0f;
            float maxY = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                Vector3 viewport;
                if (!ProjectViewport(corner, out viewport))
                {
                    area = 1f;
                    invalidProjection = true;
                    return 10f;
                }

                minX = Mathf.Min(minX, viewport.x);
                maxX = Mathf.Max(maxX, viewport.x);
                minY = Mathf.Min(minY, viewport.y);
                maxY = Mathf.Max(maxY, viewport.y);
            }

            float span = Mathf.Max(maxX - minX, maxY - minY);
            float width = Mathf.Clamp01(maxX) -
                          Mathf.Clamp01(minX);
            float height = Mathf.Clamp01(maxY) -
                           Mathf.Clamp01(minY);
            area = Mathf.Clamp01(width * height);
            return span;
        }

        private void BuildPrefabSources(
            ExplosionDirector director,
            float intensity)
        {
            _prefabDraw.Clear();
            _prefabDrawIds.Clear();
            _prefabFireInstances.Clear();
            _prefabSmokeInstances.Clear();
            _prefabDustInstances.Clear();
            _prefabSourceCount = 0;
            _prefabParticleCount = 0;
            _visibleGroups = 0;
            _quadCount = 0;
            _prefabHasBounds = false;
            _prefabFlash = 0f;
            _prefabOversizeRejected = 0;
            _prefabLargestScreenFraction = 0f;
            _prefabLargestSourceName = "none";
            _prefabCoverage = 0f;
            _prefabCapped = 0;
            _prefabSkippedTrail = 0;
            _prefabSkippedTextureless = 0;
            _prefabSkippedTank = 0;
            _prefabSkippedFlash = 0;
            _prefabSkippedNaturalSmoke = 0;
            _prefabGlobalAttenuated = 0;
            _prefabFirstSourceClamped = 0;
            _prefabInvalidProjection = 0;
            _prefabFirstSourceName = "none";
            _prefabFirstSourceClass = "none";
            _prefabFirstSourceScreen = 0f;
            _prefabFirstSourceArea = 0f;

            IReadOnlyList<ExplosionInstance> active = director.Active;
            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance instance = active[i];
                if (instance == null || instance.Profile == null)
                {
                    continue;
                }

                // Stale-intensity bug guard: every source starts off.
                for (int r = 0; r < instance.PrefabSources.Count; r++)
                {
                    instance.PrefabSources[r].Intensity = 0f;
                }

                if (instance.PrefabSources.Count == 0)
                {
                    continue;
                }

                if (MaskDrawMaxAge > 0.01f &&
                    !instance.Profile.Strategic &&
                    instance != director.Strongest &&
                    instance.Age > GetMaskMaxAge(instance))
                {
                    _suppressedStale++;
                    continue;
                }

                float distance = Vector3.Distance(
                    _camera.transform.position,
                    instance.Position);
                if (distance > _maxRange ||
                    distance < _camera.nearClipPlane + 0.25f)
                {
                    _rejectedCount++;
                    _rejectedDistance++;
                    continue;
                }

                bool strategic =
                    instance.Profile != null &&
                    instance.Profile.Strategic;

                instance.PrefabSources.Sort(ComparePrefabPriority);

                int accepted = 0;
                int smokeAccepted = 0;
                int dustAccepted = 0;
                float instanceCoverage = 0f;
                int maxAccepted = strategic ? 8 : 6;

                if (instance.PrefabLight != null)
                {
                    float lightIntensity = Mathf.Max(
                        0f,
                        instance.PrefabLight.intensity);
                    _prefabFlash = Mathf.Max(
                        _prefabFlash,
                        Mathf.Clamp01(
                            Mathf.Log10(1f + lightIntensity) /
                            10f));
                }

                for (int s = 0; s < instance.PrefabSources.Count; s++)
                {
                    PrefabParticleSource source =
                        instance.PrefabSources[s];
                    if (source == null || source.Renderer == null)
                    {
                        continue;
                    }

                    if (!source.Renderer.enabled ||
                        !source.Renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int particles = source.System != null
                        ? source.System.particleCount
                        : 0;
                    if (particles <= 0)
                    {
                        continue;
                    }

                    if (SuppressedPrefabRendererIds != null &&
                        SuppressedPrefabRendererIds.Contains(
                            source.Renderer.GetInstanceID()))
                    {
                        _prefabSkippedTank++;
                        continue;
                    }

                    if (source.Texture == null)
                    {
                        // A textureless quad draws as a full white
                        // sheet because the shader cannot mask it.
                        _prefabSkippedTextureless++;
                        continue;
                    }

                    if (!strategic && source.IsTrail)
                    {
                        // The raw feed already carries the smoke trail.
                        _prefabSkippedTrail++;
                        continue;
                    }

                    if (!strategic && source.IsMeshOrStretch)
                    {
                        _prefabSkippedTrail++;
                        continue;
                    }

                    if (source.Class == ExplosionParticleClass.Flash)
                    {
                        // The game's own flash stays in the raw feed.
                        // Re-shading it as a mask source turns a single
                        // oversized flash particle into a full-frame wash.
                        _prefabSkippedFlash++;
                        continue;
                    }

                    if (NaturalMode &&
                        source.Class == ExplosionParticleClass.Smoke)
                    {
                        // CCTV/Light Amp keep the raw scene smoke. The
                        // thermal smoke channel is what made natural-color
                        // explosions read as white puffs.
                        _prefabSkippedNaturalSmoke++;
                        continue;
                    }

                    bool classFull =
                        (source.Class ==
                             ExplosionParticleClass.Smoke &&
                         smokeAccepted >= 4) ||
                        (source.Class ==
                             ExplosionParticleClass.Dust &&
                         dustAccepted >= 4);
                    if (accepted >= maxAccepted || classFull)
                    {
                        _prefabCapped++;
                        continue;
                    }

                    float area;
                    bool invalidProjection;
                    float screenFraction = SourceScreenMetrics(
                        source.Renderer.bounds,
                        out area,
                        out invalidProjection);
                    if (invalidProjection)
                    {
                        _prefabInvalidProjection++;
                    }

                    if (area > 0.001f &&
                        screenFraction > _prefabLargestScreenFraction)
                    {
                        _prefabLargestScreenFraction = screenFraction;
                        _prefabLargestSourceName =
                            source.Renderer.name;
                    }

                    // World-space sanity attenuation: zoom must enlarge
                    // a legitimate explosion, never delete it.
                    float worldExtent =
                        source.Renderer.bounds.extents.magnitude;
                    float physicalRadius = Mathf.Max(
                        instance.Profile.FireballRadius,
                        instance.Profile.SmokeRadius);
                    float worldCap = Mathf.Max(
                        physicalRadius * 4f,
                        10f);
                    float attenuation = worldExtent > worldCap
                        ? Mathf.Clamp01(worldCap / worldExtent)
                        : 1f;

                    // A single prefab particle can have world bounds that
                    // project across the whole feed, especially when a
                    // corner sits behind the camera. Cap its contribution
                    // instead of painting the entire FLIR image.
                    if (!strategic && area > 0.001f)
                    {
                        float classMaxArea =
                            source.IsFlashAsFire
                                ? 0.04f
                                : source.Class ==
                                    ExplosionParticleClass.Fire
                                ? 0.15f
                                : source.Class ==
                                    ExplosionParticleClass.Smoke
                                ? 0.35f
                                : source.Class ==
                                    ExplosionParticleClass.Dust
                                ? 0.35f
                                : 0.30f;
                        if (area > classMaxArea ||
                            invalidProjection ||
                            screenFraction > 3f)
                        {
                            attenuation *= Mathf.Clamp01(
                                classMaxArea /
                                Mathf.Max(area, 0.001f));
                            _prefabGlobalAttenuated++;
                            _prefabOversizeRejected++;
                        }

                        if (source.IsFlashAsFire)
                        {
                            // The 1 kg flash uses the fire flipbook but
                            // still projects a large early fireball.
                            // Keep it bounded and dimmer than a normal
                            // sustained fire source.
                            attenuation *= 0.5f;
                        }
                    }

                    bool firstForInstance = accepted == 0;
                    if (!strategic &&
                        (instanceCoverage + area > 0.45f ||
                         _prefabCoverage + area > 1.10f))
                    {
                        if (!firstForInstance)
                        {
                            _prefabCapped++;
                            continue;
                        }

                        float room = Mathf.Min(
                            0.45f - instanceCoverage,
                            1.10f - _prefabCoverage);
                        attenuation *= Mathf.Clamp01(
                            Mathf.Max(room, 0.02f) /
                            Mathf.Max(area, 0.001f));
                        _prefabFirstSourceClamped++;
                    }

                    if (firstForInstance)
                    {
                        _prefabFirstSourceName =
                            source.Renderer.name;
                        _prefabFirstSourceClass =
                            source.Class.ToString();
                        _prefabFirstSourceScreen =
                            screenFraction;
                        _prefabFirstSourceArea = area;
                    }

                    if (source.Class ==
                        ExplosionParticleClass.Smoke)
                    {
                        // Hot smoke emits, cooled smoke absorbs.
                        source.Channel = instance.Age < 1.0f
                            ? 1
                            : 3;
                    }

                    source.Intensity = Mathf.Clamp01(
                        intensity * attenuation);
                    instanceCoverage += area;
                    _prefabCoverage += area;
                    _prefabDraw.Add(source);
                    _prefabDrawIds.Add(
                        source.Renderer.GetInstanceID());
                    _prefabSourceCount++;
                    _prefabParticleCount += particles;
                    accepted++;
                    int instanceId = instance.Id;
                    if (source.Class ==
                        ExplosionParticleClass.Fire)
                    {
                        _prefabFireInstances.Add(instanceId);
                    }
                    else if (source.Class ==
                             ExplosionParticleClass.Smoke)
                    {
                        _prefabSmokeInstances.Add(instanceId);
                    }
                    else if (source.Class ==
                             ExplosionParticleClass.Dust)
                    {
                        _prefabDustInstances.Add(instanceId);
                    }

                    if (source.Class ==
                        ExplosionParticleClass.Smoke)
                    {
                        smokeAccepted++;
                    }

                    if (source.Class ==
                        ExplosionParticleClass.Dust)
                    {
                        dustAccepted++;
                    }

                    Bounds bounds = source.Renderer.bounds;
                    if (!_prefabHasBounds)
                    {
                        _prefabBoundsMin = bounds.min;
                        _prefabBoundsMax = bounds.max;
                        _prefabHasBounds = true;
                    }
                    else
                    {
                        _prefabBoundsMin = Vector3.Min(
                            _prefabBoundsMin,
                            bounds.min);
                        _prefabBoundsMax = Vector3.Max(
                            _prefabBoundsMax,
                            bounds.max);
                    }
                }

                if (accepted > 0)
                {
                    _visibleGroups++;
                }
            }

            if (_prefabDraw.Count > 96)
            {
                _prefabDraw.Sort(ComparePrefabPriority);
                _prefabDraw.RemoveRange(
                    96,
                    _prefabDraw.Count - 96);
                _prefabSourceCount = _prefabDraw.Count;
            }

            _liveSourceCount = _prefabSourceCount;
            _liveParticleCount = _prefabParticleCount;
            director.SetLiveCounts(
                _liveSourceCount,
                _liveParticleCount);
        }

        private Material EnsurePrefabMaterial(
            PrefabParticleSource source)
        {
            if (source.Material != null)
            {
                return source.Material;
            }

            if (_shader == null)
            {
                return null;
            }

            source.Material = new Material(_shader)
            {
                name = "CauliflowerPrefabSource",
                hideFlags = HideFlags.DontSave
            };
            return source.Material;
        }

        private void BuildProfileFallback(
            ExplosionDirector director,
            float intensity)
        {
            _profileFallbackCount = 0;
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Buffers.Clear();
                _layers[i].QuadCount = 0;
                _layers[i].Texture = null;
                _layers[i].HasBounds = false;
            }

            IReadOnlyList<ExplosionInstance> active = director.Active;
            if (active == null || active.Count == 0)
            {
                return;
            }

            EnsureTextures();
            Camera camera = _camera;
            if (camera == null)
            {
                return;
            }

            _tanHalfFov = Mathf.Max(
                0.01f,
                Mathf.Tan(
                    camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            Vector3 cameraPosition = camera.transform.position;
            Vector3 cameraRight = camera.transform.right;
            Vector3 cameraUp = camera.transform.up;
            ExplosionInstance strongest = director.Strongest;

            for (int i = 0; i < active.Count; i++)
            {
                ExplosionInstance instance = active[i];
                if (instance == null ||
                    instance.Profile == null ||
                    instance.Profile.Strategic ||
                    _quadCount >= MaxQuads)
                {
                    continue;
                }

                if (MaskDrawMaxAge > 0.01f &&
                    instance != strongest &&
                    instance.Age > GetMaskMaxAge(instance))
                {
                    continue;
                }

                float distance = Vector3.Distance(
                    cameraPosition,
                    instance.Position);
                if (distance > _maxRange ||
                    distance < camera.nearClipPlane + 0.25f)
                {
                    continue;
                }

                int id = instance.Id;
                bool hasFire = _prefabFireInstances.Contains(id);
                bool hasSmoke = _prefabSmokeInstances.Contains(id);
                bool hasDust = _prefabDustInstances.Contains(id);
                if (hasFire && hasSmoke && hasDust)
                {
                    continue;
                }

                float halfHeight = distance * _tanHalfFov;
                if (halfHeight <= 0.001f)
                {
                    continue;
                }

                _currentInstance = instance;
                if (!hasFire &&
                    !instance.Profile.NoFireball &&
                    instance.Fireball > 0.005f)
                {
                    AddFireball(
                        instance,
                        distance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                    _profileFallbackCount++;
                }

                if (!NaturalMode &&
                    !hasSmoke &&
                    instance.Smoke > 0.005f)
                {
                    AddSmoke(
                        instance,
                        distance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                    _profileFallbackCount++;
                }

                if (!hasDust &&
                    !instance.Profile.NoDust &&
                    instance.Dust > 0.005f)
                {
                    AddDust(
                        instance,
                        halfHeight,
                        intensity,
                        cameraRight,
                        cameraUp);
                    _profileFallbackCount++;
                }

                _currentInstance = null;
            }

            for (int i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].QuadCount > 0)
                {
                    _layers[i].Buffers.Apply();
                }
            }
        }

        private void DrawProceduralLayers(Matrix4x4 viewProjection)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                MaskLayer layer = _layers[i];
                if (layer.Buffers.Mesh == null ||
                    layer.QuadCount <= 0)
                {
                    continue;
                }

                _layerProperties.Clear();
                _layerProperties.SetMatrix(
                    ViewProjectionId,
                    viewProjection);
                _layerProperties.SetTexture(
                    MainTexId,
                    layer.Texture != null
                        ? layer.Texture
                        : Texture2D.whiteTexture);
                _layerProperties.SetFloat(
                    HasTextureId,
                    layer.Texture != null ? 1f : 0f);
                _layerProperties.SetFloat(
                    ChannelId,
                    layer.Channel);
                _layerProperties.SetFloat(
                    IntensityId,
                    Mathf.Clamp01(layer.Intensity));
                _layerProperties.SetFloat(
                    ModeId,
                    layer.Mode);
                _layerProperties.SetFloat(
                    RingInnerId,
                    layer.RingInner);
                _layerProperties.SetFloat(
                    RingOuterId,
                    layer.RingOuter);
                _layerProperties.SetFloat(
                    SoftnessId,
                    layer.Softness);
                _layerProperties.SetFloat(
                    TurbulenceId,
                    layer.Turbulence);
                _layerProperties.SetFloat(AlphaOnlyId, 0f);
                _commandBuffer.DrawMesh(
                    layer.Buffers.Mesh,
                    Matrix4x4.identity,
                    _material,
                    0,
                    0,
                    _layerProperties);
            }
        }

        private void DrawPrefabSources(Matrix4x4 viewProjection)
        {
            for (int i = 0; i < _prefabDraw.Count; i++)
            {
                PrefabParticleSource source = _prefabDraw[i];
                if (source.Renderer == null || source.Intensity <= 0.001f)
                {
                    continue;
                }

                Material material = EnsurePrefabMaterial(source);
                if (material == null)
                {
                    continue;
                }

                material.SetMatrix(ViewProjectionId, viewProjection);
                material.SetTexture(
                    MainTexId,
                    source.Texture != null
                        ? source.Texture
                        : Texture2D.whiteTexture);
                material.SetFloat(
                    HasTextureId,
                    source.Texture != null ? 1f : 0f);
                material.SetFloat(ChannelId, source.Channel);
                material.SetFloat(IntensityId, source.Intensity);
                material.SetFloat(ModeId, 4f);
                material.SetFloat(SoftnessId, 0.08f);
                material.SetFloat(TurbulenceId, 0f);
                material.SetFloat(
                    AlphaOnlyId,
                    source.Class == ExplosionParticleClass.Smoke ||
                    source.Class == ExplosionParticleClass.Dust ||
                    source.Class == ExplosionParticleClass.Vapour
                        ? 1f
                        : 0f);

                int submeshes =
                    source.Renderer.sharedMaterials != null
                        ? Mathf.Max(
                            1,
                            source.Renderer.sharedMaterials.Length)
                        : 1;
                for (int submesh = 0; submesh < submeshes; submesh++)
                {
                    _commandBuffer.DrawRenderer(
                        source.Renderer,
                        material,
                        submesh,
                        0);
                }
            }
        }

        private void Draw(RenderTexture feedTexture)
        {
            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f), MaskDepthPrefill.FarDepth);
            if (!MaskDepthPrefill.Prefill(
                    _commandBuffer,
                    _texture))
            {
                ClearMaskTarget();
                return;
            }

            Matrix4x4 viewProjection = _hasBuildProjection
                ? _buildViewProjection
                : GL.GetGPUProjectionMatrix(
                    _camera.projectionMatrix,
                    true) *
                  _camera.worldToCameraMatrix;

            DrawPrefabSources(viewProjection);
            DrawProceduralLayers(viewProjection);
            Shader.SetGlobalVector(
                PilotVisionGlobals.MaskSize,
                new Vector4(
                    1f / Mathf.Max(1, _texture.width),
                    1f / Mathf.Max(1, _texture.height),
                    _texture.width,
                    _texture.height));
            Graphics.ExecuteCommandBuffer(_commandBuffer);
        }

        private void ClearMaskTarget()
        {
            _commandBuffer.Clear();
            _quadCount = 0;
            _liveSourceCount = 0;
            if (_texture == null)
            {
                return;
            }

            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f), MaskDepthPrefill.FarDepth);
            Graphics.ExecuteCommandBuffer(_commandBuffer);
            _commandBuffer.Clear();
        }

        private void EnsureTexture(
            RenderTexture feedTexture,
            float resolutionScale)
        {
            float scale = Mathf.Clamp(resolutionScale, 0.2f, 1f);
            int width = Mathf.Max(
                64,
                Mathf.RoundToInt(feedTexture.width * scale));
            int height = Mathf.Max(
                36,
                Mathf.RoundToInt(feedTexture.height * scale));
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
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Linear)
            {
                name = "PilotVisionExplosionMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false,
                hideFlags = HideFlags.DontSave
            };
            _texture.Create();
        }

        private void EnsureTextures()
        {
            if (Time.unscaledTime < _lastTextureScan &&
                _fireTexture != null &&
                _smokeTexture != null)
            {
                return;
            }

            _lastTextureScan = Time.unscaledTime + 2f;
            if (_fireTexture == null)
            {
                _fireTexture = _generatedFire;
            }

            if (_smokeTexture == null)
            {
                _smokeTexture = _generatedSmoke;
            }

            if (_dustTexture == null)
            {
                _dustTexture = _generatedSmoke;
            }

            if (_flashTexture == null)
            {
                _flashTexture = _generatedFlash;
            }

            try
            {
                ParticleSystemRenderer[] renderers =
                    UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < renderers.Length; i++)
                {
                    ParticleSystemRenderer renderer = renderers[i];
                    if (renderer == null ||
                        renderer.sharedMaterial == null)
                    {
                        continue;
                    }

                    Texture texture = renderer.sharedMaterial.mainTexture;
                    if (texture == null)
                    {
                        continue;
                    }

                    string name = (
                        renderer.gameObject.name + " " +
                        renderer.sharedMaterial.name).ToLowerInvariant();
                    if (name.Contains("fireball") ||
                        name.Contains("fire_billowy") ||
                        name.Contains("flame"))
                    {
                        _fireTexture = texture;
                    }
                    else if (name.Contains("flash") ||
                             name.Contains("muzzle"))
                    {
                        _flashTexture = texture;
                    }
                    else if (name.Contains("smoke") ||
                             name.Contains("dust"))
                    {
                        _smokeTexture = texture;
                        _dustTexture = texture;
                    }
                }
            }
            catch
            {
            }
        }

        private void ClearLayers()
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Buffers.Clear();
                _layers[i].Texture = null;
                _layers[i].Intensity = 1f;
                _layers[i].QuadCount = 0;
                _layers[i].HasBounds = false;
            }

            _layers[4].Intensity = 0.75f;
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

        private static Texture CreateSoftTexture(
            string name,
            float power,
            float noiseAmount,
            int seed)
        {
            const int size = 128;
            Texture2D texture = new Texture2D(
                size,
                size,
                TextureFormat.ARGB32,
                false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float radial = Mathf.Clamp01(1f - r);
                    float n = Mathf.PerlinNoise(
                        x * 0.045f + seed,
                        y * 0.045f + seed * 0.37f);
                    float alpha = Mathf.Pow(radial, power) *
                        (1f - noiseAmount + noiseAmount * n);
                    byte value = (byte)Mathf.Clamp(
                        Mathf.RoundToInt(alpha * 255f),
                        0,
                        255);
                    pixels[y * size + x] = new Color32(
                        255,
                        255,
                        255,
                        value);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static float ElapsedMs(long start)
        {
            return (float)(
                (Stopwatch.GetTimestamp() - start) *
                1000.0 /
                Stopwatch.Frequency);
        }

        public void Dispose()
        {
            ReleaseTexture();
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Buffers.Release();
            }

            if (_generatedFire != null)
            {
                UnityEngine.Object.Destroy(_generatedFire);
                _generatedFire = null;
            }

            if (_generatedSmoke != null)
            {
                UnityEngine.Object.Destroy(_generatedSmoke);
                _generatedSmoke = null;
            }

            if (_generatedFlash != null)
            {
                UnityEngine.Object.Destroy(_generatedFlash);
                _generatedFlash = null;
            }

            _liveRenderers.Clear();
            for (int i = 0; i < _liveSources.Count; i++)
            {
                DestroyLiveMaterial(_liveSources[i]);
            }

            _liveSources.Clear();
        }
    }
}
