using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CommonHouse.House
{
    /// <summary>Somebody in a recording: one moment of one movement, held still.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HouseFigure : MonoBehaviour
    {
        [SerializeField] private string clip;
        [SerializeField, Range(0f, 1f)] private float moment;
        [SerializeField] private bool looks;
        [Tooltip("What the head is turned to, in world space.")]
        [SerializeField] private Vector3 at;

        // Forty people wait by one door in six poses. Whoever stands alike shares one shape.
        private static readonly Dictionary<string, Mesh> Shapes = new Dictionary<string, Mesh>();
        private bool still;

        public string Clip => clip;
        public float Moment => moment;

        public void Configure(string pose, float share)
        {
            clip = pose;
            moment = share;
        }

        public void LookAt(Vector3 point)
        {
            looks = true;
            at = point;
        }

        private void OnEnable()
        {
            if (still) return;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play(HouseResident.StateOf(clip), 0, moment);
            animator.Update(0f);
            TurnHead(animator);
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>()) Freeze(skin);
            animator.enabled = false;
            still = true;
        }

        /// <summary>Turns the head towards what it looks at, as far as a neck goes.</summary>
        public void TurnHead(Animator animator)
        {
            if (!looks) return;
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var turn = Quaternion.FromToRotation(transform.forward, (at - head.position).normalized);
            head.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, 62f) * head.rotation;
        }

        /// <summary>Swaps a body that could move for a plain copy of its shape, which costs much less to draw.</summary>
        private void Freeze(SkinnedMeshRenderer skin)
        {
            var key = string.Join("|", skin.sharedMesh.GetInstanceID(), clip, moment, looks ? at.ToString() : "");
            if (!Shapes.TryGetValue(key, out var shape) || shape == null)
            {
                shape = new Mesh { name = skin.name + " held", indexFormat = skin.sharedMesh.indexFormat };
                skin.BakeMesh(shape, true);
                Shapes[key] = shape;
            }
            var copy = new GameObject(skin.name + " held") { layer = skin.gameObject.layer };
            copy.transform.SetParent(skin.transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = shape;
            var drawn = copy.AddComponent<MeshRenderer>();
            drawn.sharedMaterials = skin.sharedMaterials;
            drawn.renderingLayerMask = skin.renderingLayerMask;
            drawn.shadowCastingMode = skin.shadowCastingMode;
            drawn.lightProbeUsage = LightProbeUsage.BlendProbes;
            skin.enabled = false;
        }
    }
}
