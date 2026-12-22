using System.Collections;
using CommonHouse.Audio;
using CommonHouse.Interface;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CommonHouse.Shell
{
    /// <summary>Moves between the title screen, the house, and the case file behind a short fade to black.</summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        public const string Title = "Title";
        public const string House = "House";
        public const string CaseFile = "OutpostBlockout";
        private const float FadeSeconds = 0.5f;
        private static SceneFlow instance;
        private float black;

        public static bool Busy => instance != null;

        public static void Go(string scene)
        {
            if (instance != null) return;
            var owner = new GameObject("Scene flow");
            DontDestroyOnLoad(owner);
            instance = owner.AddComponent<SceneFlow>();
            instance.StartCoroutine(instance.Run(scene));
        }

        public static void Quit() => Application.Quit();

        private IEnumerator Run(string scene)
        {
            HouseSound.StopCue();
            while (black < 1f)
            {
                black = Mathf.Min(1f, black + Time.unscaledDeltaTime / FadeSeconds);
                yield return null;
            }
            // Let one black frame reach the screen before the load stalls it.
            yield return null;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            while (black > 0f)
            {
                black = Mathf.Max(0f, black - Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeSeconds);
                yield return null;
            }
            instance = null;
            Destroy(gameObject);
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            GameUi.Fill(screen, new Color(0f, 0f, 0f, black));
            if (black >= 1f) GameUi.Text(new Rect(0f, Screen.height - GameUi.Px(60), Screen.width - GameUi.Px(32), GameUi.Px(40)), "Loading", GameUi.Style(16, Face.Mono, TextAnchor.UpperRight), GameUi.Dim);
        }
    }
}
