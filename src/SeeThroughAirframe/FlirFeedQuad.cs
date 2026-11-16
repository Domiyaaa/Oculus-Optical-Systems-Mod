using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class FlirFeedQuad
    {
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");

        private GameObject _root;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Material _material;
        private readonly Vector3[] _innerCorners = new Vector3[4];
        private readonly Vector3[] _outerCorners = new Vector3[4];

        public bool IsValid => _root != null && _material != null;
        public bool HasValidMaterial =>
            _material != null &&
            _material.shader != null &&
            _material.shader.isSupported;
        public string ShaderName =>
            _material != null && _material.shader != null
                ? _material.shader.name
                : "null";

        public void Ensure(Camera mainCamera, Shader shader, int layer)
        {
            if (_root == null)
            {
                _root = new GameObject("SeeThroughAirframe_FLIRFeed");
                _root.hideFlags = HideFlags.DontSave;
                _root.layer = layer;

                _meshFilter = _root.AddComponent<MeshFilter>();
                _meshRenderer = _root.AddComponent<MeshRenderer>();
                _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                _meshRenderer.receiveShadows = false;
                _meshRenderer.lightProbeUsage = LightProbeUsage.Off;
                _meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                _meshRenderer.enabled = false;

                _mesh = CreateQuadMesh();
                _meshFilter.sharedMesh = _mesh;
            }

            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = true;
            }

            if (shader != null &&
                (_material == null ||
                 _material.shader == null ||
                 _material.shader != shader ||
                 !_material.shader.isSupported))
            {
                RecreateMaterial(shader);
            }

            if (mainCamera != null)
            {
                _root.transform.SetParent(mainCamera.transform, false);
            }

            SetVisible(false);
        }

        public void SetTexture(Texture texture)
        {
            if (_material != null)
            {
                _material.mainTexture = texture;
                _material.SetTexture("_MainTex", texture);
            }
        }

        private bool _performanceMode;
        private bool _largeHmdFastMode;

        public void SetPerformanceMode(bool enabled)
        {
            _performanceMode = enabled;
            ApplyPerformanceMode();
        }

        public void SetLargeHmdFastMode(bool enabled)
        {
            _largeHmdFastMode = enabled;
            ApplyPerformanceMode();
        }

        private void ApplyPerformanceMode()
        {
            if (_material == null)
            {
                return;
            }

            _material.SetFloat(
                "_PilotVisionPerfMode",
                _largeHmdFastMode
                    ? 2f
                    : (_performanceMode ? 1f : 0f));
        }

        public void RecreateMaterial(Shader shader)
        {
            if (shader == null)
            {
                return;
            }

            if (_material != null)
            {
                Object.Destroy(_material);
                _material = null;
            }

            _material = new Material(shader);
            _material.name = "PilotVisionFeed";
            _material.hideFlags = HideFlags.DontSave;
            if (_meshRenderer != null)
            {
                _meshRenderer.sharedMaterial = _material;
            }

            Configure(CompareFunction.Always, 2900);
            ApplyPerformanceMode();
        }

        public void Configure(CompareFunction zTest, int renderQueue)
        {
            if (_material == null)
            {
                return;
            }

            _material.SetFloat(ZTestId, (float)zTest);
            _material.renderQueue = renderQueue;
        }

        public void SetVisible(bool visible)
        {
            if (_root != null && _root.activeSelf != visible)
            {
                _root.SetActive(visible);
            }
        }

        public void UpdateTransform(
            Camera renderCamera,
            float distance,
            float windowWidthFraction,
            float windowHeightFraction,
            float offsetX,
            float offsetY,
            float padding)
        {
            if (_root == null || renderCamera == null)
            {
                return;
            }

            _root.transform.SetParent(renderCamera.transform, false);

            distance = Mathf.Clamp(
                distance,
                renderCamera.nearClipPlane + 0.02f,
                Mathf.Max(renderCamera.nearClipPlane + 0.03f, renderCamera.farClipPlane - 0.05f));
            float viewportHeight = 2f * distance * Mathf.Tan(renderCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float viewportWidth = viewportHeight * Mathf.Max(renderCamera.aspect, 0.1f);

            float windowWidth = viewportWidth * Mathf.Clamp(windowWidthFraction, 0.001f, 32f);
            float windowHeight = viewportHeight * Mathf.Clamp(windowHeightFraction, 0.001f, 32f);
            float paddedWidth = windowWidth * (1f + padding * 2f);
            float paddedHeight = windowHeight * (1f + padding * 2f);

            _root.transform.localPosition = new Vector3(
                Mathf.Clamp(offsetX, -2f, 2f) * windowWidth,
                Mathf.Clamp(offsetY, -2f, 2f) * windowHeight,
                distance);
            _root.transform.localRotation = Quaternion.identity;
            _root.transform.localScale = new Vector3(paddedWidth, paddedHeight, 1f);
        }

        public void UpdateTransformToScreenRect(
            Camera renderCamera,
            float distance,
            Rect screenRect,
            float padding)
        {
            if (_root == null || renderCamera == null)
            {
                return;
            }

            _root.transform.SetParent(renderCamera.transform, false);
            distance = Mathf.Clamp(
                distance,
                renderCamera.nearClipPlane + 0.02f,
                Mathf.Max(
                    renderCamera.nearClipPlane + 0.03f,
                    renderCamera.farClipPlane - 0.05f));
            float viewportHeight = 2f * distance * Mathf.Tan(
                renderCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float viewportWidth = viewportHeight *
                                  Mathf.Max(renderCamera.aspect, 0.1f);
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            float paddedWidth = Mathf.Max(
                1f,
                screenRect.width * (1f + Mathf.Max(0f, padding) * 2f));
            float paddedHeight = Mathf.Max(
                1f,
                screenRect.height * (1f + Mathf.Max(0f, padding) * 2f));
            float centerX = screenRect.center.x / screenWidth;
            float centerY = 1f - screenRect.center.y / screenHeight;
            _root.transform.localPosition = new Vector3(
                (centerX - 0.5f) * viewportWidth,
                (centerY - 0.5f) * viewportHeight,
                distance);
            _root.transform.localRotation = Quaternion.identity;
            _root.transform.localScale = new Vector3(
                paddedWidth / screenWidth * viewportWidth,
                paddedHeight / screenHeight * viewportHeight,
                1f);
        }

        public bool TryGetInnerWindowScreenRect(
            Camera renderCamera,
            float padding,
            out Rect rect)
        {
            rect = default;
            if (_root == null || renderCamera == null)
            {
                return false;
            }

            float half = 0.5f / (1f + Mathf.Max(0f, padding) * 2f);
            Vector3[] corners = _innerCorners;
            corners[0] = new Vector3(-half, -half, 0f);
            corners[1] = new Vector3(half, -half, 0f);
            corners[2] = new Vector3(-half, half, 0f);
            corners[3] = new Vector3(half, half, 0f);

            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 world = _root.transform.TransformPoint(corners[i]);
                Vector3 screen = renderCamera.WorldToScreenPoint(world);
                if (screen.z <= 0f)
                {
                    return false;
                }

                minX = Mathf.Min(minX, screen.x);
                maxX = Mathf.Max(maxX, screen.x);
                minY = Mathf.Min(minY, screen.y);
                maxY = Mathf.Max(maxY, screen.y);
            }

            if (maxX - minX < 1f || maxY - minY < 1f)
            {
                return false;
            }

            rect = Rect.MinMaxRect(
                minX,
                Screen.height - maxY,
                maxX,
                Screen.height - minY);
            return true;
        }

        public bool TryGetOuterWindowScreenRect(
            Camera renderCamera,
            out Rect rect)
        {
            rect = default;
            if (_root == null || renderCamera == null)
            {
                return false;
            }

            Vector3[] corners = _outerCorners;
            corners[0] = new Vector3(-0.5f, -0.5f, 0f);
            corners[1] = new Vector3(0.5f, -0.5f, 0f);
            corners[2] = new Vector3(-0.5f, 0.5f, 0f);
            corners[3] = new Vector3(0.5f, 0.5f, 0f);

            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 world = _root.transform.TransformPoint(corners[i]);
                Vector3 screen = renderCamera.WorldToScreenPoint(world);
                if (screen.z <= 0f)
                {
                    return false;
                }

                minX = Mathf.Min(minX, screen.x);
                maxX = Mathf.Max(maxX, screen.x);
                minY = Mathf.Min(minY, screen.y);
                maxY = Mathf.Max(maxY, screen.y);
            }

            if (maxX - minX < 1f || maxY - minY < 1f)
            {
                return false;
            }

            rect = Rect.MinMaxRect(
                minX,
                Screen.height - maxY,
                maxX,
                Screen.height - minY);
            return true;
        }

        public void Dispose()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
                _root = null;
            }

            if (_mesh != null)
            {
                Object.Destroy(_mesh);
                _mesh = null;
            }

            if (_material != null)
            {
                Object.Destroy(_material);
                _material = null;
            }
        }

        private static Mesh CreateQuadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "PilotVisionFeedQuad";
            mesh.hideFlags = HideFlags.DontSave;

            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };

            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };

            mesh.normals = new[]
            {
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, -1f)
            };

            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
