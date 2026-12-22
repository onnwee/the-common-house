using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Somewhere a resident can be. Its forward axis is the way they face.</summary>
    public sealed class HouseSpot : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private bool seated;
        [SerializeField] private string idle;

        public string Id => id;
        public bool Seated => seated;
        public string Idle => idle;
        /// <summary>Where someone stands before sitting down here.</summary>
        public Vector3 Approach => seated ? transform.position + transform.forward * 0.55f : transform.position;

        public void Configure(string spotId, bool isSeated, string idleClip)
        {
            id = spotId;
            seated = isSeated;
            idle = idleClip;
        }
    }
}
