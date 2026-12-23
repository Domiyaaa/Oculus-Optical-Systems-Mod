using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SeeThroughAirframe
{
    internal sealed class FlirCameraRig
    {
        private GameObject _root;
        private Camera _camera;
        private UniversalAdditionalCameraData _cameraData;
        private RenderTexture _texture;
        private RenderTexture _depthTexture;
        private int _textureWidth;
        private int _textureHeight;
        private bool _textureHdrLinear;
        private float _baseFov = 1f;
        private float _appliedFov = 1f;
        private Camera _cachedMainCamera;
        private UniversalAdditionalCameraData _cachedMainData;
        private int _cachedRendererIndex = -1;
        private UniversalAdditionalCameraData _appliedRendererData;
        private int _appliedRendererIndex = -1;
        private bool _cameraDataConfigured;
        private ICameraHistoryReadAccess _historyReadAccess;
        private ICameraHistoryReadAccess.HistoryRequestDelegate _historyRequestHandler;
        private bool _historySubscribed;

        public Camera Camera => _camera;
        public RenderTexture Texture => _texture;
        public RenderTexture DepthTexture => _depthTexture;
        public bool IsValid => _camera != null && _texture != null;
        public float BaseFov => _baseFov;
        public float AppliedFov => _appliedFov;
        public bool HdrLinearTexture => _textureHdrLinear;

        public float ProjectionFov
        {
            get
            {
                if (_camera == null)
                {
                    return 0f;
                }

                float m11 = Mathf.Abs(_camera.projectionMatrix.m11);
                if (m11 <= 0.000001f)
                {
                    return 0f;
                }

                return Mathf.Atan(1f / m11) * 2f * Mathf.Rad2Deg;
            }
        }

        public float EffectiveZoom
        {
            get
            {
                float fov = _camera != null
                    ? _camera.fieldOfView
                    : _appliedFov;
                if (fov <= 0.00001f)
                {
                    return 1f;
                }

                return Mathf.Max(1f, _baseFov / fov);
            }
        }

        public void Ensure(Camera mainCamera)
        {
            if (_root == null || _camera == null)
            {
                _root = new GameObject("SeeThroughAirframe_FLIRCamera");
                _root.hideFlags = HideFlags.DontSave;
                _root.transform.SetParent(mainCamera.transform, false);

                _camera = _root.AddComponent<Camera>();
                _camera.enabled = false;
                _camera.depth = 100f;
                _camera.allowHDR = false;
                _camera.allowMSAA = false;
                _camera.useOcclusionCulling = mainCamera.useOcclusionCulling;
                _camera.forceIntoRenderTexture = true;

                _cameraData = _camera.GetUniversalAdditionalCameraData();
                _cachedMainCamera = null;
                _cachedMainData = null;
                _cachedRendererIndex = 0;
                _appliedRendererData = null;
                _appliedRendererIndex = -1;
                _cameraDataConfigured = false;
                if (_cameraData != null)
                {
                    _cameraData.renderShadows = false;
                    _cameraData.renderPostProcessing = false;
                    _cameraData.requiresDepthTexture = true;
                    _cameraData.requiresColorTexture = false;
                }
                AttachHistory();
            }

            _root.transform.SetParent(mainCamera.transform, false);
            _root.transform.localPosition = Vector3.zero;
            _root.transform.localRotation = Quaternion.identity;
        }

        public void Configure(
            Camera mainCamera,
            int nativeWidth,
            int nativeHeight,
            float sensorFov,
            float zoom,
            float resolutionScale,
            FilterMode filterMode,
            int cullingMask,
            bool renderSkybox,
            bool matchGameColorPipeline)
        {
            if (_camera == null)
            {
                return;
            }

            int widthPixels = Mathf.Max(1, nativeWidth);
            int heightPixels = Mathf.Max(1, nativeHeight);
            float aspect = widthPixels / (float)heightPixels;
            float baseFov = sensorFov > 0.1f
                ? sensorFov
                : mainCamera.fieldOfView;

            if (_root.transform.parent != mainCamera.transform)
            {
                _root.transform.SetParent(mainCamera.transform, false);
            }

            _camera.transform.localPosition = Vector3.zero;
            _camera.transform.localRotation = Quaternion.identity;
            _baseFov = Mathf.Max(0.001f, baseFov);
            _appliedFov = Mathf.Clamp(
                _baseFov / Mathf.Max(zoom, 1f),
                0.01f,
                170f);
            // Compare/assign against the live Camera every Configure. A cached
            // "last value" is invalid after Unity recreates _camera on scene
            // reload, which previously left the new camera at Unity defaults
            // (cullingMask=-1, near 0.3, far 1000, Skybox clear, FOV 60).
            if (_camera.nearClipPlane != mainCamera.nearClipPlane)
            {
                _camera.nearClipPlane = mainCamera.nearClipPlane;
            }
            if (_camera.farClipPlane != mainCamera.farClipPlane)
            {
                _camera.farClipPlane = mainCamera.farClipPlane;
            }
            if (_camera.fieldOfView != _appliedFov)
            {
                _camera.fieldOfView = _appliedFov;
            }
            CameraClearFlags clearFlags = renderSkybox
                ? CameraClearFlags.Skybox
                : CameraClearFlags.SolidColor;
            if (_camera.clearFlags != clearFlags)
            {
                _camera.clearFlags = clearFlags;
            }
            if (_camera.backgroundColor != Color.black)
            {
                _camera.backgroundColor = Color.black;
            }
            if (_camera.cullingMask != cullingMask)
            {
                _camera.cullingMask = cullingMask;
            }
            _camera.useOcclusionCulling = mainCamera.useOcclusionCulling;

            UniversalAdditionalCameraData cameraData =
                _cameraData != null
                    ? _cameraData
                    : _camera.GetUniversalAdditionalCameraData();
            if (!ReferenceEquals(mainCamera, _cachedMainCamera))
            {
                _cachedMainCamera = mainCamera;
                _cachedMainData = mainCamera != null
                    ? mainCamera.GetUniversalAdditionalCameraData()
                    : null;
                _cachedRendererIndex = 0;
                if (_cachedMainData != null)
                {
                    object rawIndex = ReadPrivateField(
                        _cachedMainData,
                        "m_RendererIndex");
                    if (rawIndex is int && (int)rawIndex >= 0)
                    {
                        _cachedRendererIndex = (int)rawIndex;
                    }
                }
            }

            // The outdoor post-processing is applied once by the game's
            // postProcessingRenderer overlay to the whole camera stack
            // (including the feed quad). Keep this capture camera raw and
            // hand CCTV/Light Amp the same linear HDR scene values as Main
            // Camera.
            bool allowHdr = matchGameColorPipeline
                ? mainCamera.allowHDR
                : false;
            if (_camera.allowHDR != allowHdr)
            {
                _camera.allowHDR = allowHdr;
            }

            if (cameraData != null)
            {
                _cameraData = cameraData;
                if (!_cameraDataConfigured ||
                    !ReferenceEquals(_appliedRendererData, cameraData))
                {
                    cameraData.renderPostProcessing = false;
                    cameraData.renderShadows = matchGameColorPipeline;
                    cameraData.antialiasing = AntialiasingMode.None;
                    cameraData.requiresDepthTexture = true;
                    cameraData.requiresColorTexture = false;
                    _cameraDataConfigured = true;
                }
                else
                {
                    cameraData.renderShadows = matchGameColorPipeline;
                }

                if (!ReferenceEquals(_appliedRendererData, cameraData) ||
                    _appliedRendererIndex != _cachedRendererIndex)
                {
                    cameraData.SetRenderer(_cachedRendererIndex);
                    _appliedRendererData = cameraData;
                    _appliedRendererIndex = _cachedRendererIndex;
                }

                AttachHistory();
            }

            EnsureTexture(
                widthPixels,
                heightPixels,
                resolutionScale,
                filterMode,
                matchGameColorPipeline);
            float effectiveAspect = _texture != null
                ? _texture.width / (float)Mathf.Max(1, _texture.height)
                : aspect;
            if (Mathf.Abs(_camera.aspect - effectiveAspect) > 0.00001f)
            {
                _camera.aspect = effectiveAspect;
            }

            if (!ReferenceEquals(_camera.targetTexture, _texture))
            {
                _camera.targetTexture = _texture;
            }
        }

        public void SetWorldPose(
            Vector3 worldPosition,
            Quaternion worldRotation)
        {
            if (_camera == null)
            {
                return;
            }

            _camera.transform.position = worldPosition;
            _camera.transform.rotation = worldRotation;
        }

        public void SetEnabled(bool enabled)
        {
            if (_camera != null && _camera.enabled != enabled)
            {
                _camera.enabled = enabled;
            }
        }

        public void RefreshRenderTarget()
        {
            if (_camera != null && !ReferenceEquals(_camera.targetTexture, _texture))
            {
                _camera.targetTexture = _texture;
            }
        }

        // Returns URP's per-camera RawDepthHistory texture. Under RenderGraph
        // the legacy _CameraDepthTexture global is cleared after each graph
        // execution, so camera history is the supported way to read the depth
        // texture URP produced for this camera.
        public RenderTexture GetHistoryDepthTexture(out string diagnostic)
        {
            diagnostic = "none";
            if (_cameraData == null)
            {
                diagnostic = "camera data missing";
                return null;
            }

            ICameraHistoryReadAccess history;
            try
            {
                history = _cameraData.history;
            }
            catch (Exception exception)
            {
                diagnostic = "history accessor error: " + exception.Message;
                return null;
            }

            if (history == null)
            {
                diagnostic = "history accessor null";
                return null;
            }

            RawDepthHistory rawHistory;
            try
            {
                rawHistory = history.GetHistoryForRead<RawDepthHistory>();
            }
            catch (Exception exception)
            {
                diagnostic = "GetHistoryForRead error: " + exception.Message;
                return null;
            }

            if (rawHistory == null)
            {
                diagnostic = "RawDepthHistory not available";
                return null;
            }

            RTHandle handle;
            try
            {
                handle = rawHistory.GetCurrentTexture(0);
            }
            catch (Exception exception)
            {
                diagnostic = "GetCurrentTexture error: " + exception.Message;
                return null;
            }

            if (handle == null)
            {
                diagnostic = "RawDepthHistory RTHandle null";
                return null;
            }

            RenderTexture depthTexture;
            try
            {
                depthTexture = handle.rt;
            }
            catch (Exception exception)
            {
                diagnostic = "RTHandle.rt error: " + exception.Message;
                return null;
            }

            if (depthTexture == null)
            {
                diagnostic = "RawDepthHistory RenderTexture null";
                return null;
            }

            return depthTexture;
        }

        private static object ReadPrivateField(object target, string fieldName)
        {
            if (target == null)
            {
                return null;
            }

            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) : null;
        }

        public void Dispose()
        {
            DetachHistory();

            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
                _camera = null;
                _cameraData = null;
            }

            if (_texture != null)
            {
                _texture.Release();
                UnityEngine.Object.Destroy(_texture);
                _texture = null;
                _textureWidth = 0;
                _textureHeight = 0;
                _textureHdrLinear = false;
            }

            if (_depthTexture != null)
            {
                _depthTexture.Release();
                UnityEngine.Object.Destroy(_depthTexture);
                _depthTexture = null;
            }
        }

        private void AttachHistory()
        {
            if (_cameraData == null)
            {
                return;
            }

            ICameraHistoryReadAccess access;
            try
            {
                access = _cameraData.history;
            }
            catch
            {
                return;
            }

            if (access == null)
            {
                return;
            }

            if (_historySubscribed &&
                ReferenceEquals(access, _historyReadAccess))
            {
                return;
            }

            DetachHistory();
            if (_historyRequestHandler == null)
            {
                _historyRequestHandler =
                    new ICameraHistoryReadAccess.HistoryRequestDelegate(
                        OnGatherHistoryRequests);
            }

            try
            {
                access.OnGatherHistoryRequests += _historyRequestHandler;
                _historyReadAccess = access;
                _historySubscribed = true;
            }
            catch
            {
                _historyReadAccess = null;
                _historySubscribed = false;
            }
        }

        private void DetachHistory()
        {
            if (_historySubscribed &&
                _historyReadAccess != null &&
                _historyRequestHandler != null)
            {
                try
                {
                    _historyReadAccess.OnGatherHistoryRequests -=
                        _historyRequestHandler;
                }
                catch
                {
                }
            }

            _historyReadAccess = null;
            _historySubscribed = false;
        }

        private void OnGatherHistoryRequests(
            IPerFrameHistoryAccessTracker tracker)
        {
            if (tracker != null)
            {
                tracker.RequestAccess<RawDepthHistory>();
            }
        }

        private void EnsureTexture(
            int nativeWidth,
            int nativeHeight,
            float resolutionScale,
            FilterMode filterMode,
            bool hdrLinear)
        {
            float scale = Mathf.Clamp(resolutionScale, 0.1f, 1f);
            int width = Mathf.Max(1, Mathf.RoundToInt(nativeWidth * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(nativeHeight * scale));

            float minFactor = Mathf.Max(
                1f,
                Mathf.Max(128f / width, 128f / height));
            width = Mathf.Max(1, Mathf.RoundToInt(width * minFactor));
            height = Mathf.Max(1, Mathf.RoundToInt(height * minFactor));

            const int maxWidth = 2560;
            const int maxHeight = 2048;
            float fit = Mathf.Min(
                1f,
                Mathf.Min(maxWidth / (float)width, maxHeight / (float)height));
            width = Mathf.Max(1, Mathf.RoundToInt(width * fit));
            height = Mathf.Max(1, Mathf.RoundToInt(height * fit));

            if (_texture != null &&
                _textureWidth == width &&
                _textureHeight == height &&
                _textureHdrLinear == hdrLinear)
            {
                _texture.filterMode = filterMode;
                EnsureDepthTexture(width, height);
                return;
            }

            if (_texture != null)
            {
                _texture.Release();
                UnityEngine.Object.Destroy(_texture);
            }

            RenderTextureFormat format = hdrLinear
                ? RenderTextureFormat.ARGBHalf
                : RenderTextureFormat.ARGB32;
            RenderTextureReadWrite readWrite = hdrLinear
                ? RenderTextureReadWrite.Linear
                : RenderTextureReadWrite.Default;
            _texture = new RenderTexture(
                width,
                height,
                24,
                format,
                readWrite)
            {
                name = hdrLinear
                    ? "PilotVisionCCTVLinear"
                    : "PilotVisionFLIR",
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _texture.Create();
            EnsureDepthTexture(width, height);

            _textureWidth = width;
            _textureHeight = height;
            _textureHdrLinear = hdrLinear;
        }

        private void EnsureDepthTexture(int width, int height)
        {
            if (_depthTexture != null &&
                _depthTexture.width == width &&
                _depthTexture.height == height)
            {
                return;
            }

            if (_depthTexture != null)
            {
                _depthTexture.Release();
                UnityEngine.Object.Destroy(_depthTexture);
            }

            _depthTexture = new RenderTexture(
                width,
                height,
                0,
                RenderTextureFormat.RFloat,
                RenderTextureReadWrite.Linear)
            {
                name = "PilotVisionFLIRDepth",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _depthTexture.Create();
        }
    }
}
