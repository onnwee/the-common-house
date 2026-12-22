using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace CommonHouse.House
{
    /// <summary>Walkable floor worked out from the house's own colliders when the scene starts.</summary>
    public sealed class HouseRoutes : MonoBehaviour
    {
        [SerializeField] private Bounds area = new Bounds(new Vector3(0f, 1f, -8f), new Vector3(30f, 4f, 28f));
        private NavMeshDataInstance floor;
        private static Vector3 middle;

        public void Configure(Bounds walkable) => area = walkable;

        /// <summary>
        /// People and things that come and go are not part of the floor, so they are left out. Only floor
        /// joined to <paramref name="known"/> counts: a table top is flat too, and so is the floor under it.
        /// </summary>
        public void Build(IEnumerable<Transform> passing, Vector3 known)
        {
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = 0.26f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.2f;
            settings.agentSlope = 20f;
            var ignored = passing.Select(item => new NavMeshBuildMarkup { root = item, ignoreFromBuild = true }).ToList();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(area, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            floor.Remove();
            floor = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings, sources, area, Vector3.zero, Quaternion.identity));
            middle = known;
        }

        private void OnDestroy() => floor.Remove();

        /// <summary>A walkable point close to this one, or false when there is none within a metre and a half.</summary>
        public static bool Nearest(Vector3 point, out Vector3 found)
        {
            foreach (var reach in new[] { 0f, 0.4f, 0.8f, 1.2f })
            {
                var best = float.MaxValue;
                found = point;
                for (var turn = 0; turn < (reach > 0f ? 8 : 1); turn++)
                {
                    if (!NavMesh.SamplePosition(point + Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * reach, out var sample, 0.4f, NavMesh.AllAreas)) continue;
                    var distance = (sample.position - point).sqrMagnitude;
                    if (distance >= best || Path(middle, sample.position) == null) continue;
                    best = distance;
                    found = sample.position;
                }
                if (best < float.MaxValue) return true;
            }
            found = point;
            return false;
        }

        /// <summary>Corners from one point to another, or null when no route joins them.</summary>
        public static Vector3[] Route(Vector3 from, Vector3 to) => Nearest(from, out var start) && Nearest(to, out var end) ? Path(start, end) : null;

        private static Vector3[] Path(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete ? path.corners : null;
        }
    }
}
