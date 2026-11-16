using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SeeThroughAirframe
{
    internal sealed class FlirCameraRig
    {
        private GameObject _root;
        private Camera _camera;
        private UniversalAdditionalCameraData _cameraData;
        private RenderTexture _texture;
        private int _textureWidth;
        private int _textureHeight;

        public Camera Camera => _camera;
        public RenderTexture Texture => _texture;
        public bool IsValid => _camera != null && _texture != null;
        public int AllocationCount { get; private set; }
        public float LastAllocationMs { get; private set; }
        public int LastAllocationWidth { get; private set; }
        public int LastAllocationHeight { get; private set; }
        public int LastReleaseWidth { get; private set; }
        public int LastReleaseHeight { get; private set; }
        public int RequestedWidth { get; private set; }
        public int RequestedHeight { get; private set; }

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

                UniversalAdditionalCameraData cameraData =
                    _root.AddComponent<UniversalAdditionalCameraData>();
                _cameraData = cameraData;
                SetPrivateField(cameraData, "m_RenderShadows", false);
                SetPrivateField(cameraData, "m_RenderPostProcessing", false);
                SetPrivateField(cameraData, "m_RequiresDepthTexture", false);
                SetPrivateField(cameraData, "m_RequiresColorTexture", false);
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
            bool renderSkybox)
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
            _camera.fieldOfView = Mathf.Clamp(
                baseFov / Mathf.Max(zoom, 1f),
                0.5f,
                170f);
            _camera.nearClipPlane = mainCamera.nearClipPlane;
            _camera.farClipPlane = mainCamera.farClipPlane;
            _camera.clearFlags = renderSkybox
                ? CameraClearFlags.Skybox
                : CameraClearFlags.SolidColor;
            // Alpha 0 marks clear pixels so the feed shader can replace the
            // FLIR background with a polarity-correct black or white sky.
            _camera.backgroundColor = renderSkybox
                ? Color.black
                : new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = cullingMask;
            _camera.useOcclusionCulling = mainCamera.useOcclusionCulling;

            UniversalAdditionalCameraData cameraData =
                _cameraData != null
                    ? _cameraData
                    : _camera.GetUniversalAdditionalCameraData();
            if (cameraData != null)
            {
                _cameraData = cameraData;
                cameraData.renderPostProcessing = false;
                cameraData.renderShadows = false;
                cameraData.antialiasing = AntialiasingMode.None;
                cameraData.requiresDepthTexture = false;
                cameraData.requiresColorTexture = false;
            }

            EnsureTexture(
                widthPixels,
                heightPixels,
                resolutionScale,
                filterMode);
            _camera.aspect = _texture != null
                ? _texture.width / (float)Mathf.Max(1, _texture.height)
                : aspect;
            _camera.targetTexture = _texture;
        }

        public void SetPodPose(
            Vector3 worldPosition,
            Quaternion worldRotation,
            float fieldOfView)
        {
            if (_camera == null)
            {
                return;
            }

            _camera.transform.position = worldPosition;
            _camera.transform.rotation = worldRotation;
            _camera.fieldOfView = Mathf.Clamp(fieldOfView, 0.5f, 170f);
        }

        public void SetEnabled(bool enabled)
        {
            if (_camera != null)
            {
                _camera.enabled = enabled;
            }
        }

        public void RefreshRenderTarget()
        {
            if (_camera != null)
            {
                _camera.enabled = true;
                _camera.targetTexture = _texture;
            }
        }

        public void Dispose()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
                _root = null;
                _camera = null;
                _cameraData = null;
            }

            if (_texture != null)
            {
                _texture.Release();
                Object.Destroy(_texture);
                _texture = null;
                _textureWidth = 0;
                _textureHeight = 0;
            }

        }

        private void EnsureTexture(
            int nativeWidth,
            int nativeHeight,
            float resolutionScale,
            FilterMode filterMode)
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
            RequestedWidth = width;
            RequestedHeight = height;

            if (_texture != null)
            {
                if (_textureWidth == width && _textureHeight == height)
                {
                    _texture.filterMode = filterMode;
                    return;
                }

                // Adaptive resolution steps by only a few percent. Do not
                // destroy and recreate the full render target for a tiny size
                // change; keep the current target until the change is large
                // enough to matter. This removes the periodic 2 s allocation
                // spike from the adaptive loop.
                int toleranceWidth = Mathf.Max(16, _textureWidth / 12);
                int toleranceHeight = Mathf.Max(16, _textureHeight / 12);
                if (Mathf.Abs(width - _textureWidth) <= toleranceWidth &&
                    Mathf.Abs(height - _textureHeight) <= toleranceHeight)
                {
                    _texture.filterMode = filterMode;
                    return;
                }
            }

            if (_texture != null)
            {
                LastReleaseWidth = _texture.width;
                LastReleaseHeight = _texture.height;
                _texture.Release();
                Object.Destroy(_texture);
            }

            long allocationStart = System.Diagnostics.Stopwatch.GetTimestamp();
            _texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "PilotVisionFLIR",
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _texture.Create();
            LastAllocationMs = (float)(
                (System.Diagnostics.Stopwatch.GetTimestamp() - allocationStart) *
                1000.0 / System.Diagnostics.Stopwatch.Frequency);
            LastAllocationWidth = width;
            LastAllocationHeight = height;
            AllocationCount++;

            _textureWidth = width;
            _textureHeight = height;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
