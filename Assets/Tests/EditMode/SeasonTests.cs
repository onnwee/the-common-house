using System;
using System.IO;
using System.Linq;
using CommonHouse.House;
using CommonHouse.Story;
using NUnit.Framework;

namespace CommonHouse.Tests
{
    public sealed class SeasonTests
    {
        private static Season Season => SeasonLibrary.Season;
        private string folder;

        [SetUp]
        public void MakeFolder() => folder = Path.Combine(Path.GetTempPath(), "common-house-season-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void StoryHasAnArrivalTwelveNightsAndAMorning()
        {
            Assert.That(Season.Episodes.Select(item => item.Code), Is.EqualTo(new[] { "IN", "MD", "NR", "SW", "RR", "PA", "SB", "LS", "HC", "DR", "ND", "TM", "CC", "MO" }));
            foreach (var episode in Season.Episodes.Skip(1).Take(12)) Assert.That(episode.Outcomes, Has.Count.GreaterThanOrEqualTo(2), episode.Title);
            Assert.That(Season.Episodes.Single(item => item.Code == "CC").Outcomes, Has.Count.EqualTo(3), "The story has three endings.");
        }

        [Test]
        public void EveryOutcomeSaysWhoReceivesWhatAndWhetherItLeavesTheHouse()
        {
            foreach (var outcome in Season.Episodes.SelectMany(item => item.Outcomes))
                foreach (var text in new[] { outcome.Act, outcome.To, outcome.Sends, outcome.Outside }) Assert.That(text, Is.Not.Null.And.Not.Empty, outcome.Id);
        }

        // Random orders, unfinished conversations, cancelled confirmations, and wrong comparisons all have to end well.
        [Test]
        public void SeasonCanBeFinishedInAnyOrder([Range(0, 39)] int seed)
        {
            var state = new SeasonState(Season);
            Play(state, new Random(seed), () => state.Finished);
            Assert.That(state.ChosenOutcomes.Count(), Is.EqualTo(Season.Episodes.Count(item => item.Outcomes.Count > 0)));
        }

        [Test]
        public void ReadingARecordDoesNotKeepIt()
        {
            var (state, run) = At(StepKind.Source, 3);
            var source = run.Source;
            while (run.SourceStep != null) run.Advance();
            run.Leave();
            Assert.That(state.Has(source.Id), Is.False);
            Assert.That(run.Ending, Is.EqualTo(SceneEnding.LeftOpen));
        }

        [Test]
        public void ARecordCannotBeKeptBeforeAllOfItWasPresented()
        {
            var (_, run) = At(StepKind.Source, 3);
            Assert.Throws<InvalidOperationException>(run.KeepSource);
        }

        [Test]
        public void AnUnsupportedStatementGetsAnAnswerAndTheQuestionStays()
        {
            var (state, run) = At(StepKind.Compare, 5);
            var comparison = run.Comparison;
            var question = run.Question;
            run.Suggest(Enumerable.Range(0, question.Statements.Count).First(i => !question.Statements[i].Supported));
            Assert.That(run.Answer.Response, Is.Not.Empty);
            run.Advance();
            Assert.That(run.Question, Is.SameAs(question));
            Assert.That(state.Has(comparison.Id), Is.False);
        }

        [Test]
        public void CancellingOrLeavingAConfirmationSendsNothing()
        {
            var (state, run) = At(StepKind.Outcome, 8);
            var before = state.Write();
            run.Cancel();
            Assert.That(state.Write(), Is.EqualTo(before));
            run.Leave();
            Assert.That(state.Write(), Is.EqualTo(before));
        }

        [Test]
        public void ConfirmedOutcomeSurvivesLeavingTheRestOfTheConversation()
        {
            var (state, run) = At(StepKind.Outcome, 8);
            var outcome = run.Outcome;
            run.Confirm();
            run.Leave();
            Assert.That(state.ChosenOutcomes, Does.Contain(outcome));
            Assert.That(state.Has(run.Scene.Id), Is.True);
        }

        [Test]
        public void ACallerPutThroughToTheWrongLineIsStillWaiting()
        {
            var (state, run) = At(StepKind.Connect, 6);
            var call = run.Current;
            var right = call.Options.Where(item => item.Right).SelectMany(item => item.Lines).ToArray();
            var answered = call.Options.SelectMany(item => item.Lines).ToArray();
            var wrong = Enumerable.Range(1, Switchboard.LineCount).First(line => line != call.Line && !answered.Contains(line));
            Assume.That(call.Options.Any(item => item.Lines.Count == 0 && !item.Right), Is.False, "This call has its own answer for every other line.");
            Assert.That(run.Plug(wrong), Is.False);
            Assert.That(run.Current.Text, Is.Not.Empty, "Whoever is on that line says something.");
            run.Advance();
            Assert.That(run.Current.Kind, Is.EqualTo(StepKind.Connect));
            Assert.That(state.Board.Cords, Is.Empty, "The cord is pulled out again.");
            Assert.That(run.Plug(right[0]), Is.True);
            Assert.That(state.Board.Cords, Is.EqualTo(new[] { (call.Line, right[0]) }));
        }

        [Test]
        public void StayingOnACallIsRememberedAndLettingGoIsNot()
        {
            var (state, run) = At(StepKind.Listen, 6);
            var call = run.Current.Id;
            run.Listen(false);
            Assert.That(state.Has(call), Is.False);
            (state, run) = At(StepKind.Listen, 6);
            run.Listen(true);
            Assert.That(state.Has(call), Is.True);
        }

        [Test]
        public void WalkingOutOnACallLeavesTheBoardAsItWas()
        {
            var (state, run) = At(StepKind.Connect, 6);
            var line = run.Current.Line;
            Assert.That(state.Board[line], Is.Not.EqualTo(LampState.Off));
            run.Leave();
            Assert.That(state.Board[line], Is.EqualTo(LampState.Off));
        }

        // A scene that starts with somebody in another room goes black first, so that they can be brought here.
        [Test]
        public void ChangingTheStageFirstSkipsNothing()
        {
            var state = new SeasonState(Season);
            foreach (var scene in Season.Episodes.SelectMany(item => item.Scenes))
            {
                var run = new SceneRun(state, scene);
                var (first, speakers) = (run.Current, run.SpeakersAhead().ToArray());
                if (run.IsOver) continue;
                run.StageFirst();
                Assert.That(run.Current.Kind, Is.EqualTo(StepKind.Stage), scene.Id);
                if (first.Kind != StepKind.Stage && first.Kind != StepKind.Go) Assert.That(run.SpeakersAhead(), Is.EqualTo(speakers), scene.Id);
                run.Advance();
                Assert.That(run.Current, Is.SameAs(first), scene.Id);
                run.Leave();
            }
        }

        [Test]
        public void SomebodyHeardFromAnotherRoomIsNotFetched()
        {
            var state = new SeasonState(Season);
            var scene = Season.Episodes.SelectMany(item => item.Scenes).Single(item => item.Id == "HC-S05");
            Assert.That(scene.Steps.Any(step => step.Speaker == "Ivo" && step.Via != null), Is.True);
            Assert.That(new SceneRun(state, scene).SpeakersAhead(), Is.Empty);
        }

        [Test]
        public void ALineWithACountInItIsWrittenOutForThisPlayer()
        {
            var state = new SeasonState(Season);
            Assert.That(state.Fill("You stayed on {HEARD:call}."), Is.EqualTo("You stayed on no calls."));
            foreach (var listen in Season.Episodes.SelectMany(item => item.Scenes).SelectMany(item => item.Steps).Where(item => item.Kind == StepKind.Listen).Take(1)) state.Record(listen.Id);
            Assert.That(state.Fill("You stayed on {HEARD:call}."), Is.EqualTo("You stayed on one call."));
        }

        [TestCase("CC-O01")]
        [TestCase("CC-O02")]
        [TestCase("CC-O03")]
        public void EveryEndingCanBeReached(string ending)
        {
            var reached = Enumerable.Range(0, 60).Any(seed =>
            {
                var state = new SeasonState(Season);
                Play(state, new Random(seed), () => state.Finished);
                return state.Has(ending);
            });
            Assert.That(reached, Is.True);
        }

        [Test]
        public void SaveComesBackTheSame()
        {
            var state = Part();
            var store = new SeasonSaveStore(Season, folder);
            store.Save(state);
            Assert.That(store.Load(out var fromBackup).Write(), Is.EqualTo(state.Write()));
            Assert.That(fromBackup, Is.False);
        }

        [Test]
        public void DamagedSaveFallsBackToTheOneBefore()
        {
            var state = Part();
            var store = new SeasonSaveStore(Season, folder);
            store.Save(state);
            store.Save(state);
            File.WriteAllText(store.SavePath, state.Write().Substring(0, 60));
            Assert.That(store.Load(out var fromBackup).Write(), Is.EqualTo(state.Write()));
            Assert.That(fromBackup, Is.True);
            // Saving again must not copy the damaged file over the good backup.
            store.Save(state);
            Assert.That(File.ReadAllText(store.BackupPath), Is.EqualTo(state.Write()));
        }

        [TestCase("common-house-season 1\nepisode 0\nfinished no\nend\n")]
        [TestCase("common-house-season 9\nepisode 0\nfinished no\nend\n")]
        [TestCase("common-house-season 2\nepisode 0\nfinished no\n")]
        [TestCase("common-house-season 2\nepisode 40\nfinished no\nend\n")]
        [TestCase("common-house-season 2\nepisode 2\nfinished no\nend\n")]
        [TestCase("common-house-season 2\nepisode 0\nfinished no\nfact MD-O01\nfact MD-DONE\nend\n")]
        [TestCase("common-house-season 2\nepisode 0\nfinished no\nfact made-up\nend\n")]
        [TestCase("common-house-season 2\nepisode 1\nfinished no\nfact IN-DONE\nfact MD-O01\nfact MD-O02\nfact MD-DONE\nend\n")]
        public void ImpossibleSaveIsRefused(string text) => Assert.Throws<InvalidOperationException>(() => SeasonState.Read(Season, text));

        [Test]
        public void StartingAgainSetsTheOldSeasonAside()
        {
            var store = new SeasonSaveStore(Season, folder);
            var state = Part();
            store.SaveEpisodeStart(state);
            store.Save(state);
            Assert.That(store.HasEpisodeStart(state.EpisodeNumber), Is.True);
            Assert.That(store.LoadEpisodeStart(state.EpisodeNumber).Write(), Is.EqualTo(state.Write()));
            store.SetAside();
            Assert.That(store.Exists, Is.False);
            Assert.That(store.HasEpisodeStart(state.EpisodeNumber), Is.False);
            Assert.That(File.ReadAllText(store.SavePath + ".previous"), Is.EqualTo(state.Write()));
        }

        [TestCase("scene XX-S01 at ren \"Talk\"\n  -> nowhere\n", "nowhere")]
        [TestCase("scene XX-S01 at ren \"Talk\"\n  ring 21\n", "lamp")]
        [TestCase("scene XX-S01 at ren \"Talk\"\n  source XX-T01\n", "XX-T01")]
        [TestCase("nonsense\n", "nonsense")]
        public void ContentMistakesNameTheProblem(string block, string expected)
        {
            var error = Assert.Catch(() =>
            {
                var episode = EpisodeParser.Parse("test", "episode XX 0 Test\n  card: Test.\n\n" + block);
                new Season(new[] { episode }, EpisodeParser.Parse("house", "episode HOUSE 0 House\n  card: House.\n"));
            });
            Assert.That(error.Message, Does.Contain(expected));
        }

        /// <summary>A state part way through the season, with an outcome behind it.</summary>
        private static SeasonState Part()
        {
            var state = new SeasonState(Season);
            Play(state, new Random(4), () => state.EpisodeNumber == 3);
            return state;
        }

        /// <summary>The first scene that reaches a step of this kind, played up to it.</summary>
        private static (SeasonState, SceneRun) At(StepKind kind, int seed)
        {
            var state = new SeasonState(Season);
            var run = Play(state, new Random(seed), () => state.Finished, kind);
            Assert.That(run, Is.Not.Null, "The season never reached " + kind);
            return (state, run);
        }

        private static SceneRun Play(SeasonState state, Random random, Func<bool> until, StepKind? stopAt = null)
        {
            for (var scenes = 0; !until(); scenes++)
            {
                Assert.That(scenes, Is.LessThan(3000), "Stuck in " + state.Episode.Title);
                var goals = state.Goals();
                Assert.That(goals, Is.Not.Empty, "Nothing to do in " + state.Episode.Title);
                var scene = goals[random.Next(goals.Count)];
                scene = OnTheWay(state, scene);
                Assert.That(state.ScenesAt(scene.Target), Does.Contain(scene), scene.Id);
                var run = new SceneRun(state, scene);
                for (var steps = 0; !run.IsOver; steps++)
                {
                    Assert.That(steps, Is.LessThan(2000), "Endless conversation in " + scene.Id);
                    if (run.Current.Kind == stopAt) return run;
                    if (random.Next(60) == 0) { run.Leave(); break; }
                    switch (run.Current.Kind)
                    {
                        case StepKind.Choice: run.Choose(random.Next(run.Options.Count)); break;
                        case StepKind.Source when run.SourceStep == null: run.KeepSource(); break;
                        case StepKind.Compare when run.Question != null && run.Answer == null: run.Suggest(random.Next(run.Question.Statements.Count)); break;
                        case StepKind.Outcome when random.Next(3) == 0: run.Cancel(); break;
                        case StepKind.Outcome: run.Confirm(); break;
                        case StepKind.Connect: run.Plug(Line(run.Current, random)); break;
                        case StepKind.Listen: run.Listen(random.Next(2) == 0); break;
                        default: run.Advance(); break;
                    }
                }
            }
            return null;
        }

        /// <summary>The scene itself when it is in this place, or what happens at the next door on the way there.</summary>
        private static Scene OnTheWay(SeasonState state, Scene scene)
        {
            var place = state.PlaceOf(scene.Target);
            if (place == state.Place) return scene;
            var door = state.WayTo(place);
            Assert.That(door, Is.Not.Null, scene.Id + " is in " + place + ", and no open door leads there from " + state.Place);
            return state.ScenesAt(door).First();
        }

        private static int Line(Step call, Random random)
        {
            var right = call.Options.Where(item => item.Right).SelectMany(item => item.Lines).ToArray();
            var line = random.Next(3) == 0 ? 1 + random.Next(Switchboard.LineCount) : right[random.Next(right.Length)];
            return line == call.Line ? right[0] : line;
        }
    }
}
