using System.Collections.Generic;
using CommonHouse.House;
using UnityEngine;

namespace CommonHouse.Editor
{
    /// <summary>A coat with one arm in it: the right sleeve is on, and the rest hangs off the left shoulder.</summary>
    internal static class LooseCoat
    {
        private const int Around = 44, Down = 22, Ring = 14;
        private const float Thick = 0.007f;

        /// <summary>Cuts the coat to a figure in its pose. The figure itself is not moved.</summary>
        public static Mesh Cut(HouseFigure figure)
        {
            var model = Object.Instantiate(figure.gameObject, figure.transform.position, figure.transform.rotation);
            var person = model.GetComponent<Animator>();
            person.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            person.Play(HouseResident.StateOf(figure.Clip), 0, figure.Moment);
            person.Update(0f);
            Vector3 At(HumanBodyBones bone) => figure.transform.InverseTransformPoint(person.GetBoneTransform(bone).position);
            var hips = At(HumanBodyBones.Hips);
            var neck = At(HumanBodyBones.Neck);
            var right = At(HumanBodyBones.RightUpperArm);
            var left = At(HumanBodyBones.LeftUpperArm);
            var elbow = At(HumanBodyBones.RightLowerArm);
            var wrist = At(HumanBodyBones.RightHand);
            Object.DestroyImmediate(model);

            var points = new List<Vector3>();
            var corners = new List<int>();
            var pictures = new List<Vector2>();

            // The body of it, from the front on the right, round the back, to the edge that has slipped.
            var across = Vector3.ProjectOnPlane(right - left, Vector3.up);
            var half = across.magnitude / 2f;
            across.Normalize();
            var back = Vector3.Cross(across, Vector3.up).normalized;
            if (back.z > 0f) back = -back;
            Vector3 Middle(float y) => Vector3.Lerp(new Vector3(hips.x, 0f, hips.z), new Vector3(neck.x, 0f, neck.z), Mathf.InverseLerp(hips.y, neck.y, y));
            var hem = hips.y - 0.42f;
            Vector3 Body(float u, float v)
            {
                var turn = Mathf.Lerp(-58f, 205f, u) * Mathf.Deg2Rad;
                var way = across * Mathf.Cos(turn) + back * Mathf.Sin(turn);
                var slipped = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.95f, u));
                var top = neck.y + 0.035f - 0.40f * slipped;
                var y = Mathf.Lerp(top, hem - 0.10f * slipped, v);
                // Close round the neck, out over the shoulder, and wider all the way down.
                var over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(neck.y + 0.01f, right.y - 0.02f, y));
                var low = Mathf.InverseLerp(right.y, hem, y);
                var wide = Mathf.Lerp(0.075f, Mathf.Lerp(half + 0.045f, half + 0.10f, low), over);
                var deep = Mathf.Lerp(0.085f, Mathf.Lerp(0.150f, 0.215f, low), over);
                var folds = (0.006f + 0.026f * low) * (Mathf.Sin(u * 31f) + 0.5f * Mathf.Sin(u * 53f + 1f)) * over + 0.03f * slipped;
                var out_ = 1f / Mathf.Sqrt(Mathf.Pow(Mathf.Cos(turn) / wide, 2f) + Mathf.Pow(Mathf.Sin(turn) / deep, 2f)) + folds;
                return Middle(y) + Vector3.up * y + way * out_;
            }
            Sheet(points, corners, pictures, Around, Down, Body);

            // The sleeve she has her arm in, and the one that hangs.
            var arm = new[] { Vector3.Lerp(right, neck, 0.16f), right, Vector3.Lerp(right, elbow, 0.5f), elbow, Vector3.Lerp(elbow, wrist, 0.5f), Vector3.Lerp(elbow, wrist, 0.93f) };
            Tube(points, corners, pictures, arm, new[] { 0.070f, 0.082f, 0.076f, 0.070f, 0.064f, 0.066f }, 1f);
            var hang = Body(0.80f, 0.06f) + back * 0.045f;
            var empty = new[] { hang, hang + new Vector3(0f, -0.10f, 0f) + back * 0.015f, hang + new Vector3(0f, -0.30f, 0f), hang + new Vector3(0f, -0.52f, 0f) - back * 0.005f };
            Tube(points, corners, pictures, empty, new[] { 0.040f, 0.066f, 0.062f, 0.060f }, 0.55f);

            var mesh = new Mesh { name = "Loose coat" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, pictures);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Cloth has two sides, and they are drawn a little apart.</summary>
        private static void Sheet(List<Vector3> points, List<int> corners, List<Vector2> pictures, int columns, int rows, System.Func<float, float, Vector3> at)
        {
            foreach (var side in new[] { 1f, -1f })
            {
                var first = points.Count;
                for (var row = 0; row <= rows; row++)
                for (var column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns, v = row / (float)rows;
                    var along = at(Mathf.Min(1f, u + 0.01f), v) - at(Mathf.Max(0f, u - 0.01f), v);
                    var down = at(u, Mathf.Min(1f, v + 0.01f)) - at(u, Mathf.Max(0f, v - 0.01f));
                    points.Add(at(u, v) + Vector3.Cross(down, along).normalized * side * Thick / 2f);
                    pictures.Add(new Vector2(u * 1.1f, v));
                    if (row == rows || column == columns) continue;
                    int a = first + row * (columns + 1) + column, b = a + 1, c = a + columns + 1, d = c + 1;
                    corners.AddRange(side > 0f ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                }
            }
        }

        private static void Tube(List<Vector3> points, List<int> corners, List<Vector2> pictures, Vector3[] line, float[] radius, float flat)
        {
            Vector3 Axis(int i) => (line[Mathf.Min(line.Length - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
            Vector3 At(float u, float v)
            {
                var place = v * (line.Length - 1);
                var i = Mathf.Min(line.Length - 2, (int)place);
                var share = place - i;
                var axis = Vector3.Slerp(Axis(i), Axis(i + 1), share);
                var side = Vector3.Cross(axis, Mathf.Abs(axis.z) > 0.9f ? Vector3.up : Vector3.forward).normalized;
                var other = Vector3.Cross(axis, side);
                var turn = -u * 2f * Mathf.PI;
                var size = Mathf.Lerp(radius[i], radius[i + 1], share) * (1f + 0.05f * Mathf.Sin(v * 38f + Mathf.Sin(turn) * 1.5f));
                return Vector3.Lerp(line[i], line[i + 1], share) + (side * Mathf.Cos(turn) + other * Mathf.Sin(turn) * flat) * size;
            }
            Sheet(points, corners, pictures, Ring, 24, At);
        }
    }
}
