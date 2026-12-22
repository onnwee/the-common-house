using System;
using System.IO;
using UnityEngine;

namespace CommonHouse.Interface
{
    /// <summary>
    /// The player's options, kept in settings.json next to the saves. PlayerPrefs is not used: started
    /// with -screen-fullscreen, a Linux player reads and writes it in a folder that belongs to no
    /// game. Automated runs always use the defaults and never write, so they neither read nor change
    /// what a person has chosen on the same machine.
    /// </summary>
    public static class GameSettings
    {
        [Serializable]
        private sealed class Options
        {
            public float sensitivity = 1f, volume = 0.8f, music = 0.7f, textScale = 1f;
            public bool invertLook, instantText, alwaysShowWay, fullscreen = true;
        }

        private static Options options;

        /// <summary>Raised after an option changes, so that sound, look, and text can follow at once.</summary>
        public static event Action Changed;

        public static bool Automated => Application.isBatchMode
            || string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal);

        /// <summary>1 is the shipped look speed.</summary>
        public static float Sensitivity { get => Current.sensitivity; set => Set(ref Current.sensitivity, Mathf.Clamp(value, 0.2f, 3f)); }
        public static float Volume { get => Current.volume; set => Set(ref Current.volume, Mathf.Clamp01(value)); }
        public static float Music { get => Current.music; set => Set(ref Current.music, Mathf.Clamp01(value)); }
        public static float TextScale { get => Current.textScale; set => Set(ref Current.textScale, Mathf.Clamp(value, 1f, 1.5f)); }
        public static bool InvertLook { get => Current.invertLook; set => Set(ref Current.invertLook, value); }
        /// <summary>Lines appear whole instead of a letter at a time.</summary>
        public static bool InstantText { get => Current.instantText; set => Set(ref Current.instantText, value); }
        /// <summary>Keep the marker for the current goal on screen.</summary>
        public static bool AlwaysShowWay { get => Current.alwaysShowWay; set => Set(ref Current.alwaysShowWay, value); }

        public static bool Fullscreen
        {
            get => Current.fullscreen;
            set
            {
                Set(ref Current.fullscreen, value);
                if (!Automated) ApplyScreen();
            }
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, "settings.json");

        private static Options Current => options ??= Automated ? new Options() : Read();

        /// <summary>Fills the desktop, or opens a 1280 by 720 window.</summary>
        public static void ApplyScreen()
        {
            if (Fullscreen) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }

        private static Options Read()
        {
            var read = new Options();
            try
            {
                if (File.Exists(SavePath)) JsonUtility.FromJsonOverwrite(File.ReadAllText(SavePath), read);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException || problem is ArgumentException)
            {
                Debug.LogWarning("[settings] Using the defaults: " + problem.Message);
                read = new Options();
            }
            // The file can be edited by hand, so the limits apply here too.
            read.sensitivity = Mathf.Clamp(read.sensitivity, 0.2f, 3f);
            read.volume = Mathf.Clamp01(read.volume);
            read.music = Mathf.Clamp01(read.music);
            read.textScale = Mathf.Clamp(read.textScale, 1f, 1.5f);
            return read;
        }

        private static void Set<T>(ref T field, T value) where T : struct, IEquatable<T>
        {
            if (field.Equals(value)) return;
            field = value;
            if (!Automated) Write();
            Changed?.Invoke();
        }

        private static void Write()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(SavePath, JsonUtility.ToJson(options, true));
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("[settings] Not saved: " + problem.Message);
            }
        }
    }
}
