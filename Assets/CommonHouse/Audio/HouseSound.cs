using System.Collections.Generic;
using System.Threading.Tasks;
using CommonHouse.Interface;
using UnityEngine;

namespace CommonHouse.Audio
{
    /// <summary>
    /// Plays the sound bank. One object survives scene changes. Sound only repeats what is also on
    /// screen as text, so nothing here can be the sole carrier of a clue.
    /// </summary>
    public sealed class HouseSound : MonoBehaviour
    {
        private static HouseSound instance;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource cue, small, voice, music;
        private string musicName;
        private float musicLevel;
        // Music is long enough to render away from the main thread.
        private Task<float[]> rendering;
        private string renderingName;

        private static HouseSound Instance
        {
            get
            {
                if (instance != null) return instance;
                var owner = new GameObject("House sound");
                DontDestroyOnLoad(owner);
                return instance = owner.AddComponent<HouseSound>();
            }
        }

        // Nothing is heard in automated runs, and rendering every sound would slow them down.
        private static bool Off => GameSettings.Automated;

        private void Awake()
        {
            cue = Source(); small = Source(); voice = Source(); music = Source();
            music.loop = true;
            music.volume = 0f;
            GameSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void OnDestroy() => GameSettings.Changed -= ApplyVolume;

        private void Update()
        {
            if (rendering != null && rendering.IsCompleted)
            {
                clips[renderingName] = Make(renderingName, rendering.Result);
                rendering = null;
                // Something else may have been asked for meanwhile.
                if (musicName == renderingName) StartMusic();
            }
            var goal = musicName == null ? 0f : musicLevel * GameSettings.Music;
            music.volume = Mathf.MoveTowards(music.volume, goal, Time.unscaledDeltaTime * 0.4f);
            if (musicName == null && music.volume <= 0f && music.isPlaying) music.Stop();
        }

        /// <summary>A captioned event sound from season content.</summary>
        public static void Cue(string name)
        {
            if (Off || !SoundBank.Has(name)) return;
            Instance.cue.Stop();
            Instance.cue.clip = Instance.Clip(name);
            Instance.cue.Play();
        }

        /// <summary>Ends a long cue when its caption is dismissed.</summary>
        public static void StopCue()
        {
            if (!Off && instance != null) instance.cue.Stop();
        }

        /// <summary>An interface sound or a footstep; these may overlap.</summary>
        public static void Small(string name, float volume = 1f)
        {
            if (!Off) Instance.small.PlayOneShot(Instance.Clip(name), volume);
        }

        /// <summary>One syllable while a line is being written out. Radio voices are thinner and quieter.</summary>
        public static void Syllable(string speaker, bool distant)
        {
            if (Off) return;
            var self = Instance;
            var key = "voice-" + speaker;
            if (!self.clips.TryGetValue(key, out var clip))
            {
                var (pitch, colour) = VoiceOf(speaker);
                self.clips[key] = clip = Make(key, SoundBank.Syllable(pitch, colour));
            }
            self.voice.pitch = 1f + 0.12f * (Random.value - 0.5f);
            self.voice.PlayOneShot(clip, distant ? 0.45f : 0.7f);
        }

        /// <summary>Fades to a loop, or to silence when the name is null.</summary>
        public static void Music(string name, float level = 0.6f)
        {
            if (Off) return;
            var self = Instance;
            self.musicLevel = level;
            if (self.musicName == name) return;
            self.musicName = name;
            if (name == null) return;
            if (self.clips.ContainsKey(name)) self.StartMusic();
            else if (self.renderingName != name || self.rendering == null)
            {
                self.renderingName = name;
                self.rendering = Task.Run(() => SoundBank.Render(name));
            }
        }

        private void StartMusic()
        {
            if (musicName == null) return;
            music.clip = Clip(musicName);
            music.volume = 0f;
            music.Play();
        }

        public static AudioClip Loop(string name) => Off ? null : Instance.Clip(name);

        /// <summary>Known people have a voice of their own; anyone else gets one from their name.</summary>
        private static (float Pitch, float Colour) VoiceOf(string speaker)
        {
            switch (speaker)
            {
                case "Ren": return (196f, 0.45f);
                case "Ivo": return (123f, 0.25f);
                case "Jo": return (233f, 0.7f);
                case "Min": return (247f, 0.4f);
                case "Dev": return (147f, 0.55f);
                case "Kit": return (175f, 0.8f);
                case "Nell": return (220f, 0.6f);
                case "Sable": return (165f, 0.65f);
                case "Mara": return (185f, 0.5f);
                case "Colin": return (131f, 0.35f);
                case "You": return (208f, 0.3f);
            }
            var hash = 17;
            foreach (var letter in speaker) hash = hash * 31 + letter;
            hash &= 0x7fffffff;
            return (120f + hash % 130, 0.2f + hash / 130 % 7 / 10f);
        }

        private void ApplyVolume() => AudioListener.volume = GameSettings.Volume;

        private AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Make(name, SoundBank.Render(name));
            return clip;
        }

        private static AudioClip Make(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
