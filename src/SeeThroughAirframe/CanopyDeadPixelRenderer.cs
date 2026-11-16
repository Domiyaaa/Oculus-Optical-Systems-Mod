using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    // Dead pixels on AR Canopy belong to the canopy glass, not the
    // camera-facing feed quad. This renderer samples points on the actual
    // canopy glass meshes and draws small screen-sized billboards there.
    internal sealed class CanopyDeadPixelRenderer : IDisposable
    {
        private sealed class GlassMesh
        {
            public Renderer Renderer;
            public Vector3[] Vertices;
            public int[] Triangles;
            public float[] CumulativeAreas;
            public float TotalArea;
        }

        private sealed class Piece
        {
            public GameObject Root;
            public Mesh Mesh;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly List<Renderer> _glassRenderers =
            new List<Renderer>();
        private readonly List<Renderer> _interiorRenderers =
            new List<Renderer>();
        private readonly List<GlassMesh> _glassMeshes =
            new List<GlassMesh>();
        private Material _material;
        private Shader _shader;
        private Aircraft _aircraft;
        private float _seed;
        private float _count;
        private bool _visible;
        private string _buildStatus = "idle";
        private string _colliderStatus = "not tried";

        public int PieceCount => _pieces.Count;
        public int GlassCount => _glassMeshes.Count;
        public string LastStatus { get; private set; } = "idle";

        public void Update(
            Aircraft aircraft,
            Shader shader,
            Camera camera,
            bool visible,
            float seed,
            float count)
        {
            if (shader == null || aircraft == null || count < 0.5f)
            {
                SetVisible(false);
                if (count < 0.5f)
                {
                    ClearPieces();
                    _aircraft = aircraft;
                    _seed = 0f;
                    _count = 0f;
                }

                return;
            }

            if (shader != _shader)
            {
                _shader = shader;
                if (_material != null)
                {
                    UnityEngine.Object.Destroy(_material);
                    _material = null;
                }

                _material = new Material(shader)
                {
                    name = "CanopyDeadPixels",
                    hideFlags = HideFlags.DontSave,
                    renderQueue = 3100
                };
            }

            bool rebuild =
                !ReferenceEquals(_aircraft, aircraft) ||
                !Mathf.Approximately(_seed, seed) ||
                !Mathf.Approximately(_count, count);
            if (rebuild)
            {
                _aircraft = aircraft;
                _seed = seed;
                _count = count;
                Rebuild(aircraft, camera);
            }

            SetVisible(visible);
            LastStatus =
                _buildStatus +
                " glass=" + _glassMeshes.Count +
                " pieces=" + _pieces.Count +
                " visible=" + visible;
        }

        private void Rebuild(Aircraft aircraft, Camera camera)
        {
            ClearPieces();
            _glassMeshes.Clear();
            ArCanopyFeedGeometry.CollectCanopyGlassRenderers(
                aircraft,
                _glassRenderers);
            ArCanopyFeedGeometry.CollectCanopyInteriorRenderers(
                aircraft,
                _interiorRenderers);
            int totalCount = Mathf.Clamp(
                Mathf.RoundToInt(_count),
                1,
                128);
            float totalArea = 0f;
            for (int i = 0; i < _glassRenderers.Count; i++)
            {
                GlassMesh glass = BuildGlassMesh(_glassRenderers[i]);
                if (glass == null || glass.TotalArea <= 0.0001f)
                {
                    continue;
                }

                _glassMeshes.Add(glass);
                totalArea += glass.TotalArea;
            }

            if (_glassMeshes.Count == 0 || totalArea <= 0.0001f)
            {
                if (BuildPiecesFromColliders(
                        aircraft,
                        camera,
                        totalCount))
                {
                    _buildStatus =
                        "collider renderers=" + _glassRenderers.Count +
                        " pieces=" + _pieces.Count;
                    return;
                }

                string details = string.Empty;
                int added = 0;
                if (aircraft != null)
                {
                    List<Renderer> all = new List<Renderer>();
                    if (aircraft.cockpit != null)
                    {
                        all.AddRange(
                            aircraft.cockpit.GetComponentsInChildren<Renderer>(true));
                    }

                    if (aircraft.cockpitViewPoint != null)
                    {
                        all.AddRange(
                            aircraft.cockpitViewPoint.GetComponentsInChildren<Renderer>(true));
                    }

                    all.AddRange(
                        aircraft.GetComponentsInChildren<Renderer>(true));
                    for (int pass = 0; pass < 2 && added == 0; pass++)
                    {
                        for (int i = 0; i < all.Count && added < 40; i++)
                        {
                            Renderer renderer = all[i];
                            if (renderer == null)
                            {
                                continue;
                            }

                            string name = renderer.name ?? string.Empty;
                            Material material = renderer.sharedMaterial;
                            string shaderName = material != null &&
                                                material.shader != null
                                ? material.shader.name
                                : "null";
                            if (pass == 0 &&
                                name.IndexOf(
                                    "glass",
                                    StringComparison.OrdinalIgnoreCase) < 0 &&
                                name.IndexOf(
                                    "canopy",
                                    StringComparison.OrdinalIgnoreCase) < 0 &&
                                shaderName.IndexOf(
                                    "glass",
                                    StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                continue;
                            }

                            MeshFilter filter =
                                renderer.GetComponent<MeshFilter>();
                            Mesh mesh = filter != null
                                ? filter.sharedMesh
                                : null;
                            details += " [" + name + " " +
                                       renderer.GetType().Name +
                                       " v=" + (mesh != null
                                           ? mesh.vertexCount
                                           : 0) +
                                       " r=" + (mesh != null &&
                                                mesh.isReadable) +
                                       " mat=" + shaderName +
                                       "]";
                            added++;
                        }
                    }
                }

                Canopy[] canopies =
                    aircraft != null
                        ? aircraft.GetComponentsInChildren<Canopy>(true)
                        : null;
                _buildStatus =
                    "renderers=" + _glassRenderers.Count +
                    " canopies=" + (canopies != null
                        ? canopies.Length
                        : 0) +
                    " collider=" + _colliderStatus +
                    " candidates=" + details;
                return;
            }

            _buildStatus =
                "renderers=" + _glassRenderers.Count +
                " meshes=" + _glassMeshes.Count;

            int remaining = totalCount;
            for (int i = 0; i < _glassMeshes.Count; i++)
            {
                GlassMesh glass = _glassMeshes[i];
                int amount = i == _glassMeshes.Count - 1
                    ? remaining
                    : Mathf.RoundToInt(
                        totalCount * (glass.TotalArea / totalArea));
                amount = Mathf.Clamp(amount, 0, remaining);
                remaining -= amount;
                if (amount <= 0)
                {
                    continue;
                }

                BuildPiece(glass, amount, i);
            }
        }

        private bool BuildPiecesFromColliders(
            Aircraft aircraft,
            Camera camera,
            int totalCount)
        {
            if (camera == null || _glassRenderers.Count == 0)
            {
                _colliderStatus =
                    "camera=" + (camera != null) +
                    " renderers=" + _glassRenderers.Count;
                return false;
            }

            _colliderStatus =
                "camera=true renderers=" + _glassRenderers.Count;
            Renderer interiorRenderer = _interiorRenderers.Count > 0
                ? _interiorRenderers[0]
                : null;
            GameObject interiorProbe = null;
            MeshCollider interiorCollider = null;
            Transform interiorTransform = null;
            if (interiorRenderer != null)
            {
                MeshFilter interiorFilter =
                    interiorRenderer.GetComponent<MeshFilter>();
                Mesh interiorMesh = interiorFilter != null
                    ? interiorFilter.sharedMesh
                    : null;
                if (interiorMesh != null)
                {
                    interiorProbe = new GameObject(
                        "SeeThroughAirframe_CanopyDeadPixelInteriorProbe");
                    interiorProbe.hideFlags = HideFlags.DontSave;
                    interiorProbe.layer = 2;
                    interiorProbe.transform.SetParent(
                        interiorRenderer.transform,
                        false);
                    interiorCollider =
                        interiorProbe.AddComponent<MeshCollider>();
                    try
                    {
                        interiorCollider.sharedMesh = interiorMesh;
                    }
                    catch
                    {
                        interiorCollider = null;
                    }

                    if (interiorCollider != null &&
                        interiorCollider.sharedMesh != null)
                    {
                        interiorTransform = interiorRenderer.transform;
                    }
                    else
                    {
                        interiorCollider = null;
                        UnityEngine.Object.Destroy(interiorProbe);
                        interiorProbe = null;
                    }
                }
            }

            if (interiorCollider != null &&
                interiorTransform != null &&
                _glassRenderers.Count > 0)
            {
                Renderer exterior = _glassRenderers[0];
                Bounds localBounds = exterior.localBounds;
                if (localBounds.size.sqrMagnitude > 0.0001f)
                {
                    Bounds worldBounds = exterior.bounds;
                    worldBounds.Expand(0.05f);
                    Vector3 pilotLocal =
                        interiorTransform.InverseTransformPoint(
                            camera.transform.position);
                    System.Random random = new System.Random(
                        Mathf.RoundToInt(_seed) * 7919 + 73);
                    List<Vector3> points = new List<Vector3>(totalCount);
                    int attempts = 0;
                    int maxAttempts = totalCount * 40 + 200;
                    while (points.Count < totalCount &&
                           attempts < maxAttempts)
                    {
                        attempts++;
                        Vector3 local = new Vector3(
                            Mathf.Lerp(
                                localBounds.min.x,
                                localBounds.max.x,
                                (float)random.NextDouble()),
                            Mathf.Lerp(
                                localBounds.min.y,
                                localBounds.max.y,
                                (float)random.NextDouble()),
                            Mathf.Lerp(
                                localBounds.min.z,
                                localBounds.max.z,
                                (float)random.NextDouble()));
                        Vector3 world = exterior.transform.TransformPoint(local);
                        Vector3 closest =
                            interiorCollider.ClosestPoint(world);
                        if (!worldBounds.Contains(closest))
                        {
                            continue;
                        }

                        Vector3 point =
                            interiorTransform.InverseTransformPoint(closest);
                        Vector3 inward = pilotLocal - point;
                        if (inward.sqrMagnitude > 0.0000001f)
                        {
                            point += inward.normalized * 0.008f;
                        }

                        points.Add(point);
                    }

                    if (points.Count > 0)
                    {
                        BuildPieceFromPoints(
                            interiorTransform,
                            interiorRenderer.gameObject.layer,
                            points,
                            0);
                        _colliderStatus =
                            "exteriorBounds=" +
                            exterior.name +
                            " points=" + points.Count;
                        if (interiorProbe != null)
                        {
                            UnityEngine.Object.Destroy(interiorProbe);
                        }

                        return true;
                    }
                }
            }

            if (interiorProbe != null)
            {
                UnityEngine.Object.Destroy(interiorProbe);
            }

            return false;
        }

        private void BuildPieceFromPoints(
            Transform transform,
            int layer,
            List<Vector3> points,
            int pieceIndex)
        {
            if (transform == null || points == null || points.Count == 0)
            {
                return;
            }

            List<Vector3> vertices = new List<Vector3>(points.Count * 4);
            List<Vector2> uvs = new List<Vector2>(points.Count * 4);
            List<int> triangles = new List<int>(points.Count * 6);
            Vector3 min = new Vector3(
                float.PositiveInfinity,
                float.PositiveInfinity,
                float.PositiveInfinity);
            Vector3 max = new Vector3(
                float.NegativeInfinity,
                float.NegativeInfinity,
                float.NegativeInfinity);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 point = points[i];
                int baseIndex = vertices.Count;
                vertices.Add(point);
                vertices.Add(point);
                vertices.Add(point);
                vertices.Add(point);
                uvs.Add(new Vector2(-1f, -1f));
                uvs.Add(new Vector2(1f, -1f));
                uvs.Add(new Vector2(-1f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 3);
                triangles.Add(baseIndex + 1);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            Mesh mesh = new Mesh
            {
                name = "CanopyDeadPixels",
                hideFlags = HideFlags.DontSave
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            Vector3 size = max - min;
            mesh.bounds = new Bounds(
                (min + max) * 0.5f,
                new Vector3(
                    Mathf.Max(size.x, 0.02f),
                    Mathf.Max(size.y, 0.02f),
                    Mathf.Max(size.z, 0.02f)));

            GameObject root = new GameObject(
                "SeeThroughAirframe_CanopyDeadPixels");
            root.hideFlags = HideFlags.DontSave;
            root.layer = layer;
            root.transform.SetParent(transform, false);
            MeshFilter filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode =
                MotionVectorGenerationMode.ForceNoMotion;
            root.SetActive(_visible);

            _pieces.Add(new Piece
            {
                Root = root,
                Mesh = mesh
            });
        }

        private GlassMesh BuildGlassMesh(Renderer renderer)
        {
            MeshFilter filter = renderer != null
                ? renderer.GetComponent<MeshFilter>()
                : null;
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null || mesh.vertexCount < 3)
            {
                return null;
            }

            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            if (vertices == null ||
                triangles == null ||
                triangles.Length < 3)
            {
                return null;
            }

            int triangleCount = triangles.Length / 3;
            float[] cumulative = new float[triangleCount];
            float total = 0f;
            for (int i = 0; i < triangleCount; i++)
            {
                int i0 = triangles[i * 3];
                int i1 = triangles[i * 3 + 1];
                int i2 = triangles[i * 3 + 2];
                if (i0 < 0 || i1 < 0 || i2 < 0 ||
                    i0 >= vertices.Length ||
                    i1 >= vertices.Length ||
                    i2 >= vertices.Length)
                {
                    cumulative[i] = total;
                    continue;
                }

                total += Vector3.Cross(
                    vertices[i1] - vertices[i0],
                    vertices[i2] - vertices[i0]).magnitude * 0.5f;
                cumulative[i] = total;
            }

            if (total <= 0.0001f)
            {
                return null;
            }

            return new GlassMesh
            {
                Renderer = renderer,
                Vertices = vertices,
                Triangles = triangles,
                CumulativeAreas = cumulative,
                TotalArea = total
            };
        }

        private void BuildPiece(
            GlassMesh glass,
            int count,
            int pieceIndex)
        {
            Transform transform = glass.Renderer != null
                ? glass.Renderer.transform
                : null;
            if (transform == null)
            {
                return;
            }

            Vector3 pilotLocal = transform.InverseTransformPoint(
                _aircraft != null && _aircraft.cockpitViewPoint != null
                    ? _aircraft.cockpitViewPoint.position
                    : (_aircraft != null
                        ? _aircraft.transform.position + Vector3.up * 1.5f
                        : transform.position));
            System.Random random = new System.Random(
                Mathf.RoundToInt(_seed) * 7919 + pieceIndex * 104729 + 17);

            List<Vector3> vertices = new List<Vector3>(count * 4);
            List<Vector2> uvs = new List<Vector2>(count * 4);
            List<int> triangles = new List<int>(count * 6);
            Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);

            for (int i = 0; i < count; i++)
            {
                Vector3 point = SamplePoint(glass, random, pilotLocal);
                int baseIndex = vertices.Count;
                vertices.Add(point);
                vertices.Add(point);
                vertices.Add(point);
                vertices.Add(point);
                uvs.Add(new Vector2(-1f, -1f));
                uvs.Add(new Vector2(1f, -1f));
                uvs.Add(new Vector2(-1f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 3);
                triangles.Add(baseIndex + 1);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            Mesh mesh = new Mesh
            {
                name = "CanopyDeadPixels",
                hideFlags = HideFlags.DontSave
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            Vector3 size = max - min;
            mesh.bounds = new Bounds(
                (min + max) * 0.5f,
                new Vector3(
                    Mathf.Max(size.x, 0.02f),
                    Mathf.Max(size.y, 0.02f),
                    Mathf.Max(size.z, 0.02f)));

            GameObject root = new GameObject(
                "SeeThroughAirframe_CanopyDeadPixels");
            root.hideFlags = HideFlags.DontSave;
            root.layer = glass.Renderer.gameObject.layer;
            root.transform.SetParent(transform, false);
            MeshFilter filter = root.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode =
                MotionVectorGenerationMode.ForceNoMotion;
            root.SetActive(_visible);

            _pieces.Add(new Piece
            {
                Root = root,
                Mesh = mesh
            });
        }

        private static Vector3 SamplePoint(
            GlassMesh glass,
            System.Random random,
            Vector3 pilotLocal)
        {
            float pick = (float)random.NextDouble() * glass.TotalArea;
            int low = 0;
            int high = glass.CumulativeAreas.Length - 1;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (glass.CumulativeAreas[mid] < pick)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid;
                }
            }

            int triangle = Mathf.Clamp(
                low,
                0,
                glass.CumulativeAreas.Length - 1);
            int i0 = glass.Triangles[triangle * 3];
            int i1 = glass.Triangles[triangle * 3 + 1];
            int i2 = glass.Triangles[triangle * 3 + 2];
            Vector3 a = glass.Vertices[i0];
            Vector3 b = glass.Vertices[i1];
            Vector3 c = glass.Vertices[i2];
            float u = (float)random.NextDouble();
            float v = (float)random.NextDouble();
            if (u + v > 1f)
            {
                u = 1f - u;
                v = 1f - v;
            }

            Vector3 point = a + (b - a) * u + (c - a) * v;
            Vector3 inward = pilotLocal - point;
            if (inward.sqrMagnitude > 0.0000001f)
            {
                point += inward.normalized * 0.008f;
            }

            return point;
        }

        private void SetVisible(bool visible)
        {
            _visible = visible;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (piece.Root != null &&
                    piece.Root.activeSelf != visible)
                {
                    piece.Root.SetActive(visible);
                }
            }
        }

        private void ClearPieces()
        {
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (piece.Root != null)
                {
                    UnityEngine.Object.Destroy(piece.Root);
                }

                if (piece.Mesh != null)
                {
                    UnityEngine.Object.Destroy(piece.Mesh);
                }
            }

            _pieces.Clear();
        }

        public void Dispose()
        {
            ClearPieces();
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            _shader = null;
            _aircraft = null;
            _seed = 0f;
            _count = 0f;
        }
    }
}
