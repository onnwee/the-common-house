using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Somebody in a recording: one moment of one movement, held still.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HouseFigure : MonoBehaviour
    {
        [SerializeField] private string clip;
        [SerializeField, Range(0f, 1f)] private float moment;

        public void Configure(string pose, float share)
        {
            clip = pose;
            moment = share;
        }

        // Runs each time the recording is switched on, because an Animator forgets its pose when it is switched off.
        private void OnEnable() => Hold(GetComponent<Animator>());

        public void Hold(Animator animator)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.Play(HouseResident.StateOf(clip), 0, moment);
            animator.Update(0f);
            animator.speed = 0f;
        }
    }
}
