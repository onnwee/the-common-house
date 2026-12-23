using System;
using System.IO;
using System.Linq;
using CommonHouse.House;
using CommonHouse.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CommonHouse.Editor
{
    /// <summary>Eye-level pictures of every place with people posed at their spots, for reviewing the layout. Saves no scene.</summary>
    public static class HouseEvidence
    {
        // What has happened by each part of the story, so that the right things are there to be seen.
        private const string Start = "", In = "IN-S00 IN-S01 IN-OPEN IN-S02 IN-S03 IN-S04 IN-S05 IN-S06",
            Later = In + " IN-S07 IN-S08 MD-S00 MD-O01 NR-S00 NR-O01 SW-S00 SW-O01 RR-O01 PA-O01 SB-O01 LS-S00 LS-S01 LS-O01 HC-O01 HC-END", Other = In + " IN-S07 IN-S08 MD-S00 MD-O02 NR-S00 NR-O02 SW-S00 SW-O02 RR-O02 PA-O02 SB-O02 LS-S00 LS-O02 HC-O02 DR-O02 ND-O02 TM-O02",
            Dark = Later + " HC-S03 ND-S00 DR-S10 DR-O01 ND-S08 ND-O01 TM-O01 ND-LOCKER", Seats = Dark + " CC-S02",
            Found = Seats + " CC-END CC-O01 MO-UP MO-S01", Alone = Seats + " CC-END CC-O03 MO-UP MO-S01", Holding = Seats + " CC-END CC-O02 MO-UP MO-S01";

        private static readonly (string Name, string Place, string When, Vector3 Eye, Vector3 Target, string[] People)[] Views =
        {
            ("box", "house", Start, new Vector3(0f, 1.5f, -26.1f), new Vector3(0f, 1.2f, -27f), new string[0]),
            ("box-turn", "house", Start, new Vector3(0f, 1.5f, -26.3f), new Vector3(0f, 1.9f, -16f), new string[0]),
            ("path", "house", Start, new Vector3(0f, 1.45f, -23.6f), new Vector3(0f, 2.3f, -16f), new string[0]),
            ("step", "house", Start, new Vector3(0f, 1.65f, -20.0f), new Vector3(0f, 1.7f, -16f), new string[0]),
            ("step-out", "house", In, new Vector3(0f, 1.65f, -17.0f), new Vector3(0.3f, 0.6f, -26f), new string[0]),
            ("step-chalk", "house", Dark, new Vector3(-1.2f, 1.65f, -18.4f), new Vector3(-0.6f, 0f, -21.6f), new[] { "ren doorstep" }),
            ("door-open", "house", In, new Vector3(-0.6f, 1.65f, -19.0f), new Vector3(0.4f, 1.4f, -14f), new[] { "ivo doorstep", "ren reception-side" }),
            ("commons", "house", Later, new Vector3(3.8f, 1.65f, -9.0f), new Vector3(-3f, 1.1f, -14f), new[] { "ivo counter", "ren map-stand", "min map-side", "kit sofa-a", "dev commons" }),
            ("commons-west", "house", Later, new Vector3(1.4f, 1.65f, -12.4f), new Vector3(-4.6f, 1.3f, -9.6f), new[] { "nell lounge-chair" }),
            ("reception", "house", Later, new Vector3(1.0f, 1.65f, -11.4f), new Vector3(3.4f, 1.1f, -15.6f), new[] { "ivo counter" }),
            ("counter", "house", Other, new Vector3(2.7f, 1.75f, -13.4f), new Vector3(2.9f, 1.15f, -14.7f), new string[0]),
            ("map", "house", Later, new Vector3(-2.3f, 1.65f, -12.6f), new Vector3(-4.8f, 1.55f, -13.2f), new[] { "min map-side" }),
            ("corridor", "house", Later, new Vector3(-3f, 1.65f, -6f), new Vector3(9f, 1.3f, -5.9f), new string[0]),
            ("corridor-west", "house", Later, new Vector3(-6f, 1.65f, -6f), new Vector3(-14f, 1.3f, -5.8f), new string[0]),
            ("stairs-door", "house", Later, new Vector3(11.4f, 1.65f, -5.6f), new Vector3(12.9f, 1.3f, -7.9f), new[] { "nell stairs-side" }),
            ("photo", "house", Later, new Vector3(4.5f, 1.65f, -5.3f), new Vector3(4.6f, 1.6f, -4.1f), new string[0]),
            ("noticeboard", "house", Later, new Vector3(-4.0f, 1.65f, -6.4f), new Vector3(-4.1f, 1.65f, -7.8f), new string[0]),
            ("kitchen", "house", Later, new Vector3(0.6f, 1.65f, -2.6f), new Vector3(0.4f, 0.9f, 2.5f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "ren kitchen-counter", "dev kitchen-side", "nell kitchen-chair-c", "kit kitchen-counter-b" }),
            ("kitchen-sink", "house", Later, new Vector3(1.6f, 1.65f, 0.4f), new Vector3(3.0f, 1.2f, 3.6f), new string[0]),
            ("kitchen-side", "house", Other, new Vector3(3.4f, 1.65f, -0.6f), new Vector3(-3f, 1.0f, 1.9f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "dev kitchen-side", "kit kitchen-door" }),
            ("radio", "house", Later, new Vector3(-7.2f, 1.65f, -0.6f), new Vector3(-10.2f, 0.95f, 3f), new[] { "ren radio-seat", "jo radio-stand", "min radio-west" }),
            ("radio-desk", "house", Later, new Vector3(-9.3f, 1.6f, 1.4f), new Vector3(-9.3f, 0.9f, 3.4f), new string[0]),
            ("board", "house", Later, new Vector3(-11.0f, 1.65f, 0.4f), new Vector3(-13.6f, 1.1f, 0.7f), new[] { "ivo board-side" }),
            ("board-near", "house", Later, new Vector3(-12.7f, 1.45f, 0.7f), new Vector3(-13.6f, 1.25f, 0.7f), new string[0]),
            ("archive", "house", Later, new Vector3(8.2f, 1.65f, 0.8f), new Vector3(9.8f, 0.95f, -3.2f), new[] { "ren archive" }),
            ("reading-desk", "house", Other, new Vector3(9.6f, 1.65f, 0.6f), new Vector3(11.5f, 0.9f, 3.3f), new string[0]),
            ("repair", "house", Later, new Vector3(-9.6f, 1.65f, -8.6f), new Vector3(-8.2f, 0.9f, -14.8f), new[] { "dev bench", "kit repair", "min terminals" }),
            ("bench", "house", Later, new Vector3(-8.2f, 1.6f, -12.2f), new Vector3(-6.4f, 0.8f, -10.8f), new string[0]),
            ("terminals", "house", Later, new Vector3(-10.4f, 1.6f, -12.0f), new Vector3(-11.4f, 1.2f, -15.6f), new[] { "min terminals" }),
            ("racks", "house", Later, new Vector3(9.4f, 1.65f, -12.4f), new Vector3(9.6f, 1.0f, -15f), new string[0]),
            ("sleeping", "house", In + " IN-S08", new Vector3(9.4f, 1.65f, -8.9f), new Vector3(12.8f, 0.6f, -10.0f), new string[0]),

            ("candle-kitchen", "house", Dark, new Vector3(0.6f, 1.65f, -2.6f), new Vector3(0.4f, 0.9f, 2.5f), new[] { "ivo kitchen-chair-a", "jo kitchen-chair-b", "ren kitchen-counter", "dev kitchen-side", "nell kitchen-chair-c" }),
            ("candle-corridor", "house", Dark, new Vector3(-3f, 1.65f, -6f), new Vector3(9f, 1.3f, -5.9f), new string[0]),
            ("candle-commons", "house", Dark, new Vector3(3.8f, 1.65f, -9.0f), new Vector3(-3f, 1.1f, -14f), new[] { "ivo counter", "kit sofa-a" }),
            ("candle-radio", "house", Dark, new Vector3(-7.2f, 1.65f, -0.6f), new Vector3(-11.6f, 0.95f, 2.4f), new[] { "ren radio-seat", "ivo board-side" }),
            ("candle-bed", "house", Dark, new Vector3(9.4f, 1.65f, -8.9f), new Vector3(12.8f, 0.6f, -10.0f), new string[0]),

            ("morning-bed", "house", Found, new Vector3(12.0f, 1.2f, -9.8f), new Vector3(9.6f, 2.4f, -9.0f), new string[0]),
            ("morning-kitchen", "house", Found, new Vector3(-1.6f, 1.65f, -2.2f), new Vector3(1.4f, 1.0f, 3.2f), new[] { "ivo kitchen-counter-b", "jo kitchen-chair-a", "nell kitchen-chair-b", "ren kitchen-counter" }),
            ("morning-commons", "house", Found, new Vector3(3.0f, 1.65f, -8.9f), new Vector3(-1f, 1.1f, -15f), new[] { "ivo counter", "min commons", "dev commons-b" }),
            ("morning-door", "house", Found, new Vector3(0f, 1.65f, -15.2f), new Vector3(0.3f, 1.2f, -30f), new string[0]),
            ("morning-step", "house", Found, new Vector3(-1.6f, 1.65f, -19.6f), new Vector3(3f, 1.7f, -34f), new string[0]),
            ("morning-west", "house", Found, new Vector3(0f, 1.65f, -21.6f), new Vector3(-16f, 1.7f, -32f), new string[0]),
            ("morning-hedge", "house", Found, new Vector3(2.4f, 1.65f, -31.5f), new Vector3(0f, 4.2f, -16f), new[] { "ren doorstep", "ivo reception-side" }),
            ("morning-box", "house", Found, new Vector3(-1.2f, 1.65f, -22.6f), new Vector3(0.4f, 1.1f, -26.5f), new string[0]),
            ("alone-step", "house", Alone, new Vector3(-0.6f, 1.65f, -20.2f), new Vector3(3.4f, 1.8f, -34f), new string[0]),
            ("holding-step", "house", Holding, new Vector3(0f, 1.65f, -17.0f), new Vector3(0.3f, 0.6f, -26f), new string[0]),

            ("stairs-foot", "stairs", Later, new Vector3(-0.9f, 1.65f, -2.6f), new Vector3(0.6f, 2.4f, 3f), new string[0]),
            ("stairs-up", "stairs", Later, new Vector3(1.9f, 5.0f, -3.1f), new Vector3(-0.6f, 5.2f, 2.8f), new string[0]),
            ("calls", "calls", Later, new Vector3(-10.4f, 1.65f, -7.0f), new Vector3(3f, 1.2f, 1.2f), new string[0]),
            ("calls-board", "calls", Later, new Vector3(1.5f, 1.65f, -0.8f), new Vector3(7.3f, 2.0f, 0.2f), new string[0]),
            ("calls-coat", "calls", Later, new Vector3(-6f, 1.65f, 4.4f), new Vector3(2f, 1.0f, 2.2f), new string[0]),
            ("hall", "hall", Later, new Vector3(-1.6f, 1.65f, -12.9f), new Vector3(1.2f, 1.9f, 0f), new string[0]),
            ("hall-14", "hall", Later, new Vector3(-0.6f, 1.65f, 1.0f), new Vector3(3.8f, 1.3f, 4.2f), new string[0]),
            ("hall-seat", "hall", Seats, new Vector3(2.3f, 1.65f, 3.4f), new Vector3(3.8f, 1.1f, 4.6f), new[] { "min hall.seat-6", "ivo hall.seat-5" }),
            ("hall-candles", "hall", Seats, new Vector3(-0.8f, 1.65f, -5.4f), new Vector3(2.6f, 1.0f, 0.6f), new[] { "ivo hall.seat-5", "jo hall.seat-4", "min hall.seat-6", "nell hall.seat-9", "ren hall.seat-2", "dev hall.seat-7", "kit hall.seat-1", "sable hall.seat-3" }),
            ("records", "records", Later, new Vector3(-4.9f, 1.65f, -4.0f), new Vector3(2.4f, 1.1f, 0.6f), new[] { "nell records.chair" }),
            ("records-aisle", "records", Later, new Vector3(-0.2f, 1.65f, -0.6f), new Vector3(-0.2f, 1.4f, 7f), new string[0]),
            ("records-lockers", "records", Dark, new Vector3(-1.6f, 1.65f, -2.0f), new Vector3(-5.6f, 1.2f, 0.4f), new string[0]),
            ("cellar", "cellar", Later, new Vector3(-3.2f, 1.65f, -6.7f), new Vector3(1.0f, 1.1f, 0.6f), new[] { "dev cellar.battery-side" }),
            ("cellar-end", "cellar", Later, new Vector3(-0.8f, 1.65f, 4.6f), new Vector3(0.4f, 1.1f, 9f), new[] { "min cellar.terminal-side" }),
            ("roof", "roof", Later, new Vector3(-8.5f, 1.65f, -3.6f), new Vector3(2f, 1.2f, 4f), new[] { "ren roof.bench" }),
            ("roof-edge", "roof", Later, new Vector3(1.0f, 1.65f, 6.9f), new Vector3(8f, -16f, 60f), new string[0]),
            ("roof-morning", "roof", Found, new Vector3(1.0f, 1.65f, 6.9f), new Vector3(3f, -10f, 60f), new string[0]),
            ("roof-alone", "roof", Alone, new Vector3(1.0f, 1.65f, 6.9f), new Vector3(3f, -10f, 60f), new string[0]),

            ("rec-steps", "rec-steps", Later, new Vector3(0.75f, 2.85f, -1.75f), new Vector3(0.1f, 1.0f, 1.8f), new string[0]),
            ("rec-pumps-mara", "rec-pumps", Later, new Vector3(-1.9f, 1.6f, -2.6f), new Vector3(-3.0f, 1.3f, -1.3f), new string[0]),
            ("rec-pumps", "rec-pumps", Later, new Vector3(-1.4f, 1.65f, -1.7f), new Vector3(-2.2f, 1.2f, 2.4f), new string[0]),
            ("rec-bedroom", "rec-bedroom", Later, new Vector3(0.1f, 1.65f, -1.0f), new Vector3(-0.4f, 0.8f, 2f), new string[0]),
            ("rec-studio", "rec-studio", Later, new Vector3(0.1f, 1.65f, -1.2f), new Vector3(0f, 1.0f, 1.6f), new string[0]),
            ("rec-poles", "rec-poles", Later, new Vector3(0.75f, 1.65f, -17.6f), new Vector3(0f, 1.8f, -6f), new string[0]),
            ("rec-poles-7", "rec-poles", Later, new Vector3(-0.6f, 1.65f, 6.5f), new Vector3(0f, 1.6f, 14f), new string[0]),
            ("rec-floor", "rec-floor", Later, new Vector3(-4.2f, 1.65f, 5.9f), new Vector3(2f, 1.3f, -1f), new string[0]),
            ("rec-floor-office", "rec-floor", Later, new Vector3(4.4f, 1.65f, 3.6f), new Vector3(9.4f, 1.4f, -2f), new string[0]),
            ("rec-floor-ivo", "rec-floor", Later, new Vector3(7.7f, 1.6f, -0.6f), new Vector3(9.3f, 1.3f, -1.4f), new string[0]),
            ("rec-floor-coats", "rec-floor", Later, new Vector3(-3.2f, 1.65f, -1.9f), new Vector3(-6.4f, 1.1f, -5.0f), new string[0]),
            ("rec-floor-coat", "rec-floor", Later, new Vector3(-3.6f, 1.6f, -2.6f), new Vector3(-4.8f, 1.05f, -3.7f), new string[0]),
            ("rec-floor-tess", "rec-floor", Later, new Vector3(0.9f, 1.65f, 2.7f), new Vector3(-0.6f, 1.2f, 1.5f), new string[0]),
            ("rec-heard", "rec-heard", Later, new Vector3(-1.2f, 1.65f, -3.1f), new Vector3(1.4f, 1.1f, 0.6f), new string[0]),
            ("rec-desk64", "rec-desk64", Later, new Vector3(-1.2f, 1.65f, -4.6f), new Vector3(2.2f, 1.3f, 3f), new string[0]),
            ("rec-desk91", "rec-desk91", Later, new Vector3(0.4f, 1.65f, 0.6f), new Vector3(2.8f, 1.1f, 4.4f), new string[0]),
        };

        /// <summary>Captures every view, or those whose names begin with one of COMMON_HOUSE_VIEWS, separated by commas.</summary>
        public static void Capture()
        {
            var output = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH");
            if (string.IsNullOrEmpty(output) || System.Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV") != "test")
                throw new InvalidOperationException("Use the disposable verification environment.");
            output = Path.Combine(output, "house-views");
            Directory.CreateDirectory(output);
            var only = System.Environment.GetEnvironmentVariable("COMMON_HOUSE_VIEWS");
            bool Wanted(string name) => string.IsNullOrEmpty(only) || only.Split(',').Any(name.StartsWith);
            OutpostEvidence.renderLines = RealLook.Lines;
            OutpostEvidence.settleFrames = 40;
            if (Wanted("title"))
            {
                EditorSceneManager.OpenScene(HouseSceneGenerator.TitlePath);
                OutpostEvidence.Save(Camera.main, Path.Combine(output, "title.png"));
            }
            if (!Views.Any(view => Wanted(view.Name))) return;
            EditorSceneManager.OpenScene(HouseSceneGenerator.HousePath);
            var camera = Camera.main;
            T[] All<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var places = All<HousePlace>().ToDictionary(place => place.Id);
            var spots = All<HouseSpot>().ToDictionary(spot => spot.Id);
            var residents = All<HouseResident>().ToDictionary(item => item.Id);
            var traces = All<HouseTrace>();
            AnimationClip Clip(string clip) => AssetDatabase.LoadAllAssetsAtPath(ResidentAnimation.ClipRoot + "/" + clip + ".fbx").OfType<AnimationClip>().First(item => item.name == clip);
            AnimationMode.StartAnimationMode();
            foreach (var (name, placeId, when, eye, target, people) in Views)
            {
                if (!Wanted(name)) continue;
                var place = places[placeId];
                foreach (var item in places.Values) item.gameObject.SetActive(item == place);
                var flags = when.Split(' ');
                foreach (var trace in traces) trace.Content.gameObject.SetActive(Condition.Parse(trace.Condition).Holds(flags.Contains));
                // Switching people off and on makes the renderer take their new pose; no frame passes between pictures.
                foreach (var resident in residents.Values) resident.gameObject.SetActive(false);
                AnimationMode.BeginSampling();
                foreach (var (resident, spot) in people.Select(entry => entry.Split(' ')).Select(parts => (residents[parts[0]], spots[parts[1]])))
                {
                    resident.gameObject.SetActive(true);
                    var clip = !string.IsNullOrEmpty(spot.Idle) ? spot.Idle : spot.Seated ? "sitting-idle" : new SerializedObject(resident).FindProperty("standingIdle").stringValue;
                    AnimationMode.SampleAnimationClip(resident.gameObject, Clip(clip), 1.2f);
                }
                var figures = place.GetComponentsInChildren<HouseFigure>();
                var stood = figures.ToDictionary(figure => figure, figure => (figure.transform.localPosition, figure.transform.localRotation));
                foreach (var figure in figures)
                {
                    var clip = Clip(figure.Clip);
                    AnimationMode.SampleAnimationClip(figure.gameObject, clip, clip.length * figure.Moment);
                }
                AnimationMode.EndSampling();
                foreach (var figure in figures)
                {
                    figure.transform.SetLocalPositionAndRotation(stood[figure].localPosition, stood[figure].localRotation);
                    figure.TurnHead(figure.GetComponent<Animator>());
                }
                foreach (var parts in people.Select(entry => entry.Split(' '))) residents[parts[0]].transform.SetPositionAndRotation(spots[parts[1]].transform.position, spots[parts[1]].transform.rotation);
                camera.transform.position = place.transform.position + eye;
                camera.transform.LookAt(place.transform.position + target);
                OutpostEvidence.Save(camera, Path.Combine(output, name + ".png"));
            }
            AnimationMode.StopAnimationMode();
            Debug.Log("[house] captured views to " + output);
        }
    }
}
