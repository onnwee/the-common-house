using System.Collections.Generic;
using UnityEngine;

namespace CommonHouse.Look
{
    /// <summary>
    /// Cuts the scene's large boxes into a grid when it starts. The retro shader lights vertices only, so
    /// a floor made of four corners cannot show the pool of light under a lamp; games of the time cut
    /// their floors up for the same reason. Colliders, texture mapping, and materials do not change.
    /// </summary>
    public sealed class RetroSurfaces : MonoBehaviour
    {
        [SerializeField, Tooltip("Grid spacing in metres.")] private float cell = 0.9f;
        [SerializeField, Tooltip("Most cells along one side.")] private int most = 32;
        private readonly Dictionary<Vector3Int, Mesh> meshes = new Dictionary<Vector3Int, Mesh>();

        private void Awake() => Apply();

        public void Apply()
        {
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                // Unity's own cube: 24 corners, four to a face.
                if (mesh == null || mesh.name != "Cube" || mesh.vertexCount != 24) continue;
                var size = filter.transform.lossyScale;
                var cells = new Vector3Int(Cells(size.x), Cells(size.y), Cells(size.z));
                if (cells == Vector3Int.one) continue;
                if (!meshes.TryGetValue(cells, out var cut)) meshes[cells] = cut = Cut(mesh, cells);
                filter.sharedMesh = cut;
            }
        }

        private void OnDestroy()
        {
            foreach (var mesh in meshes.Values) Destroy(mesh);
        }

        private int Cells(float length) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(length) / cell), 1, most);

        private static Mesh Cut(Mesh cube, Vector3Int cells)
        {
            var corners = cube.vertices;
            var normals = cube.normals;
            var uvs = cube.uv;
            var faces = cube.triangles;
            var points = new List<Vector3>();
            var pointNormals = new List<Vector3>();
            var pointUvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var face = 0; face < faces.Length; face += 6)
            {
                // The two triangles of a face name its four corners; order them around the face.
                int a = faces[face], b = faces[face + 1], c = faces[face + 2], d = -1;
                for (var i = 3; i < 6; i++) if (faces[face + i] != a && faces[face + i] != b && faces[face + i] != c) d = faces[face + i];
                var normal = normals[a];
                // The corner opposite the new one is on the other side of the shared edge.
                var opposite = Farthest(corners, d, a, b, c);
                var others = opposite == a ? (b, c) : opposite == b ? (c, a) : (a, b);
                int origin = opposite, right = others.Item1, up = others.Item2;
                int across = Along(corners[right] - corners[origin], cells), along = Along(corners[up] - corners[origin], cells);
                var first = points.Count;
                for (var v = 0; v <= along; v++)
                    for (var u = 0; u <= across; u++)
                    {
                        float s = u / (float)across, t = v / (float)along;
                        points.Add(corners[origin] + (corners[right] - corners[origin]) * s + (corners[up] - corners[origin]) * t);
                        pointUvs.Add(uvs[origin] + (uvs[right] - uvs[origin]) * s + (uvs[up] - uvs[origin]) * t);
                        pointNormals.Add(normal);
                    }
                for (var v = 0; v < along; v++)
                    for (var u = 0; u < across; u++)
                    {
                        int i = first + v * (across + 1) + u, j = i + across + 1;
                        triangles.AddRange(new[] { i, i + 1, j + 1, i, j + 1, j });
                    }
            }
            var mesh = new Mesh { name = "Cut cube " + cells, indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(points);
            mesh.SetNormals(pointNormals);
            mesh.SetUVs(0, pointUvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Farthest(Vector3[] corners, int from, params int[] candidates)
        {
            var best = candidates[0];
            foreach (var candidate in candidates)
                if ((corners[candidate] - corners[from]).sqrMagnitude > (corners[best] - corners[from]).sqrMagnitude) best = candidate;
            return best;
        }

        private static int Along(Vector3 edge, Vector3Int cells) => Mathf.Abs(edge.x) > 0.5f ? cells.x : Mathf.Abs(edge.y) > 0.5f ? cells.y : cells.z;
    }
}
