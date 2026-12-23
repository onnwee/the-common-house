using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using CommonHouse.Player;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>
    /// Plays the whole game in a built player for verification: walks to each goal, through the doors on
    /// the way, aims at it, uses it, and answers. It runs only in the test environment with its exact command flag.
    /// </summary>
    public sealed class HouseSmoke : MonoBehaviour
    {
        private const string Argument = "--common-house-smoke=season";
        private const float SecondsAllowed = 2400f;
        private readonly HashSet<string> captured = new HashSet<string>();
        private readonly List<string> problems = new List<string>();
        // Another number gives other answers, and perhaps another ending.
        private readonly System.Random random = new System.Random(int.TryParse(Environment.GetEnvironmentVariable("COMMON_HOUSE_SMOKE_SEED"), out var seed) ? seed : 7);
        private string output;
        private HouseDirector house;
        private float started;
        private int scenes, frames;

        public static bool Requested { get; } = string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal)
            && Environment.GetCommandLineArgs().Contains(Argument);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartWhenRequested()
        {
            if (!Requested) return;
            var owner = new GameObject("Season smoke");
            DontDestroyOnLoad(owner);
            owner.AddComponent<HouseSmoke>();
        }

        private IEnumerator Start()
        {
            output = Path.Combine(Environment.GetEnvironmentVariable("COMMON_HOUSE_TEST_DATA_PATH") ?? string.Empty, "smoke");
            Directory.CreateDirectory(output);
            Application.runInBackground = true;
            Application.logMessageReceived += (text, trace, type) =>
            {
                if (type != LogType.Exception && type != LogType.Assert) return;
                problems.Add(text);
                // An error may have stopped this run itself, so it cannot be left to end the run.
                Finish();
            };
            // Large text is where panels overflow, so a run can ask for it.
            if (float.TryParse(Environment.GetEnvironmentVariable("COMMON_HOUSE_SMOKE_TEXT_SCALE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var scale)) GameSettings.TextScale = scale;
            yield return Capture("title", 2.5f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("House");
            yield return null;
            yield return null;
            var director = house = FindFirstObjectByType<HouseDirector>();
            var store = new SeasonSaveStore(SeasonLibrary.Season, Path.Combine(output, "season"));
            director.Begin(new SeasonState(SeasonLibrary.Season), store);
            started = Time.realtimeSinceStartup;
            frames = Time.frameCount;
            while (!director.State.Finished || director.Mode == HouseMode.Scene)
            {
                if (Time.realtimeSinceStartup - started > SecondsAllowed) { problems.Add("Ran out of time in " + director.State.Episode.Heading); break; }
                yield return Step(director);
                if (problems.Count > 0) break;
            }
            if (problems.Count == 0)
            {
                yield return Capture("ending", 14f);
                var saved = store.Load(out var fromBackup);
                if (fromBackup || !saved.Finished || saved.Write() != director.State.Write()) problems.Add("The save does not match the finished season.");
            }
            Finish();
        }

        private void Finish()
        {
            var seconds = Time.realtimeSinceStartup - started;
            File.WriteAllText(Path.Combine(output, "season-result.txt"),
                "status " + (problems.Count == 0 ? "passed" : "failed") + "\nscenes " + scenes + "\nseconds " + seconds.ToString("F0") + "\nframes-per-second " + ((Time.frameCount - frames) / Mathf.Max(1f, seconds)).ToString("F0")
                + "\noutcomes " + string.Join(" ", house == null ? Array.Empty<string>() : house.State.ChosenOutcomes.Select(item => item.Id)) + "\n" + string.Concat(problems.Select(item => "problem " + item + "\n")));
            Application.Quit(problems.Count == 0 ? 0 : 1);
        }

        private IEnumerator Step(HouseDirector director)
        {
            switch (director.Mode)
            {
                case HouseMode.Card:
                    yield return Capture("card-" + director.State.EpisodeNumber, 2f);
                    director.Tick(new HouseInput { Accept = true }, 0f);
                    yield return new WaitForSeconds(0.6f);
                    yield break;
                case HouseMode.Exploring:
                    var goals = director.State.Goals();
                    if (director.State.EpisodeNumber == 4 && !captured.Contains("paused")) yield return Tour(director);
                    if (goals.Count == 0) { problems.Add("Nothing to do in " + director.State.Episode.Heading); yield break; }
                    yield return Use(director, goals[goals.Count > 1 && random.Next(2) == 0 ? 1 : 0]);
                    yield break;
                case HouseMode.Picking:
                    director.Tick(new HouseInput { Number = 1 }, 0f);
                    yield break;
                case HouseMode.Scene:
                    yield return Play(director);
                    yield break;
                default:
                    yield return null;
                    yield break;
            }
        }

        /// <summary>Opens what a player opens for themselves: the marker, the notebook, and the pause menu.</summary>
        private IEnumerator Tour(HouseDirector director)
        {
            director.Tick(new HouseInput { Where = true }, 0f);
            yield return Capture("where", 0.5f);
            director.Tick(new HouseInput { Notebook = true }, 0f);
            for (var section = 0; section < HouseNotebook.Sections.Length; section++)
            {
                director.Notebook.Show(section);
                yield return Capture("notebook-" + section, 0.3f);
            }
            director.CloseFromModalInput();
            yield return null;
            director.Interact("receiver");
            yield return null;
            director.SetFrequency(95f);
            yield return Capture("dial-hiss", 0.6f);
            director.SetFrequency(94.2f);
            yield return Capture("dial-station", 0.6f);
            director.CloseFromModalInput();
            yield return null;
            var movement = FindFirstObjectByType<FirstPersonMovement>();
            movement.SetMenuOpen(true);
            yield return Capture("paused", 0.4f);
            movement.SetMenuOpen(false);
            yield return null;
        }

        private IEnumerator Use(HouseDirector director, Scene goal)
        {
            var target = director.WayTo(goal.Target);
            if (target == null) { problems.Add("There is no way to " + goal.Target + " for " + goal.Id); yield break; }
            var there = target.Id == goal.Target;
            var movement = FindFirstObjectByType<FirstPersonMovement>();
            var inspection = FindFirstObjectByType<InspectionController>();
            // People may still be on their way there.
            var resident = target.GetComponent<HouseResident>();
            for (var waited = 0f; resident != null && !resident.Settled && waited < 25f; waited += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.2f);
            var bounds = target.GetComponentInChildren<Collider>().bounds;
            var point = bounds.center;
            var top = new Vector3(point.x, bounds.max.y - 0.15f, point.z);
            // The nearest side first: the front door is closed at the start and routes do not know that.
            var here = movement.transform.position;
            foreach (var distance in new[] { 1.3f, 1.7f, 2.1f })
                foreach (var around in Enumerable.Range(0, 12).Select(turn => Quaternion.Euler(0f, turn * 30f, 0f) * (target.transform.forward * distance)).OrderBy(item => (point + item - here).sqrMagnitude).ToArray())
                {
                    // The floor under the spot in front of it; the staircase has five.
                    if (!Physics.Raycast(point + around + Vector3.up * 0.2f, Vector3.down, out var floor, 4f)
                        || !HouseRoutes.Nearest(floor.point, out var stand) || HouseRoutes.Route(here, stand) == null) continue;
                    movement.Place(stand + Vector3.up * 0.05f, 0f);
                    // A player aims at a face, or over somebody's shoulder, as readily as at the middle.
                    foreach (var aim in new[] { point, top })
                    {
                        for (var i = 0; i < 40; i++) movement.TurnToward(aim, 90f);
                        Physics.SyncTransforms();
                        inspection.RefreshFocus();
                        if (inspection.CurrentWorldFocus == target) break;
                    }
                    if (inspection.CurrentWorldFocus != target) continue;
                    if (there) yield return Capture("find-" + goal.Id, 0.25f);
                    else yield return Capture("door-" + target.Id, 0.25f);
                    inspection.RefreshFocus();
                    if (!inspection.TryActivateFocused()) { yield return null; continue; }
                    if (there) scenes++;
                    yield break;
                }
            problems.Add("Could not reach " + goal.Target + " for " + goal.Id);
        }

        private IEnumerator Play(HouseDirector director)
        {
            var run = director.Run;
            var step = run.Current;
            var kind = step.Kind;
            if (kind == StepKind.Beat || kind == StepKind.Stage || kind == StepKind.Go) { yield return null; yield break; }
            if (director.SpeakerIsMissing) problems.Add(step.Speaker + " is not there to speak in " + run.Scene.Id);
            // One picture of each kind of moment in each episode.
            var name = "e" + director.State.EpisodeNumber + "-" + kind.ToString().ToLowerInvariant();
            var wanted = !captured.Contains(name);
            if (wanted) yield return Capture(name, kind == StepKind.Line ? 1.6f : 0.8f);
            switch (kind)
            {
                case StepKind.Ring: director.Answer(); break;
                case StepKind.Connect:
                    // The first caller is put through to the wrong line once, to see what happens.
                    var right = step.Options.FirstOrDefault(option => option.Right && option.Lines.Count > 0);
                    var line = right == null || captured.Add("wrong number") ? step.Line % Switchboard.LineCount + 1 : right.Lines[0];
                    director.Point(line);
                    if (wanted) yield return Capture(name + "-chosen", 0.3f);
                    director.Plug(line);
                    break;
                case StepKind.Listen: director.Hold(random.Next(2) == 0); break;
                case StepKind.Choice: director.Choose(random.Next(run.Options.Count)); break;
                case StepKind.Source when run.SourceStep == null:
                    if (wanted || !captured.Contains(name + "-read")) yield return Capture(name + "-read", 0.4f);
                    director.Keep();
                    break;
                case StepKind.Compare when run.Question != null && run.Answer == null:
                    director.Suggest(Enumerable.Range(0, run.Question.Statements.Count).First(i => run.Question.Statements[i].Supported));
                    break;
                case StepKind.Outcome:
                    yield return Capture("outcome-" + run.Outcome.Id, 0.5f);
                    if (random.Next(2) == 0) director.Confirm(); else director.Leave();
                    break;
                default: director.Continue(); break;
            }
            yield return null;
        }

        private IEnumerator Capture(string name, float after)
        {
            yield return new WaitForSeconds(after);
            if (!captured.Add(name)) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
            yield return null;
        }
    }
}
