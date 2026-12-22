using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    /// <summary>What has happened: one episode at a time and a set of facts. Nothing pending is ever recorded.</summary>
    public sealed class SeasonState
    {
        private const string Heading = "common-house-season 1";
        private readonly HashSet<string> facts = new HashSet<string>(StringComparer.Ordinal);

        public Season Season { get; }
        public int EpisodeNumber { get; private set; }
        public Episode Episode => Season.Episodes[EpisodeNumber];
        public bool Finished { get; private set; }
        public IReadOnlyCollection<string> Facts => facts;
        /// <summary>Raised after any recorded change.</summary>
        public event Action Changed;

        public SeasonState(Season season, int episode = 0)
        {
            Season = season ?? throw new ArgumentNullException(nameof(season));
            if (episode < 0 || episode >= season.Episodes.Count) throw new ArgumentOutOfRangeException(nameof(episode));
            EpisodeNumber = episode;
        }

        public bool Has(string fact) => facts.Contains(fact);

        internal void Record(string fact)
        {
            if (facts.Add(fact)) Changed?.Invoke();
        }

        internal void Commit(Outcome outcome)
        {
            var episode = Season.EpisodeOf(outcome);
            if (Has(episode.DoneFact)) throw new InvalidOperationException("This episode already has an outcome.");
            facts.Add(outcome.Id);
            facts.Add(episode.DoneFact);
            Changed?.Invoke();
        }

        internal void EndEpisode()
        {
            if (Episode.Outcomes.Count > 0 && !Has(Episode.DoneFact)) throw new InvalidOperationException("The episode has no outcome yet.");
            facts.Add(Episode.DoneFact);
            if (EpisodeNumber == Season.Episodes.Count - 1) Finished = true;
            else EpisodeNumber++;
            Changed?.Invoke();
        }

        /// <summary>Scenes the player can start at a target now: story first, then ordinary talk, then the house itself.</summary>
        public IReadOnlyList<Scene> ScenesAt(string target)
        {
            var here = Episode.Scenes.Where(scene => scene.Target == target && scene.Needs.Holds(Has)).ToArray();
            var story = here.Where(scene => scene.Role != SceneRole.Chat && !Has(scene.Id)).ToArray();
            if (story.Length > 0) return story;
            var talk = here.Where(scene => scene.Role == SceneRole.Chat).Concat(
                Season.House.Scenes.Where(scene => scene.Target == target && scene.Needs.Holds(Has))).Take(1).ToArray();
            return talk;
        }

        /// <summary>Open story scenes with a goal, the one that moves the episode on first.</summary>
        public IReadOnlyList<Scene> Goals()
        {
            if (Finished) return Array.Empty<Scene>();
            var open = Episode.Scenes.Where(scene => scene.Role != SceneRole.Chat && !Has(scene.Id) && scene.Goal != null && scene.Needs.Holds(Has)).ToList();
            var main = open.Where(scene => scene.Role == SceneRole.Main).ToList();
            // Once the outcome is chosen, what is left of the investigation becomes optional.
            var next = Has(Episode.DoneFact) ? main.LastOrDefault() : main.FirstOrDefault();
            if (next == null) return open;
            open.Remove(next);
            open.Insert(0, next);
            return open;
        }

        public string SpotOf(string resident) =>
            Episode.Cast.FirstOrDefault(item => item.Resident == resident && item.Condition.Holds(Has))?.Spot;

        public IEnumerable<Source> KeptSources => Season.Episodes.Take(EpisodeNumber + 1).SelectMany(item => item.Sources).Where(item => Has(item.Id));
        public IEnumerable<Comparison> SettledComparisons => Season.Episodes.Take(EpisodeNumber + 1).SelectMany(item => item.Comparisons).Where(item => Has(item.Id));
        public IEnumerable<Step> KeptNotes => Season.Episodes.Take(EpisodeNumber + 1).SelectMany(item => item.NoteSteps).Where(item => Has(item.Id));
        public IEnumerable<Outcome> ChosenOutcomes => Season.Episodes.Take(EpisodeNumber + 1).SelectMany(item => item.Outcomes).Where(item => Has(item.Id));

        public string Write() => Heading + "\nepisode " + EpisodeNumber + "\nfinished " + (Finished ? "yes" : "no") + "\n"
            + string.Concat(facts.OrderBy(fact => fact, StringComparer.Ordinal).Select(fact => "fact " + fact + "\n")) + "end\n";

        /// <summary>Rebuilds a state, or throws without a partial result when the text is damaged or impossible.</summary>
        public static SeasonState Read(Season season, string text)
        {
            var lines = (text ?? string.Empty).Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 4 || lines[0] != Heading) throw new InvalidOperationException("This is not a season save this version can read.");
            if (lines[lines.Length - 1] != "end") throw new InvalidOperationException("The save is cut short.");
            if (!lines[1].StartsWith("episode ", StringComparison.Ordinal) || !int.TryParse(lines[1].Substring(8), out var episode)
                || episode < 0 || episode >= season.Episodes.Count) throw new InvalidOperationException("The save names an unknown episode.");
            var state = new SeasonState(season, episode);
            if (lines[2] != "finished yes" && lines[2] != "finished no") throw new InvalidOperationException("The save has an invalid ending mark.");
            state.Finished = lines[2] == "finished yes";
            var known = new HashSet<string>(SeasonCheck.Facts(season), StringComparer.Ordinal);
            foreach (var line in lines.Skip(3).Take(lines.Length - 4))
            {
                if (!line.StartsWith("fact ", StringComparison.Ordinal) || !known.Contains(line.Substring(5))) throw new InvalidOperationException("The save contains an unknown fact.");
                if (!state.facts.Add(line.Substring(5))) throw new InvalidOperationException("The save repeats a fact.");
            }
            foreach (var item in season.Episodes)
            {
                var chosen = item.Outcomes.Count(outcome => state.Has(outcome.Id));
                var past = item.Number < episode || (item.Number == episode && state.Finished);
                if (chosen > 1 || (item.Outcomes.Count > 0 && (chosen == 1) != state.Has(item.DoneFact)) || (past && !state.Has(item.DoneFact)))
                    throw new InvalidOperationException("The save has an impossible outcome for " + item.Title + ".");
                if (item.Number > episode && (chosen > 0 || item.Sources.Any(source => state.Has(source.Id)) || item.Scenes.Any(scene => state.Has(scene.Id))))
                    throw new InvalidOperationException("The save is ahead of its own episode.");
            }
            return state;
        }
    }
}
