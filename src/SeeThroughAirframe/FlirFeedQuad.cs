using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class FlirFeedQuad
    {
        public const float WindowPadding = 0.10f;
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");
        private static readonly int ShaderRevisionId =
            Shader.PropertyToID("_STARevision");

        private GameObject _root;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Material _material;

        public bool IsValid => _root != null && _material != null;
        public bool HasValidMaterial =>
            _material != null &&
            _material.shader != null &&
            _material.shader.isSupported;
        public string ShaderName =>
            _material != null && _material.shader != null
                ? _material.shader.name
                : "null";
        public int Layer => _root != null ? _root.layer : -1;
        public string ParentName =>
            _root != null && _root.transform.parent != null
                ? _root.transform.parent.name
                : "none";
        public int Queue =>
            _material != null ? _material.renderQueue : -1;
        public int ShaderRevision =>
            _material != null
                ? Mathf.RoundToInt(_material.GetFloat(ShaderRevisionId))
                : 0;

        public static int ReadShaderRevision(Shader shader)
        {
            if (shader == null)
            {
                return 0;
            }

            Material probe = new Material(shader);
            int revision = Mathf.RoundToInt(
                probe.GetFloat(ShaderRevisionId));
            Object.Destroy(probe);
            return revision;
        }
        public bool IsVisible =>
            _root != null &&
            _root.activeInHierarchy &&
            _meshRenderer != null &&
            _meshRenderer.isVisible;
        public Vector3 WorldCenter =>
            _root != null ? _root.transform.position : Vector3.zero;
        public Vector3 WorldScale =>
            _root != null ? _root.transform.lossyScale : Vector3.zero;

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

            if (_root.layer != layer)
            {
                _root.layer = layer;
            }

            if (_meshRenderer != null)
            {
                _meshRenderer.enabled = true;
                if (_mesh == null)
                {
                    _mesh = CreateQuadMesh();
                }
                if (_meshFilter != null && _meshFilter.sharedMesh != _mesh)
                {
                    _meshFilter.sharedMesh = _mesh;
                }
            }

            if (shader != null &&
                (_material == null ||
                 _material.shader == null ||
                 _material.shader != shader ||
                 !_material.shader.isSupported))
            {
                RecreateMaterial(shader);
            }

            // Unity destroys scene renderers (and their sharedMaterial
            // assignment) on scene unload while the Material object survives.
            // Re-bind it whenever the root/renderer is recreated.
            if (_meshRenderer != null &&
                _material != null &&
                _meshRenderer.sharedMaterial != _material)
            {
                _meshRenderer.sharedMaterial = _material;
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
            _material.enableInstancing = true;
            if (_meshRenderer != null)
            {
                _meshRenderer.sharedMaterial = _material;
            }

            Configure(CompareFunction.Always, 2900);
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

        public void SetLayer(int layer)
        {
            if (_root == null ||
                layer < 0 ||
                layer > 31 ||
                _root.layer == layer)
            {
                return;
            }

            _root.layer = layer;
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

        public void UpdateTransformForVrAligned(
            Camera hudCamera,
            float distance,
            float verticalFovDegrees,
            float feedAspect,
            float offsetX,
            float offsetY,
            float padding,
            float manualYawDegrees,
            float manualPitchDegrees)
        {
            if (_root == null || hudCamera == null)
            {
                return;
            }

            _root.transform.SetParent(hudCamera.transform, false);
            Camera viewCamera = hudCamera;
            distance = Mathf.Clamp(distance, 1f, 5000f);
            float halfHeight = distance * Mathf.Tan(
                Mathf.Clamp(verticalFovDegrees, 1f, 179f) *
                0.5f *
                Mathf.Deg2Rad);
            float halfWidth = halfHeight * Mathf.Max(
                0.1f,
                feedAspect);
            float windowWidth = halfWidth * 2f;
            float windowHeight = halfHeight * 2f;
            float paddedWidth = windowWidth *
                (1f + Mathf.Max(0f, padding) * 2f);
            float paddedHeight = windowHeight *
                (1f + Mathf.Max(0f, padding) * 2f);

            Quaternion manual = Quaternion.Euler(
                -Mathf.Clamp(
                    manualPitchDegrees,
                    -15f,
                    15f),
                Mathf.Clamp(
                    manualYawDegrees,
                    -15f,
                    15f),
                0f);
            Vector3 viewCenter = viewCamera.ViewportToWorldPoint(
                new Vector3(0.5f, 0.5f, distance));
            Vector3 direction = viewCenter -
                viewCamera.transform.position;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = viewCamera.transform.forward * distance;
            }

            direction = manual * direction;
            Quaternion worldRotation =
                viewCamera.transform.rotation * manual;
            Vector3 worldCenter = viewCamera.transform.position +
                direction;
            worldCenter += worldRotation * new Vector3(
                Mathf.Clamp(offsetX, -2f, 2f) * windowWidth,
                Mathf.Clamp(offsetY, -2f, 2f) * windowHeight,
                0f);

            _root.transform.position = worldCenter;
            _root.transform.rotation = worldRotation;
            Vector3 parentScale = hudCamera.transform.lossyScale;
            float scaleX = Mathf.Abs(parentScale.x) > 0.0001f
                ? 1f / Mathf.Abs(parentScale.x)
                : 1f;
            float scaleY = Mathf.Abs(parentScale.y) > 0.0001f
                ? 1f / Mathf.Abs(parentScale.y)
                : 1f;
            _root.transform.localScale = new Vector3(
                paddedWidth * scaleX,
                paddedHeight * scaleY,
                1f);
        }

        private static readonly Vector3[] _screenCorners =
            new Vector3[4];

        public bool TryGetOuterWindowScreenRect(
            Camera renderCamera,
            out Rect rect)
        {
            return TryGetInnerWindowScreenRect(
                renderCamera,
                0f,
                0f,
                out rect);
        }

        public bool TryGetInnerWindowScreenRect(
            Camera renderCamera,
            float padding,
            out Rect rect)
        {
            return TryGetInnerWindowScreenRect(
                renderCamera,
                padding,
                0f,
                out rect);
        }

        public bool TryGetInnerWindowScreenRect(
            Camera renderCamera,
            float padding,
            float insetPixels,
            out Rect rect)
        {
            rect = default;
            if (_root == null || renderCamera == null)
            {
                return false;
            }

            float half = 0.5f / (1f + Mathf.Max(0f, padding) * 2f);
            Vector3[] corners = _screenCorners;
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
            if (insetPixels > 0.01f)
            {
                float inset = Mathf.Min(
                    insetPixels,
                    Mathf.Min(rect.width, rect.height) * 0.45f);
                rect = Rect.MinMaxRect(
                    rect.xMin + inset,
                    rect.yMin + inset,
                    rect.xMax - inset,
                    rect.yMax - inset);
                if (rect.width < 1f || rect.height < 1f)
                {
                    rect = default;
                    return false;
                }
            }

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
