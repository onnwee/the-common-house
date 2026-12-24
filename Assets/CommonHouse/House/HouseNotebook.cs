using System.Collections.Generic;
using System.Linq;
using System.Text;
using CommonHouse.Audio;
using CommonHouse.Interface;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>
    /// What the player has kept, been told, decided and asked about, in seven sections. It only repeats
    /// what the player has already seen: records with where they came from and what they do not show, and
    /// the cards beside the switchboard.
    /// </summary>
    public sealed class HouseNotebook
    {
        public sealed class Entry
        {
            public string Title;
            public string Tag;
            public string Body;
            public string Image;
        }

        public static readonly string[] Sections = { "To do", "Records", "Compared", "Told to you", "Decided", "Things", "Lines" };
        private static readonly string[] Empty =
        {
            "Nothing is waiting for you. The house carries on.",
            "You have not kept any records yet.",
            "You have not put two records side by side yet.",
            "Nobody has told you anything you need to keep yet.",
            "You have not decided anything for anyone yet.",
            "Everything in this building has been somebody's. You have not asked about any of it yet.",
            "There are cards beside the switchboard. You have not seen them yet.",
        };

        private readonly SeasonState state;
        public int Section { get; private set; }
        public int Selected { get; private set; }
        public float Scroll { get; set; }
        public IReadOnlyList<Entry> Entries { get; private set; } = new Entry[0];
        public string EmptyText => Empty[Section];

        public HouseNotebook(SeasonState seasonState) { state = seasonState; }

        public void Open() => Show(Section);

        public void Show(int section)
        {
            Section = (section + Sections.Length) % Sections.Length;
            Entries = Build(Section);
            // The newest entry is the one people come to look for.
            Selected = Section == 0 ? 0 : Mathf.Max(0, Entries.Count - 1);
            Scroll = 0f;
        }

        public void Select(int entry)
        {
            if (entry == Selected || entry < 0 || entry >= Entries.Count) return;
            Selected = entry;
            Scroll = 0f;
            HouseSound.Small("ui-move");
        }

        public void Move(int turn, int move, float scroll)
        {
            if (turn != 0) { Show(Section + turn); HouseSound.Small("ui-move"); }
            if (move != 0 && Entries.Count > 0) Select((Selected + move + Entries.Count) % Entries.Count);
            Scroll = Mathf.Max(0f, Scroll + scroll);
        }

        public Entry[] Build(int section)
        {
            switch (section)
            {
                case 0:
                    var goals = state.Goals();
                    return goals.Select((scene, index) => new Entry
                    {
                        Title = scene.Goal,
                        Tag = index == 0 && scene.Role == SceneRole.Main ? "Next" : "If you like",
                        Body = scene.Prompt + ".\n\n" + Pad.Hints("Press [H] in the house to be shown the way."),
                    }).ToArray();
                case 1: return state.KeptSources.Select(source => new Entry { Title = source.Title, Tag = source.Tag, Body = Transcript(source), Image = source.Image }).ToArray();
                case 2:
                    return state.SettledComparisons.Select(item => new Entry
                    {
                        Title = state.Season.Source(item.FirstSourceId).Title + " / " + state.Season.Source(item.SecondSourceId).Title,
                        Tag = "Two records side by side",
                        Body = "Together they show:\n" + item.Shows + "\n\nStill open:\n" + item.Open,
                    }).ToArray();
                case 3: return state.KeptNotes.Select(note => new Entry { Title = note.Speaker, Tag = note.Via, Body = note.Text }).ToArray();
                case 5:
                    var things = state.KnownThings.ToArray();
                    return things.Select(item => new Entry { Title = item.Title, Tag = "Things in the house. You know about " + things.Length + " of " + state.Season.Things.Count() + ".", Body = item.Entry }).ToArray();
                case 6:
                    return state.LineCards().Select(card => new Entry { Title = card.Number + "  " + card.Name, Tag = "Card beside the switchboard", Body = card.Text }).ToArray();
                default:
                    return state.ChosenOutcomes.Select(item => new Entry
                    {
                        Title = item.Title,
                        Tag = state.Season.EpisodeOf(item).Heading,
                        Body = item.Act + "\n\nWho received it: " + item.To + "\n\nWhat was sent: " + item.Sends + "\n\nWhat stayed out: " + item.Outside,
                    }).ToArray();
            }
        }

        public static string Transcript(Source source)
        {
            var text = new StringBuilder();
            foreach (var step in source.Steps) text.Append(Line(step)).Append("\n\n");
            return text.Append("What this does not show: ").Append(source.Limit).ToString();
        }

        /// <summary>One step as it reads in a transcript.</summary>
        public static string Line(Step step)
            => step.Kind == StepKind.Line ? step.Speaker + (step.Via == null ? "" : " (" + step.Via + ")") + ": " + step.Text
                : step.Kind == StepKind.Sound ? "[" + step.Text.TrimEnd('.') + ".]" : step.Text;
    }
}
