using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Audio;
using CommonHouse.House;
using CommonHouse.Interaction;
using CommonHouse.Player;
using CommonHouse.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CommonHouse.Tests
{
    public sealed class HouseTests
    {
        private HouseDirector director;
        private FirstPersonMovement movement;
        private InspectionController inspection;
        private string folder;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("House");
            yield return null;
            director = UnityEngine.Object.FindFirstObjectByType<HouseDirector>();
            movement = UnityEngine.Object.FindFirstObjectByType<FirstPersonMovement>();
            inspection = UnityEngine.Object.FindFirstObjectByType<InspectionController>();
            folder = Path.Combine(Path.GetTempPath(), "common-house-play-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Clean()
        {
            if (folder != null && Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void SceneHasEverythingTheSeasonNames()
        {
            var season = SeasonLibrary.Season;
            var episodes = season.Episodes.Append(season.House).ToArray();
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).Select(item => item.Id).ToArray();
            Assert.That(episodes.SelectMany(item => item.Cast).Select(item => item.Spot).Distinct().Except(spots), Is.Empty, "spots");
            Assert.That(episodes.SelectMany(item => item.Scenes).Select(item => item.Target).Distinct().Except(director.Targets.Select(item => item.Id)), Is.Empty, "targets");
            Assert.That(episodes.SelectMany(item => item.Cast).Select(item => item.Resident).Distinct().Except(director.Residents.Select(item => item.Id)), Is.Empty, "people");
            var steps = episodes.SelectMany(item => item.Scenes.SelectMany(scene => scene.Steps).Concat(item.Sources.SelectMany(source => source.Steps)));
            foreach (var sound in steps.Where(item => item.Kind == StepKind.Sound).Select(item => item.Id).Distinct()) Assert.That(SoundBank.Has(sound), Is.True, "sound " + sound);
            foreach (var image in episodes.SelectMany(item => item.Sources).Select(item => item.Image).Where(item => item != null).Distinct())
                Assert.That(Resources.LoadAll<Texture2D>("Images").Any(item => item.name == image || item.name.StartsWith(image, StringComparison.Ordinal)), Is.True, "image " + image);
        }

        // Every scene, at every place its person can be when it is open, has to be usable from floor the player can walk to.
        [Test]
        public void EverySceneCanBeReachedOnFoot()
        {
            StartWalking();
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).ToDictionary(item => item.Id);
            var start = movement.transform.position;
            var problems = new List<string>();
            foreach (var target in director.Targets)
            {
                var resident = target.GetComponent<HouseResident>();
                if (resident == null)
                {
                    if (target.gameObject.activeInHierarchy && !Reach(target, start)) problems.Add(target.Id + seen);
                    continue;
                }
                foreach (var other in director.Residents) other.PlaceAt(null);
                foreach (var spot in SeasonLibrary.Season.Episodes.SelectMany(item => item.Cast).Where(item => item.Resident == target.Id).Select(item => item.Spot).Distinct())
                {
                    resident.PlaceAt(spots[spot]);
                    resident.Tick(0f);
                    if (!Reach(target, start)) problems.Add(target.Id + " at " + spot + seen);
                }
                resident.PlaceAt(null);
            }
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void PeopleCanWalkBetweenAnyTwoOfTheirSpots()
        {
            StartWalking();
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None);
            var problems = spots.Where(item => HouseRoutes.Route(spots[0].Approach, item.Approach) == null).Select(item => item.Id).ToArray();
            Assert.That(problems, Is.Empty, "no route from " + spots[0].Id);
        }

        [Test]
        public void SomeoneSentToASeatGetsUpWalksAndSitsDown()
        {
            StartWalking();
            var spots = UnityEngine.Object.FindObjectsByType<HouseSpot>(FindObjectsSortMode.None).ToDictionary(item => item.Id);
            var resident = director.Residents.Single(item => item.Id == "min");
            resident.PlaceAt(spots["radio-seat"]);
            resident.WalkTo(spots["kitchen-chair-a"]);
            var seen = new HashSet<HouseResident.Stance>();
            for (var i = 0; i < 60 * 60 && (i == 0 || !resident.Settled); i++)
            {
                var before = resident.transform.position;
                resident.Tick(1f / 60f);
                seen.Add(resident.State);
                // Getting up takes one short step; nobody may jump across the room.
                Assert.That(Vector3.Distance(before, resident.transform.position), Is.LessThan(0.5f));
            }
            Assert.That(seen, Is.SupersetOf(new[] { HouseResident.Stance.StandingUp, HouseResident.Stance.Walking, HouseResident.Stance.SittingDown, HouseResident.Stance.Seated }));
            Assert.That(Vector3.Distance(resident.transform.position, spots["kitchen-chair-a"].transform.position), Is.LessThan(0.01f));
        }

        [Test]
        public void KnockingWithYourNoseToTheDoorTakesAStepBack()
        {
            StartWalking();
            var door = director.Targets.Single(item => item.Id == director.State.Goals().First().Target);
            var outside = movement.transform.position;
            var near = Vector3.MoveTowards(new Vector3(door.Centre.x, outside.y, door.Centre.z), outside, 0.5f);
            movement.Place(near, 0f);
            Assert.That(director.Interact(door.Id), Is.True);
            for (var i = 0; i < 90; i++) director.Tick(default, 1f / 60f);
            var gap = movement.transform.position - door.Centre;
            gap.y = 0f;
            Assert.That(gap.magnitude, Is.EqualTo(1.5f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator SeasonPlaysThroughWithKeysAlone()
        {
            var store = new SeasonSaveStore(SeasonLibrary.Season, folder);
            director.Begin(new SeasonState(SeasonLibrary.Season), store);
            yield return PlayUntil(() => director.Mode == HouseMode.Ending);
            Assert.That(director.State.Finished, Is.True);
            Assert.That(director.SaveProblem, Is.Null);
            Assert.That(store.Load(out _).Write(), Is.EqualTo(director.State.Write()));
            for (var episode = 0; episode < SeasonLibrary.Season.Episodes.Count; episode++) Assert.That(store.HasEpisodeStart(episode), Is.True, "start of episode " + episode);
        }

        [UnityTest]
        public IEnumerator EscapeFromAConfirmationSendsNothing()
        {
            director.Begin(new SeasonState(SeasonLibrary.Season));
            yield return PlayUntil(() => director.Mode == HouseMode.Scene && director.Run.Current.Kind == StepKind.Outcome);
            var before = director.State.Write();
            director.CloseFromModalInput();
            Assert.That(director.State.Write(), Is.EqualTo(before));
            Assert.That(director.State.ChosenOutcomes, Is.Empty);
        }

        private IEnumerator PlayUntil(Func<bool> done)
        {
            var random = new System.Random(11);
            for (var ticks = 0; !done(); ticks++)
            {
                Assert.That(ticks, Is.LessThan(60000), "Stuck in " + director.State.Episode.Title + ", " + director.Mode);
                switch (director.Mode)
                {
                    case HouseMode.Exploring:
                        // The key that ended one scene cannot start the next in the same frame.
                        if (!director.Interact(director.State.Goals().First().Target)) yield return null;
                        break;
                    case HouseMode.Scene when director.Run.Current.Kind == StepKind.Choice:
                        director.Tick(new HouseInput { Number = 1 + random.Next(director.Run.Options.Count) }, 0.5f);
                        break;
                    case HouseMode.Scene when director.Run.Current.Kind == StepKind.Compare && director.Run.Question != null && director.Run.Answer == null:
                        director.Tick(new HouseInput { Number = 1 + random.Next(director.Run.Question.Statements.Count) }, 0.5f);
                        break;
                    default:
                        director.Tick(new HouseInput { Accept = true }, 0.5f);
                        break;
                }
            }
        }

        private void StartWalking()
        {
            director.Begin(new SeasonState(SeasonLibrary.Season));
            director.Tick(default, 1f);
            director.Tick(new HouseInput { Accept = true }, 0f);
            Assert.That(director.Mode, Is.EqualTo(HouseMode.Exploring));
        }

        private string seen;

        private bool Reach(HouseTarget target, Vector3 start)
        {
            seen = ", no floor near it";
            Physics.SyncTransforms();
            var body = target.GetComponentInChildren<Collider>();
            var middle = body.bounds.center;
            foreach (var distance in new[] { 1.0f, 1.4f, 1.8f, 2.2f })
                for (var turn = 0; turn < 16; turn++)
                {
                    var around = Quaternion.Euler(0f, turn * 22.5f, 0f) * Vector3.forward * distance;
                    if (!HouseRoutes.Nearest(new Vector3(middle.x, 0f, middle.z) + around, out var stand) || HouseRoutes.Route(start, stand) == null) continue;
                    movement.Place(stand + Vector3.up * 0.05f, 0f);
                    // A player aims at a face as readily as at a chest.
                    foreach (var point in new[] { middle, new Vector3(middle.x, body.bounds.max.y - 0.15f, middle.z) })
                    {
                        for (var i = 0; i < 40; i++) movement.TurnToward(point, 90f);
                        Physics.SyncTransforms();
                        inspection.RefreshFocus();
                        if (inspection.CurrentWorldFocus == target) return true;
                        var view = director.View.transform;
                        seen = (Physics.Raycast(view.position, view.forward, out var hit, 5f) ? ", behind " + hit.collider.transform.parent.name + " at " + hit.point : ", out of range") + " from " + view.position + seen;
                    }
                }
            return false;
        }
    }
}
