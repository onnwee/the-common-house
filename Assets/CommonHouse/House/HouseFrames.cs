using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CommonHouse.Player;
using CommonHouse.Shell;
using CommonHouse.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CommonHouse.House
{
    /// <summary>
    /// Measures how fast a built player draws the whole building, the recordings and Case 01: from fixed
    /// places, with people in the room and no frame limit, it looks once all the way round and writes the
    /// frame times. It runs only in the test environment with its exact command flag.
    /// </summary>
    public sealed class HouseFrames : MonoBehaviour
    {
        private const string Argument = "--common-house-smoke=frames";
        private const float TurnSeconds = 8f;

        private static readonly (string Name, Vector3 Eye, Vector3 Target, string[] People)[] Places =
        {
            ("step", new Vector3(0.9f, 1.65f, -20f), new Vector3(-0.4f, 2.1f, -16f), new[] { "ivo doorstep" }),
            ("commons", new Vector3(3.8f, 1.65f, -9.0f), new Vector3(-3f, 1.1f, -14f), new[] { "ivo counter", "ren map-stand", "min map-side", "kit sofa-a", "dev commons", "jo reception-side" }),
            ("talk", new Vector3(-1.2f, 1.6f, -11.6f), new Vector3(-1.5f, 1.45f, -10.6f), new[] { "ren commons" }),
            ("kitchen", new Vector3(3.4f, 1.65f, -0.6f), new Vector3(-3f, 1.0f, 1.6f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "dev kitchen-side", "min kitchen-counter-b", "kit kitchen-door" }),
            ("radio", new Vector3(-7.2f, 1.65f, -0.6f), new Vector3(-9.6f, 0.95f, 3f), new[] { "ren radio-seat", "jo radio-stand", "min radio-west" }),
            ("repair", new Vector3(-9.6f, 1.65f, -8.6f), new Vector3(-8.2f, 0.9f, -14.8f), new[] { "dev bench", "kit repair", "min terminals" }),
        };

        private static readonly (string Name, Vector3 Eye, Vector3 Target)[] CasePlaces =
        {
            ("case-radio", new Vector3(-9.6f, 1.6f, 0.4f), new Vector3(-10.2f, 0.9f, -2.6f)),
            ("case-kitchen", new Vector3(2.8f, 1.6f, -1.4f), new Vector3(0.3f, 0.9f, 1.8f)),
            ("case-workshop", new Vector3(11.2f, 1.65f, 0.9f), new Vector3(11.5f, 1.4f, 2.5f)),
        };

        private readonly List<string> lines = new List<string>();
        private string output;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartWhenRequested()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal) || !Environment.GetCommandLineArgs().Contains(Argument)) return;
            var owner = new GameObject("Frame times");
            DontDestroyOnLoad(owner);
            owner.AddComponent<HouseFrames>();
        }

        private IEnumerator Start()
        {
            output = Path.Combine(Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH") ?? string.Empty, "frames");
            Directory.CreateDirectory(output);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            lines.Add("device " + SystemInfo.graphicsDeviceName);
            lines.Add("screen " + Screen.width + "x" + Screen.height);
            yield return Open(SceneFlow.House);
            var spots = FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).ToDictionary(spot => spot.Id);
            var residents = FindObjectsByType<HouseResident>(FindObjectsSortMode.None).ToDictionary(item => item.Id);
            // The house on its last night, after every first outcome.
            foreach (var trace in FindObjectsByType<HouseTrace>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                trace.Content.gameObject.SetActive(Condition.Parse(trace.Condition).Holds(fact => !fact.StartsWith("CC-") && !fact.StartsWith("MO-") && !fact.EndsWith("O02")));
            foreach (var (name, eye, target, people) in Places)
            {
                foreach (var resident in residents.Values) resident.PlaceAt(null);
                foreach (var parts in people.Select(entry => entry.Split(' '))) residents[parts[0]].PlaceAt(spots[parts[1]]);
                yield return Measure(name, eye, target);
            }
            // The other floors and the recordings, from where the player comes in.
            var places = FindObjectsByType<HousePlace>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            foreach (var place in places.Where(item => !item.gameObject.activeSelf).ToArray())
            {
                foreach (var item in places) item.gameObject.SetActive(item == place);
                var entrance = place.Entrances[0];
                var eye = entrance.position + Vector3.up * 1.65f;
                yield return Measure(place.Id, eye, eye + entrance.forward);
            }
            yield return Open(SceneFlow.CaseFile);
            foreach (var (name, eye, target) in CasePlaces) yield return Measure(name, eye, target);
            File.WriteAllText(Path.Combine(output, "frames.txt"), string.Join("\n", lines) + "\n");
            Application.Quit(0);
        }

        private static IEnumerator Open(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            FindFirstObjectByType<FirstPersonMovement>().enabled = false;
            // Nobody is playing, and the game's panels would cover the view.
            foreach (var panel in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(item => item.GetType().Name.EndsWith("Overlay"))) panel.enabled = false;
        }

        private IEnumerator Measure(string name, Vector3 eye, Vector3 target)
        {
            var view = Camera.main.transform;
            view.position = eye;
            view.LookAt(target);
            var from = view.rotation;
            // Once round quickly first, so that nothing is drawn for the first time while the clock runs.
            for (var turned = 0f; turned < 360f; turned += 180f * Time.unscaledDeltaTime) { view.rotation = Quaternion.AngleAxis(turned, Vector3.up) * from; yield return null; }
            view.rotation = from;
            yield return new WaitForSecondsRealtime(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
            yield return new WaitForSecondsRealtime(0.8f);
            var times = new List<float>();
            var card = new List<float>();
            var latest = new FrameTiming[1];
            for (var elapsed = 0f; elapsed < TurnSeconds; elapsed += Time.unscaledDeltaTime)
            {
                view.rotation = Quaternion.AngleAxis(360f * elapsed / TurnSeconds, Vector3.up) * from;
                yield return null;
                times.Add(Time.unscaledDeltaTime * 1000f);
                // Other programs slow the processor down; the graphics card's own time says more about the look.
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, latest) == 1 && latest[0].gpuFrameTime > 0) card.Add((float)latest[0].gpuFrameTime);
            }
            times.Sort();
            card.Sort();
            string Ms(float value) => value.ToString("F1", CultureInfo.InvariantCulture);
            lines.Add(name + " fps " + Ms(1000f / times.Average()) + " average-ms " + Ms(times.Average()) + " slow-ms " + Ms(times[(int)(times.Count * 0.95f)]) + " worst-ms " + Ms(times[times.Count - 1])
                + (card.Count == 0 ? " card-ms unknown" : " card-ms " + Ms(card.Average()) + " card-slow-ms " + Ms(card[(int)(card.Count * 0.95f)])));
        }
    }
}
