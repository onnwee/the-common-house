using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace CommonHouse.House
{
    /// <summary>Walkable floor of each place, worked out from its own colliders the first time the player goes there.</summary>
    public sealed class HouseRoutes : MonoBehaviour
    {
        private readonly Dictionary<HousePlace, NavMeshDataInstance> floors = new Dictionary<HousePlace, NavMeshDataInstance>();
        private static Vector3 middle;

        /// <summary>
        /// The place must be switched on. People and things that come and go are not part of the floor, so
        /// they are left out. Only floor joined to the place's entrance counts: a table top is flat too, and
        /// so is the floor under it.
        /// </summary>
        public void Enter(HousePlace place, IEnumerable<Transform> passing)
        {
            middle = place.Entrances[0].position;
            if (floors.ContainsKey(place)) return;
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = 0.26f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.2f;
            settings.agentSlope = 20f;
            var ignored = passing.Select(item => new NavMeshBuildMarkup { root = item, ignoreFromBuild = true }).ToList();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(place.Area, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            floors.Add(place, NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings, sources, place.Area, Vector3.zero, Quaternion.identity)));
        }

        private void OnDestroy()
        {
            foreach (var floor in floors.Values) floor.Remove();
        }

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
