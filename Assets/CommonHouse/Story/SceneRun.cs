using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    public enum SceneEnding
    {
        Running, Done, LeftOpen, NextEpisode, SeasonFinished,
        /// <summary>The player sits down at the radio and turns the dial.</summary>
        Dial,
    }

    /// <summary>
    /// Plays one scene step by step. It owns no timing or presentation. A record is kept, a comparison
    /// settled and an outcome confirmed only by the player's explicit action. Notes, and what the scene
    /// itself sets, are recorded as they come.
    /// </summary>
    public sealed class SceneRun
    {
        private readonly SeasonState state;
        private readonly HashSet<Option> asked = new HashSet<Option>();
        private readonly List<Step> heard = new List<Step>();
        private int index;
        private int sourceIndex;
        private int questionIndex;
        private int wrongNumbers;
        private Step aside;
        private Step waiting;
        private bool inAside;
        private readonly Action putBoardBack;
        private static readonly Step Nobody = new Step { Kind = StepKind.Narration, Text = "It rings, and goes on ringing. Nobody comes." };

        public Scene Scene { get; private set; }
        public Step Current { get; private set; }
        public SceneEnding Ending { get; private set; }
        public bool IsOver => Ending != SceneEnding.Running;
        /// <summary>Everything said so far, for the conversation log.</summary>
        public IReadOnlyList<Step> Heard => heard;
        public IReadOnlyList<Option> Options { get; private set; } = Array.Empty<Option>();

        public Source Source { get; private set; }
        /// <summary>The record's current line, or null once all of it has been presented.</summary>
        public Step SourceStep => Source != null && sourceIndex < Source.Steps.Count ? Source.Steps[sourceIndex] : null;
        public int SourceStepsShown => Source == null ? 0 : Math.Min(sourceIndex + 1, Source.Steps.Count);

        public Comparison Comparison { get; private set; }
        public Question Question => Comparison != null && questionIndex < Comparison.Questions.Count ? Comparison.Questions[questionIndex] : null;
        public Statement Answer { get; private set; }

        public Outcome Outcome { get; private set; }

        public SceneRun(SeasonState state, Scene scene)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            Scene = scene ?? throw new ArgumentNullException(nameof(scene));
            putBoardBack = state.Board.Remember();
            Settle();
        }

        /// <summary>Continues past a line, narration, sound, beat, note or stage change, or through a record or comparison.</summary>
        public void Advance()
        {
            if (IsOver) throw new InvalidOperationException("The scene is over.");
            switch (Current.Kind)
            {
                case StepKind.Source:
                    if (SourceStep != null) { heard.Add(SourceStep); sourceIndex++; }
                    return;
                case StepKind.Compare:
                    if (Question == null) { state.Record(Comparison.Id); Next(); }
                    else if (Answer != null)
                    {
                        if (Answer.Supported) questionIndex++;
                        Answer = null;
                    }
                    return;
                case StepKind.Choice:
                case StepKind.Outcome:
                case StepKind.Connect:
                case StepKind.Listen:
                    throw new InvalidOperationException("This step needs a decision.");
                case StepKind.Go:
                    state.MoveTo(Current.Id);
                    Next();
                    return;
                case StepKind.Ring:
                    state.Board.Set(Current.Line, LampState.On);
                    Next();
                    return;
                default:
                    if (waiting != null) { Current = waiting; waiting = null; return; }
                    Next();
                    return;
            }
        }

        /// <summary>Puts a change of stage before what the scene has reached.</summary>
        public void StageFirst()
        {
            waiting = Current;
            Current = new Step { Kind = StepKind.Stage };
        }

        /// <summary>Everybody who may speak here in person before the stage changes again.</summary>
        public IEnumerable<string> SpeakersAhead()
        {
            if (IsOver) return Enumerable.Empty<string>();
            var changing = waiting == null && (Current.Kind == StepKind.Stage || Current.Kind == StepKind.Go);
            return Scene.Steps.Skip(index + (changing ? 1 : 0)).TakeWhile(step => step.Kind != StepKind.Stage && step.Kind != StepKind.Go)
                .Where(step => step.Kind == StepKind.Line && step.Via == null).Select(step => step.Speaker).Distinct();
        }

        public void Choose(int option)
        {
            Expect(StepKind.Choice);
            var chosen = Options[option];
            asked.Add(chosen);
            heard.Add(new Step { Kind = StepKind.Line, Speaker = "You", Id = chosen.Id, Text = chosen.Text });
            index = chosen.JumpTo;
            Settle();
        }

        /// <summary>Plugs the waiting caller through. False when that is not who they wanted.</summary>
        public bool Plug(int line)
        {
            Expect(StepKind.Connect);
            if (line == Current.Line) throw new InvalidOperationException("The caller is already on that line.");
            var answer = Current.Options.FirstOrDefault(option => option.Lines.Contains(line)) ?? Current.Options.FirstOrDefault(option => option.Lines.Count == 0 && !option.Right);
            state.Board.Plug(Current.Line, line);
            if (answer == null)
            {
                // Whoever is on that line says so, and the caller waits at the board.
                var wrong = state.LineCards().FirstOrDefault(card => card.Number == line)?.Wrong;
                aside = wrong == null || wrong.Count == 0 ? Nobody : wrong[wrongNumbers++ % wrong.Count];
                Settle();
                return false;
            }
            index = answer.JumpTo;
            Settle();
            return answer.Right;
        }

        /// <summary>The call is through. Staying on it is remembered; letting go of the key is not.</summary>
        public void Listen(bool stay)
        {
            Expect(StepKind.Listen);
            if (stay) { state.Record(Current.Id); index++; }
            else index = Current.JumpTo;
            Settle();
        }

        public void KeepSource()
        {
            Expect(StepKind.Source);
            if (SourceStep != null) throw new InvalidOperationException("Read the whole record before keeping it.");
            state.Record(Source.Id);
            Next();
        }

        public void ReplaySource() { Expect(StepKind.Source); sourceIndex = 0; }

        public void Suggest(int statement)
        {
            Expect(StepKind.Compare);
            if (Question == null || Answer != null) throw new InvalidOperationException("Read the response first.");
            Answer = Question.Statements[statement];
        }

        public void Confirm()
        {
            Expect(StepKind.Outcome);
            state.Commit(Outcome);
            // The act has happened, whatever the player does with the rest of the conversation.
            state.Record(Scene.Id);
            Next();
        }

        public void Cancel()
        {
            Expect(StepKind.Outcome);
            index = Current.JumpTo;
            Settle();
        }

        /// <summary>Walks away. What was explicitly kept stays kept; everything else can be started again.</summary>
        public void Leave()
        {
            if (IsOver) return;
            // A call that was walked out on must not go on flashing.
            if (!state.Has(Scene.Id)) putBoardBack();
            Finish(state.Has(Scene.Id) ? SceneEnding.Done : SceneEnding.LeftOpen);
        }

        private void Expect(StepKind kind)
        {
            if (IsOver || Current.Kind != kind) throw new InvalidOperationException("The scene is not waiting for that.");
        }

        private void Next()
        {
            if (Current.Kind == StepKind.Line || Current.Kind == StepKind.Narration || Current.Kind == StepKind.Sound) heard.Add(Current);
            if (inAside) inAside = false;
            else index++;
            Settle();
        }

        private void Finish(SceneEnding ending)
        {
            Current = null;
            Source = null;
            Comparison = null;
            Outcome = null;
            Options = Array.Empty<Option>();
            Ending = ending;
        }

        /// <summary>Runs bookkeeping steps until one needs presenting.</summary>
        private void Settle()
        {
            Source = null;
            Comparison = null;
            Outcome = null;
            Answer = null;
            Options = Array.Empty<Option>();
            if (aside != null)
            {
                Current = aside;
                aside = null;
                inAside = true;
                return;
            }
            while (true)
            {
                if (index >= Scene.Steps.Count)
                {
                    state.Record(Scene.Id);
                    Finish(SceneEnding.Done);
                    return;
                }
                var step = Scene.Steps[index];
                switch (step.Kind)
                {
                    case StepKind.Jump: index = step.JumpTo; continue;
                    case StepKind.Branch: index = step.Condition.Holds(state.Has) ? index + 1 : step.JumpTo; continue;
                    case StepKind.Set: state.Record(step.Id); index++; continue;
                    case StepKind.Lamp: state.Board.Set(step.Line, step.Id == "on" ? LampState.On : step.Id == "blink" ? LampState.Blinking : LampState.Off); index++; continue;
                    case StepKind.Clear: state.Board.Clear(); index++; continue;
                    case StepKind.Dial: Finish(SceneEnding.Dial); return;
                    case StepKind.Run:
                        state.Record(Scene.Id);
                        Scene = state.Episode.Scenes.Single(item => item.Id == step.Id);
                        index = 0;
                        continue;
                    case StepKind.End:
                        if (!step.LeavesUndone) state.Record(Scene.Id);
                        Finish(step.LeavesUndone ? SceneEnding.LeftOpen : SceneEnding.Done);
                        return;
                    case StepKind.Next:
                    case StepKind.Finish:
                        state.Record(Scene.Id);
                        state.EndEpisode();
                        Finish(step.Kind == StepKind.Next ? SceneEnding.NextEpisode : SceneEnding.SeasonFinished);
                        return;
                    case StepKind.Source when state.Has(step.Id):
                    case StepKind.Compare when state.Has(step.Id):
                        index++;
                        continue;
                    case StepKind.Choice:
                        Options = step.Options.Where(option => !(option.Once && asked.Contains(option)) && option.Condition.Holds(state.Has)).ToArray();
                        if (Options.Count == 0) { index = step.JumpTo; continue; }
                        break;
                    case StepKind.Ring: state.Board.Set(step.Line, LampState.Blinking); break;
                    case StepKind.Connect: state.Board.Unplug(step.Line); break;
                    case StepKind.Source: Source = state.Season.Source(step.Id); sourceIndex = 0; break;
                    case StepKind.Compare: Comparison = state.Season.Comparison(step.Id); questionIndex = 0; break;
                    case StepKind.Outcome: Outcome = state.Season.Outcome(step.Id); break;
                    case StepKind.Note: state.Record(step.Id); break;
                }
                // A line with a count in it is written out for this player.
                var text = state.Fill(step.Text);
                Current = ReferenceEquals(text, step.Text) ? step : step.With(text);
                return;
            }
        }
    }
}
