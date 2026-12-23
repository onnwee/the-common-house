using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    public enum StepKind
    {
        Line, Narration, Sound, Beat, Choice, Source, Compare, Outcome, Note, Set, Stage, Jump, Branch, Run, End, Next, Finish,
        /// <summary>Moves the player to another place.</summary>
        Go,
        /// <summary>A line lights on the switchboard and waits to be answered.</summary>
        Ring,
        /// <summary>The caller waits for the player to plug them through to a line.</summary>
        Connect,
        /// <summary>The call is through; the player lets go of the key or stays on the line.</summary>
        Listen,
        Lamp, Clear,
        /// <summary>Opens the radio dial.</summary>
        Dial,
    }

    /// <summary>One instruction of a scene. Jumps are indexes into the same scene's step list.</summary>
    public sealed class Step
    {
        public StepKind Kind { get; internal set; }
        public string Id { get; internal set; }
        public string Speaker { get; internal set; }
        /// <summary>How the speaker is heard, such as "radio" or "typed".</summary>
        public string Via { get; internal set; }
        public string Text { get; internal set; }
        public Condition Condition { get; internal set; }
        public int JumpTo { get; internal set; }
        /// <summary>For <see cref="StepKind.End"/>: the scene stays available.</summary>
        public bool LeavesUndone { get; internal set; }
        public IReadOnlyList<Option> Options { get; internal set; } = Array.Empty<Option>();
        /// <summary>The switchboard line this step is about.</summary>
        public int Line { get; internal set; }
        internal string Label;
        internal int LineNumber;

        internal Step With(string text)
        {
            var copy = (Step)MemberwiseClone();
            copy.Text = text;
            return copy;
        }
    }

    public sealed class Option
    {
        public string Id { get; internal set; }
        public string Text { get; internal set; }
        public Condition Condition { get; internal set; }
        /// <summary>A question that disappears once asked, for the rest of this conversation.</summary>
        public bool Once { get; internal set; }
        public int JumpTo { get; internal set; }
        /// <summary>For <see cref="StepKind.Connect"/>: the lines this answer is for; none means any other line.</summary>
        public IReadOnlyList<int> Lines { get; internal set; } = Array.Empty<int>();
        public bool Right { get; internal set; }
    }

    /// <summary>Who is on a line of the switchboard, as written on the card beside it.</summary>
    public sealed class LineCard
    {
        public int Number { get; internal set; }
        public string Name { get; internal set; }
        public string Text { get; internal set; }
        public Condition Condition { get; internal set; }
        /// <summary>What a caller hears who did not want this line; a new one each time.</summary>
        public IReadOnlyList<Step> Wrong { get; internal set; } = Array.Empty<Step>();
    }

    /// <summary>A tone clipped to a dead line: it can be followed from when the first fact holds until the second does.</summary>
    public sealed class Tone
    {
        public string From { get; internal set; }
        public string Until { get; internal set; }
        public string Target { get; internal set; }
    }

    public sealed class Placement
    {
        public string Resident { get; internal set; }
        public string Spot { get; internal set; }
        public Condition Condition { get; internal set; }
    }

    /// <summary>A record the player can keep. Reading it never keeps it.</summary>
    public sealed class Source
    {
        public string Id { get; internal set; }
        public string Title { get; internal set; }
        public string Tag { get; internal set; }
        public string Image { get; internal set; }
        public string Limit { get; internal set; }
        public IReadOnlyList<Step> Steps { get; internal set; }
    }

    public sealed class Statement
    {
        public string Text { get; internal set; }
        public string Response { get; internal set; }
        public bool Supported { get; internal set; }
    }

    public sealed class Question
    {
        public string Text { get; internal set; }
        public IReadOnlyList<Statement> Statements { get; internal set; }
    }

    /// <summary>Two records side by side, what they support together, and what they leave open.</summary>
    public sealed class Comparison
    {
        public string Id { get; internal set; }
        public string FirstSourceId { get; internal set; }
        public string SecondSourceId { get; internal set; }
        public IReadOnlyList<Question> Questions { get; internal set; }
        public string Shows { get; internal set; }
        public string Open { get; internal set; }
    }

    /// <summary>An act that needs a separate confirmation naming who receives what.</summary>
    public sealed class Outcome
    {
        public string Id { get; internal set; }
        public string Title { get; internal set; }
        public string Act { get; internal set; }
        public string To { get; internal set; }
        public string Sends { get; internal set; }
        public string Outside { get; internal set; }
    }

    public enum SceneRole
    {
        Main, Optional, Chat,
        /// <summary>Asking somebody about a thing in the house. It is offered beside ordinary talk, once.</summary>
        Thing,
        /// <summary>A radio programme, found on the dial instead of at a target.</summary>
        Program,
    }

    public sealed class Scene
    {
        public string Id { get; internal set; }
        public string Target { get; internal set; }
        public string Prompt { get; internal set; }
        public string Goal { get; internal set; }
        public SceneRole Role { get; internal set; }
        public Condition Needs { get; internal set; } = Condition.Always;
        public IReadOnlyList<Step> Steps { get; internal set; }
        /// <summary>For a thing, its name and its line in the ledger. For a programme, its station.</summary>
        public string Title { get; internal set; }
        public string Entry { get; internal set; }
        public float Frequency { get; internal set; }
    }

    public sealed class Episode
    {
        public string Code { get; internal set; }
        public int Number { get; internal set; }
        public string Title { get; internal set; }
        public string Card { get; internal set; }
        /// <summary>The part of the story this chapter opens or belongs to.</summary>
        public string Part { get; internal set; }
        public IReadOnlyList<Placement> Cast { get; internal set; }
        public IReadOnlyList<Source> Sources { get; internal set; }
        public IReadOnlyList<Comparison> Comparisons { get; internal set; }
        public IReadOnlyList<Outcome> Outcomes { get; internal set; }
        public IReadOnlyList<Scene> Scenes { get; internal set; }
        public IReadOnlyList<Tone> Tones { get; internal set; } = Array.Empty<Tone>();
        public IReadOnlyList<LineCard> Lines { get; internal set; } = Array.Empty<LineCard>();
        public string DoneFact => Code + "-DONE";
        public string Heading => Number == 0 || Outcomes.Count == 0 ? Title : "Chapter " + Number + ": " + Title;
        public IEnumerable<Step> NoteSteps => Scenes.SelectMany(scene => scene.Steps).Where(step => step.Kind == StepKind.Note);
    }

    /// <summary>"A &amp; !B | C": any group of facts that all hold.</summary>
    public sealed class Condition
    {
        public static readonly Condition Always = new Condition(Array.Empty<string[]>());
        private readonly string[][] groups;
        private Condition(string[][] groups) { this.groups = groups; }

        public static Condition Parse(string text) => string.IsNullOrWhiteSpace(text)
            ? Always
            : new Condition(text.Split('|').Select(group => group.Split('&').Select(term => term.Trim()).ToArray()).ToArray());

        public bool Holds(Func<string, bool> has) => groups.Length == 0
            || groups.Any(group => group.All(term => term[0] == '!' ? !has(term.Substring(1)) : has(term)));

        public IEnumerable<string> Facts => groups.SelectMany(group => group).Select(term => term.TrimStart('!'));
    }

    /// <summary>Where things are. A name before a dot is a place: "hall.board" is in the hall, and "kettle" is in the house.</summary>
    public static class Places
    {
        public const string House = "house";
        /// <summary>A recording the player stands in. Nothing outside it can be reached until they leave.</summary>
        public static bool IsRecording(string place) => place.StartsWith("rec-", StringComparison.Ordinal);
        public static string Of(string name)
        {
            var dot = name.IndexOf('.');
            return dot < 0 ? House : name.Substring(0, dot);
        }
    }

    /// <summary>Every chapter in order, plus what is in the house whatever the chapter.</summary>
    public sealed class Season
    {
        public IReadOnlyList<Episode> Episodes { get; }
        public Episode House { get; }
        private readonly Episode[] all;

        public Season(IEnumerable<Episode> episodes, params Episode[] always)
        {
            Episodes = episodes.OrderBy(item => item.Number).ToArray();
            if (always == null || always.Length == 0) throw new ArgumentException("The house itself has no content.");
            House = always.Length == 1 ? always[0] : new Episode
            {
                Code = always[0].Code, Title = always[0].Title, Card = string.Empty,
                Cast = always.SelectMany(item => item.Cast).ToArray(),
                Sources = always.SelectMany(item => item.Sources).ToArray(),
                Comparisons = always.SelectMany(item => item.Comparisons).ToArray(),
                Outcomes = always.SelectMany(item => item.Outcomes).ToArray(),
                Scenes = always.SelectMany(item => item.Scenes).ToArray(),
                Tones = always.SelectMany(item => item.Tones).ToArray(),
                Lines = always.SelectMany(item => item.Lines).ToArray(),
            };
            all = Episodes.Append(House).ToArray();
            var problems = SeasonCheck.Problems(this);
            if (problems.Count > 0) throw new FormatException("Season content is invalid:\n" + string.Join("\n", problems));
        }

        /// <summary>A record, or what somebody said, which can be set beside a record like any other.</summary>
        public Source Source(string id)
        {
            var source = all.SelectMany(item => item.Sources).SingleOrDefault(item => item.Id == id);
            if (source != null) return source;
            var note = all.SelectMany(item => item.NoteSteps).Single(item => item.Id == id);
            return new Source
            {
                Id = id, Title = note.Speaker, Tag = note.Via, Limit = "It is what somebody remembers and was willing to say.",
                Steps = new[] { new Step { Kind = StepKind.Narration, Text = note.Text } },
            };
        }

        internal bool HasRecord(string id) => all.Any(item => item.Sources.Any(source => source.Id == id) || item.NoteSteps.Any(note => note.Id == id));
        public Comparison Comparison(string id) => all.SelectMany(item => item.Comparisons).Single(item => item.Id == id);
        public Outcome Outcome(string id) => Episodes.SelectMany(item => item.Outcomes).Single(item => item.Id == id);
        public Episode EpisodeOf(Outcome outcome) => Episodes.Single(item => item.Outcomes.Contains(outcome));
        /// <summary>Everything the ledger of things can hold.</summary>
        public IEnumerable<Scene> Things => all.SelectMany(item => item.Scenes).Where(item => item.Role == SceneRole.Thing);
    }
}
