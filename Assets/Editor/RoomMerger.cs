using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.House;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CommonHouse.Editor
{
    /// <summary>
    /// The rooms are made of thousands of boxes, and drawing each on its own costs more than everything
    /// else. This joins those that share a material, stand near each other and come and go together.
    /// </summary>
    internal static class RoomMerger
    {
        public const string Folder = RealLook.Root + "/Rooms";
        private const float Near = 9f;
        private static readonly string[] Shapes = { "Cube", "Cylinder", "Sphere" };
        /// <summary>What somebody in a recording has in their hand.</summary>
        public const string Held = "Held";
        /// <summary>The story switches these one at a time, or they move with a person.</summary>
        private static readonly string[] Single = { "On-air lamp", "Board lamp", Held };

        public static void Merge(Transform root, string scene)
        {
            Directory.CreateDirectory(Folder);
            var path = Folder + "/" + scene + ".asset";
            AssetDatabase.DeleteAsset(path);
            var store = ScriptableObject.CreateInstance<RoomShapes>();
            AssetDatabase.CreateAsset(store, path);

            var switched = new HashSet<Transform>(root.GetComponentsInChildren<HouseTrace>(true).Select(item => item.Content));
            foreach (var place in root.GetComponentsInChildren<HousePlace>(true)) switched.Add(place.transform);
            Transform Owner(Transform item)
            {
                for (; item != root; item = item.parent) if (switched.Contains(item)) return item;
                return root;
            }

            var parts = root.GetComponentsInChildren<MeshFilter>(true)
                .Where(item => item.sharedMesh != null && Shapes.Contains(item.sharedMesh.name) && !Single.Contains(item.name) && item.GetComponent<MeshRenderer>() != null)
                .GroupBy(item =>
                {
                    var renderer = item.GetComponent<MeshRenderer>();
                    var middle = renderer.bounds.center / Near;
                    return (Owner(item.transform), renderer.sharedMaterial, renderer.shadowCastingMode, renderer.renderingLayerMask, renderer.receiveShadows,
                        Mathf.FloorToInt(middle.x), Mathf.FloorToInt(middle.y), Mathf.FloorToInt(middle.z));
                }).ToList();
            var smallBall = SmallBall();
            var count = 0;
            foreach (var group in parts)
            {
                var (owner, material, shadows, layers, receives, _, _, _) = group.Key;
                var points = new List<Vector3>();
                var normals = new List<Vector3>();
                var pictures = new List<Vector2>();
                var corners = new List<int>();
                foreach (var filter in group)
                {
                    var mesh = filter.sharedMesh;
                    // Five hundred points for a drawing pin is too many.
                    if (mesh.name == "Sphere" && filter.transform.lossyScale.magnitude < 0.35f) mesh = smallBall;
                    var toOwner = owner.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    var turn = toOwner.inverse.transpose;
                    var first = points.Count;
                    points.AddRange(mesh.vertices.Select(toOwner.MultiplyPoint3x4));
                    normals.AddRange(mesh.normals.Select(normal => turn.MultiplyVector(normal).normalized));
                    pictures.AddRange(mesh.uv);
                    corners.AddRange(mesh.triangles.Select(corner => first + corner));
                }
                var merged = new Mesh { name = material.name + " " + count++, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                merged.SetVertices(points);
                merged.SetNormals(normals);
                merged.SetUVs(0, pictures);
                merged.SetTriangles(corners, 0);
                merged.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(merged, store);

                var drawn = new GameObject("Joined: " + material.name);
                drawn.transform.SetParent(owner, false);
                drawn.AddComponent<MeshFilter>().sharedMesh = merged;
                var renderer = drawn.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = shadows;
                renderer.renderingLayerMask = layers;
                renderer.receiveShadows = receives;
            }
            var joined = parts.SelectMany(group => group).Select(filter => filter.gameObject).ToList();
            foreach (var item in joined)
            {
                Object.DestroyImmediate(item.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(item.GetComponent<MeshFilter>());
            }
            Object.DestroyImmediate(smallBall);
            // Take away whatever has nothing left in it, innermost first, and then the groups that held it.
            foreach (var item in joined.OrderByDescending(item => Depth(item.transform)).Select(item => item.transform).ToList())
                for (var left = item; left != null && left != root && left.childCount == 0 && left.GetComponents<Component>().Length == 1 && !switched.Contains(left);)
                {
                    var parent = left.parent;
                    Object.DestroyImmediate(left.gameObject);
                    left = parent;
                }
            EditorUtility.SetDirty(store);
            AssetDatabase.SaveAssets();
            Debug.Log($"[house] {scene}: joined {parts.Sum(group => group.Count())} shapes into {count}");
        }

        private static int Depth(Transform item)
        {
            var depth = 0;
            for (; item != null; item = item.parent) depth++;
            return depth;
        }

        private static Mesh SmallBall()
        {
            const int around = 8, down = 6;
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (var y = 0; y <= down; y++)
            for (var x = 0; x <= around; x++)
            {
                var slope = Mathf.PI * y / down;
                var turn = 2f * Mathf.PI * x / around;
                points.Add(new Vector3(Mathf.Sin(slope) * Mathf.Cos(turn), Mathf.Cos(slope), Mathf.Sin(slope) * Mathf.Sin(turn)) * 0.5f);
                if (y == down || x == around) continue;
                var at = y * (around + 1) + x;
                corners.AddRange(new[] { at, at + 1, at + around + 1, at + 1, at + around + 2, at + around + 1 });
            }
            var mesh = new Mesh { name = "Sphere", vertices = points.ToArray(), normals = points.Select(point => point.normalized).ToArray(), uv = points.Select(point => new Vector2(0.5f, point.y + 0.5f)).ToArray() };
            mesh.SetTriangles(corners, 0);
            return mesh;
        }
    }
}
