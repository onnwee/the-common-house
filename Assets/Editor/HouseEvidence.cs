using System;
using System.IO;
using System.Linq;
using CommonHouse.House;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CommonHouse.Editor
{
    /// <summary>Eye-level pictures of the season scenes with people posed at their spots, for reviewing the layout. Saves no scene.</summary>
    public static class HouseEvidence
    {
        private static readonly (string Name, Vector3 Eye, Vector3 Target, string[] People)[] Views =
        {
            ("step", new Vector3(0f, 1.65f, -20.0f), new Vector3(0f, 1.7f, -16f), new string[0]),
            ("step-out", new Vector3(0f, 1.65f, -17.0f), new Vector3(3f, 1.4f, -30f), new string[0]),
            ("door-open", new Vector3(-0.6f, 1.65f, -19.0f), new Vector3(0.4f, 1.4f, -14f), new[] { "ivo doorstep", "ren reception-side" }),
            ("commons", new Vector3(3.8f, 1.65f, -9.0f), new Vector3(-3f, 1.1f, -14f), new[] { "ivo counter", "ren map-stand", "min map-side", "kit sofa-a", "dev commons" }),
            ("commons-east", new Vector3(-3.6f, 1.65f, -9.0f), new Vector3(3.5f, 1.1f, -14f), new[] { "ivo counter", "ren reception-side" }),
            ("face-ren", new Vector3(-1.25f, 1.57f, -11.5f), new Vector3(-1.5f, 1.52f, -10.6f), new[] { "ren commons" }),
            ("face-ivo", new Vector3(-1.25f, 1.63f, -11.5f), new Vector3(-1.5f, 1.58f, -10.6f), new[] { "ivo commons" }),
            ("face-jo", new Vector3(-1.25f, 1.55f, -11.5f), new Vector3(-1.5f, 1.50f, -10.6f), new[] { "jo commons" }),
            ("face-min", new Vector3(-1.25f, 1.50f, -11.5f), new Vector3(-1.5f, 1.45f, -10.6f), new[] { "min commons" }),
            ("face-dev", new Vector3(-1.25f, 1.65f, -11.5f), new Vector3(-1.5f, 1.60f, -10.6f), new[] { "dev commons" }),
            ("face-kit", new Vector3(-1.25f, 1.70f, -11.5f), new Vector3(-1.5f, 1.65f, -10.6f), new[] { "kit commons" }),
            ("reception", new Vector3(1.0f, 1.65f, -11.4f), new Vector3(3.4f, 1.1f, -15.6f), new[] { "ivo counter" }),
            ("map", new Vector3(-2.3f, 1.65f, -12.6f), new Vector3(-4.8f, 1.55f, -12.9f), new[] { "min map-side" }),
            ("corridor", new Vector3(-3f, 1.65f, -6f), new Vector3(6f, 1.4f, -5.6f), new string[0]),
            ("kitchen", new Vector3(0.6f, 1.65f, -2.6f), new Vector3(0f, 0.9f, 2.5f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "kit kitchen-counter", "dev kitchen-side", "min kitchen-north" }),
            ("kitchen-table", new Vector3(-0.1f, 1.25f, 0.3f), new Vector3(0f, 0.95f, 2.4f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b" }),
            ("kitchen-side", new Vector3(3.4f, 1.65f, -0.6f), new Vector3(-3f, 1.0f, 1.6f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "dev kitchen-side", "min kitchen-north", "kit kitchen-door" }),
            ("radio", new Vector3(-7.2f, 1.65f, -0.6f), new Vector3(-9.6f, 0.95f, 3f), new[] { "ren radio-seat", "jo radio-stand", "min radio-west" }),
            ("radio-desk", new Vector3(-9.3f, 1.6f, 1.4f), new Vector3(-9.3f, 0.9f, 3.4f), new[] { "ren radio-seat" }),
            ("archive", new Vector3(8.2f, 1.65f, 0.8f), new Vector3(9.8f, 0.95f, -3.2f), new[] { "ren archive" }),
            ("tapes", new Vector3(8.9f, 1.65f, -1.7f), new Vector3(9.0f, 1.1f, -3.5f), new string[0]),
            ("reading-desk", new Vector3(9.6f, 1.65f, 0.6f), new Vector3(11.5f, 0.9f, 3.3f), new string[0]),
            ("repair", new Vector3(-9.6f, 1.65f, -8.6f), new Vector3(-8.2f, 0.9f, -14.8f), new[] { "dev bench", "kit repair", "min terminals" }),
            ("bench", new Vector3(-8.6f, 1.6f, -12.4f), new Vector3(-6.4f, 0.9f, -10.3f), new[] { "dev bench" }),
            ("terminals", new Vector3(-10.4f, 1.6f, -12.0f), new Vector3(-12.2f, 0.9f, -15f), new[] { "min terminals" }),
            ("racks", new Vector3(9.0f, 1.65f, -12.2f), new Vector3(7f, 1.0f, -15f), new[] { "min racks" }),
            ("sleeping", new Vector3(9.4f, 1.65f, -8.9f), new Vector3(12.6f, 0.6f, -10.4f), new string[0]),
        };

        /// <summary>Captures every view, or those named in COMMON_HOUSE_VIEWS, separated by commas.</summary>
        public static void Capture()
        {
            var output = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH");
            if (string.IsNullOrEmpty(output) || System.Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV") != "test")
                throw new InvalidOperationException("Use the disposable verification environment.");
            output = Path.Combine(output, "house-views");
            Directory.CreateDirectory(output);
            var only = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_VIEWS");
            bool Wanted(string name) => string.IsNullOrEmpty(only) || only.Split(',').Contains(name);
            OutpostEvidence.renderLines = 448;
            if (Wanted("title"))
            {
                EditorSceneManager.OpenScene(HouseSceneGenerator.TitlePath);
                Cut();
                OutpostEvidence.Save(Camera.main, Path.Combine(output, "title.png"));
            }
            EditorSceneManager.OpenScene(HouseSceneGenerator.HousePath);
            Cut();
            var camera = Camera.main;
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).ToDictionary(spot => spot.Id);
            var residents = UnityEngine.Object.FindObjectsByType<HouseResident>(FindObjectsSortMode.None).ToDictionary(item => item.Id);
            var traces = UnityEngine.Object.FindObjectsByType<HouseTrace>(FindObjectsSortMode.None);
            AnimationMode.StartAnimationMode();
            foreach (var (name, eye, target, people) in Views)
            {
                if (!Wanted(name)) continue;
                foreach (var trace in traces)
                {
                    // Before the knock on the step; everywhere else, the house after every first outcome.
                    var before = trace.Condition.StartsWith("!");
                    var content = (GameObject)new SerializedObject(trace).FindProperty("content").objectReferenceValue;
                    content.SetActive(name == "step" ? before : !before && !trace.Condition.EndsWith("O02"));
                }
                // Switching people off and on makes the renderer take their new pose; no frame passes between pictures.
                foreach (var resident in residents.Values) resident.gameObject.SetActive(false);
                AnimationMode.BeginSampling();
                foreach (var (resident, spot) in people.Select(entry => entry.Split(' ')).Select(parts => (residents[parts[0]], spots[parts[1]])))
                {
                    resident.gameObject.SetActive(true);
                    var clip = !string.IsNullOrEmpty(spot.Idle) ? spot.Idle : spot.Seated ? "sitting-idle" : new SerializedObject(resident).FindProperty("standingIdle").stringValue;
                    var motion = AssetDatabase.LoadAllAssetsAtPath(ResidentAnimation.ClipRoot + "/" + clip + ".fbx").OfType<AnimationClip>().First(item => item.name == clip);
                    AnimationMode.SampleAnimationClip(resident.gameObject, motion, 1.2f);
                }
                AnimationMode.EndSampling();
                foreach (var parts in people.Select(entry => entry.Split(' '))) residents[parts[0]].transform.SetPositionAndRotation(spots[parts[1]].transform.position, spots[parts[1]].transform.rotation);
                camera.transform.position = eye;
                camera.transform.LookAt(target);
                OutpostEvidence.Save(camera, Path.Combine(output, name + ".png"));
            }
            AnimationMode.StopAnimationMode();
            Debug.Log("[house] captured views to " + output);
        }

        // Scenes cut their large surfaces up when they start; pictures should show the same light.
        private static void Cut()
        {
            UnityEngine.Object.FindFirstObjectByType<CommonHouse.Look.RetroSurfaces>().Apply();
            UnityEngine.Object.FindFirstObjectByType<CommonHouse.Look.RetroLighting>().Apply();
        }
    }
}
