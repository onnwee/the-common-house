using CommonHouse.Interaction;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Something season content can put a scene on: an object, or a resident.</summary>
    public sealed class HouseTarget : WorldInteractionTarget
    {
        [SerializeField] private string id;
        [SerializeField] private Vector3 centre;
        [SerializeField] private Vector3 markerOffset;

        public string Id => id;
        public Vector3 Centre => transform.position + centre;
        public Vector3 MarkerPoint => Centre + markerOffset;
        internal HouseDirector Director { get; set; }

        /// <summary>Offsets are in world axes: the middle of the thing, and where its marker floats above that.</summary>
        public void Configure(string targetId, Vector3 middle, Vector3 marker)
        {
            id = targetId;
            centre = middle;
            markerOffset = marker;
        }

        /// <summary>Empty when there is nothing to do here at the moment.</summary>
        public override string Prompt => Director == null ? string.Empty : Director.PromptAt(id);
        public override bool Interact() => Director != null && Director.Interact(id);
    }
}
