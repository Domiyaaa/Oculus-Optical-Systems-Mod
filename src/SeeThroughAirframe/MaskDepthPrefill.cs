using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    // Writes the FLIR camera's scene depth into a thermal mask target's
    // depth buffer before the mask geometry is drawn. Mask shaders then
    // use ZTest LEqual, so terrain and buildings occlude thermal effects.
    internal static class MaskDepthPrefill
    {
        private static readonly int MainTexId =
            Shader.PropertyToID("_MainTex");

        private static Mesh _quad;
        private static Material _material;
        private static Shader _shader;
        private static Texture _sceneDepth;

        public static Texture SceneDepth => _sceneDepth;

        // Unity's clear-depth parameter is logical: 1 = far, 0 = near.
        // The engine maps it to the platform depth convention, including
        // reversed-Z. Passing 0 here cleared the mask to the near plane
        // and made both prepass and fill reject every fragment.
        public static float FarDepth => 1f;

        public static string LastFailure { get; private set; } = "none";

        public static int FailureCount { get; private set; }
        public static int SessionFailureCount { get; private set; }

        public static void ResetSessionFailures()
        {
            SessionFailureCount = 0;
        }

        public static bool IsAvailable =>
            _sceneDepth != null &&
            _shader != null &&
            _shader.isSupported;

        public static void SetShader(Shader shader)
        {
            if (shader == _shader)
            {
                return;
            }

            _shader = shader;
            if (_material != null)
            {
                Object.Destroy(_material);
                _material = null;
            }
        }

        public static void SetSceneDepth(Texture depth)
        {
            _sceneDepth = depth;
        }

        public static bool Prefill(
            CommandBuffer commandBuffer,
            RenderTexture target)
        {
            if (commandBuffer == null)
            {
                return Fail("no command buffer");
            }

            if (target == null)
            {
                return Fail("no mask target");
            }

            if (target.depth <= 0)
            {
                return Fail("mask target has no depth buffer");
            }

            if (!IsAvailable)
            {
                return Fail("scene depth unavailable");
            }

            EnsureResources();
            if (_material == null || _quad == null)
            {
                return Fail("prefill resources unavailable");
            }

            _material.SetTexture(MainTexId, _sceneDepth);
            commandBuffer.DrawMesh(
                _quad,
                Matrix4x4.identity,
                _material,
                0,
                0);
            LastFailure = "none";
            return true;
        }

        private static bool Fail(string reason)
        {
            LastFailure = reason;
            FailureCount++;
            SessionFailureCount++;
            return false;
        }

        public static void DisposeStatic()
        {
            if (_material != null)
            {
                Object.Destroy(_material);
                _material = null;
            }

            if (_quad != null)
            {
                Object.Destroy(_quad);
                _quad = null;
            }

            _shader = null;
            _sceneDepth = null;
        }

        private static void EnsureResources()
        {
            if (_quad == null)
            {
                _quad = new Mesh
                {
                    name = "PilotVisionDepthPrefillQuad",
                    hideFlags = HideFlags.DontSave
                };
                _quad.vertices = new[]
                {
                    new Vector3(-1f, -1f, 0f),
                    new Vector3(1f, -1f, 0f),
                    new Vector3(1f, 1f, 0f),
                    new Vector3(-1f, 1f, 0f)
                };
                _quad.uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f)
                };
                _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _quad.UploadMeshData(true);
            }

            if (_material == null && _shader != null)
            {
                _material = new Material(_shader)
                {
                    name = "PilotVisionDepthPrefillMaterial",
                    hideFlags = HideFlags.DontSave
                };
            }
        }
    }
}
