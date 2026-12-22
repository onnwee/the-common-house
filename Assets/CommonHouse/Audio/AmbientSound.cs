using UnityEngine;

namespace CommonHouse.Audio
{
    /// <summary>A loop heard near one place, such as the receiver or the racks. A range of 0 means everywhere.</summary>
    public sealed class AmbientSound : MonoBehaviour
    {
        [SerializeField] private string loop;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
        [SerializeField] private float range = 6f;

        public string Loop => loop;

        public void Configure(string loopName, float level, float metres)
        {
            loop = loopName;
            volume = level;
            range = metres;
        }

        private void Start()
        {
            var clip = HouseSound.Loop(loop);
            if (clip == null) return;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = range > 0f ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.8f;
            source.maxDistance = Mathf.Max(range, 1f);
            source.dopplerLevel = 0f;
            source.Play();
        }
    }
}
