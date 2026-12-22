using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    public enum StepKind
    {
        Line, Narration, Sound, Beat, Choice, Source, Compare, Outcome, Note, Set, Stage, Jump, Branch, Run, End, Next, Finish,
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
        internal string Label;
        internal int LineNumber;
    }

    public sealed class Option
    {
        public string Id { get; internal set; }
        public string Text { get; internal set; }
        public Condition Condition { get; internal set; }
        /// <summary>A question that disappears once asked, for the rest of this conversation.</summary>
        public bool Once { get; internal set; }
        public int JumpTo { get; internal set; }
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

    public enum SceneRole { Main, Optional, Chat }

    public sealed class Scene
    {
        public string Id { get; internal set; }
        public string Target { get; internal set; }
        public string Prompt { get; internal set; }
        public string Goal { get; internal set; }
        public SceneRole Role { get; internal set; }
        public Condition Needs { get; internal set; } = Condition.Always;
        public IReadOnlyList<Step> Steps { get; internal set; }
    }

    public sealed class Episode
    {
        public string Code { get; internal set; }
        public int Number { get; internal set; }
        public string Title { get; internal set; }
        public string Card { get; internal set; }
        public IReadOnlyList<Placement> Cast { get; internal set; }
        public IReadOnlyList<Source> Sources { get; internal set; }
        public IReadOnlyList<Comparison> Comparisons { get; internal set; }
        public IReadOnlyList<Outcome> Outcomes { get; internal set; }
        public IReadOnlyList<Scene> Scenes { get; internal set; }
        public string DoneFact => Code + "-DONE";
        public string Heading => Number == 0 ? Title : Number == Season.FinaleNumber ? "Finale: " + Title : "Episode " + Number + ": " + Title;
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

    /// <summary>Every episode in order, plus what is in the house whatever the episode.</summary>
    public sealed class Season
    {
        public const int FinaleNumber = 9;
        public IReadOnlyList<Episode> Episodes { get; }
        public Episode House { get; }

        public Season(IEnumerable<Episode> episodes, Episode house)
        {
            Episodes = episodes.OrderBy(item => item.Number).ToArray();
            House = house ?? throw new ArgumentNullException(nameof(house));
            var problems = SeasonCheck.Problems(this);
            if (problems.Count > 0) throw new FormatException("Season content is invalid:\n" + string.Join("\n", problems));
        }

        public Source Source(string id) => Episodes.SelectMany(item => item.Sources).Single(item => item.Id == id);
        public Comparison Comparison(string id) => Episodes.SelectMany(item => item.Comparisons).Single(item => item.Id == id);
        public Outcome Outcome(string id) => Episodes.SelectMany(item => item.Outcomes).Single(item => item.Id == id);
        public Episode EpisodeOf(Outcome outcome) => Episodes.Single(item => item.Outcomes.Contains(outcome));
    }
}
