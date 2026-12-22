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
        public void SeasonHasAnArrivalEightEpisodesAndAFinale()
        {
            Assert.That(Season.Episodes.Select(item => item.Code), Is.EqualTo(new[] { "IN", "MD", "SW", "RR", "PA", "SB", "LS", "HC", "DR", "CC" }));
            foreach (var episode in Season.Episodes.Skip(1)) Assert.That(episode.Outcomes, Has.Count.GreaterThanOrEqualTo(2), episode.Title);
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

        [TestCase("common-house-season 9\nepisode 0\nfinished no\nend\n")]
        [TestCase("common-house-season 1\nepisode 0\nfinished no\n")]
        [TestCase("common-house-season 1\nepisode 40\nfinished no\nend\n")]
        [TestCase("common-house-season 1\nepisode 2\nfinished no\nend\n")]
        [TestCase("common-house-season 1\nepisode 0\nfinished no\nfact MD-O01\nfact MD-DONE\nend\n")]
        [TestCase("common-house-season 1\nepisode 0\nfinished no\nfact made-up\nend\n")]
        [TestCase("common-house-season 1\nepisode 1\nfinished no\nfact IN-DONE\nfact MD-O01\nfact MD-O02\nfact MD-DONE\nend\n")]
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
                        default: run.Advance(); break;
                    }
                }
            }
            return null;
        }
    }
}
