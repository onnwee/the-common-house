using CommonHouse.Audio;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>The player's own steps, harder on tiles and paving than on carpet.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Footsteps : MonoBehaviour
    {
        private const float Stride = 1.45f;
        [SerializeField] private Bounds[] hardFloors = new Bounds[0];
        private Vector3 last;
        private float walked;

        public void Configure(Bounds[] hard) => hardFloors = hard;

        private void Start() => last = transform.position;

        private void Update()
        {
            var moved = transform.position - last;
            last = transform.position;
            moved.y = 0f;
            // A long jump is a change of place, not a step.
            if (moved.magnitude > 1f) { walked = 0f; return; }
            walked += moved.magnitude;
            if (walked < Stride) return;
            walked = 0f;
            var hard = false;
            foreach (var floor in hardFloors) hard |= floor.Contains(transform.position + Vector3.up * 0.5f);
            HouseSound.Small(hard ? "step-hard" : "step-soft", Random.Range(0.55f, 0.8f));
        }
    }
}
