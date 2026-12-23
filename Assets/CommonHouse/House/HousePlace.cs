using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>
    /// One floor of the building, or one recording to stand in. All of them are in the same scene, far
    /// apart, and only the one the player is in is switched on.
    /// </summary>
    public sealed class HousePlace : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField] private Bounds area;
        [SerializeField] private Transform[] entrances;

        public string Id => id;
        /// <summary>What people call it.</summary>
        public string Title => title;
        /// <summary>World space around everything that can be walked on.</summary>
        public Bounds Area => area;
        /// <summary>Where people come in and go out. The first is used when the way in has none of its own.</summary>
        public Transform[] Entrances => entrances;

        /// <summary>Where somebody arrives who comes from another place, facing the way they walk in.</summary>
        public Transform EntranceFrom(string place)
        {
            foreach (var entrance in entrances) if (entrance.name == EntranceName(place)) return entrance;
            return entrances[0];
        }

        public static string EntranceName(string place) => "From " + place;

        public void Configure(string placeId, string shownName, Bounds walkable, Transform[] ways)
        {
            id = placeId;
            title = shownName;
            area = walkable;
            entrances = ways;
        }
    }
}
