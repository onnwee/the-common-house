using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Lights the lamps of a switchboard the way the story has them.</summary>
    public sealed class HouseBoard : MonoBehaviour
    {
        /// <summary>Half a second on, half a second off.</summary>
        public static bool BlinkOn => Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;

        [Tooltip("The lit glass of each line, from line 1.")]
        [SerializeField] private GameObject[] lamps;
        private HouseDirector director;

        public void Configure(GameObject[] lit) => lamps = lit;

        private void Awake() => director = FindFirstObjectByType<HouseDirector>();

        private void Update()
        {
            if (director == null || director.State == null) return;
            for (var i = 0; i < lamps.Length; i++)
            {
                var state = director.State.Board[i + 1];
                var lit = state == LampState.On || state == LampState.Blinking && BlinkOn;
                if (lamps[i].activeSelf != lit) lamps[i].SetActive(lit);
            }
        }
    }
}
