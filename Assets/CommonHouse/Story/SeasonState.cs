using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    /// <summary>What has happened: one episode at a time and a set of facts. Nothing pending is ever recorded.</summary>
    public sealed class SeasonState
    {
        private const string Heading = "common-house-season 2";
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

        /// <summary>Where the player is. A save does not keep it: a loaded game starts beside the bed.</summary>
        public string Place { get; private set; } = Places.House;
        private string cameFrom = Places.House;
        public Switchboard Board { get; } = new Switchboard();

        /// <summary>Whether a fact holds. "#HEARD>2" asks how many recorded facts end in "-HEARD".</summary>
        public bool Has(string fact)
        {
            if (fact[0] != '#') return facts.Contains(fact);
            var mark = fact.IndexOfAny(new[] { '<', '>' });
            var count = Count(fact.Substring(1, mark - 1));
            var limit = int.Parse(fact.Substring(mark + 1));
            return fact[mark] == '>' ? count > limit : count < limit;
        }

        public int Count(string ending) => facts.Count(fact => fact.EndsWith("-" + ending, StringComparison.Ordinal));

        /// <summary>Writes counts into a line: "{HEARD:call}" becomes "three calls".</summary>
        public string Fill(string text)
        {
            if (text == null || text.IndexOf('{') < 0) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, @"\{([A-Z]+)(?::([a-z ]+))?\}", match =>
            {
                var count = Count(match.Groups[1].Value);
                var words = new[] { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty" };
                var number = count < words.Length ? words[count] : count.ToString();
                return !match.Groups[2].Success ? number : number + " " + match.Groups[2].Value + (count == 1 ? "" : "s");
            });
        }

        internal void MoveTo(string place)
        {
            if (place == "back") { Place = cameFrom; return; }
            if (Places.IsRecording(place) && !Places.IsRecording(Place)) cameFrom = Place;
            Place = place;
        }

        public string PlaceOf(string target) => Places.Of(SpotOf(target) ?? target);

        /// <summary>The door to use next to get to another place, or null while there is no way there.</summary>
        public string WayTo(string place)
        {
            // Searched from the far end, so that the first door found that opens from here is the right one.
            var doors = Season.House.Scenes.Where(scene => scene.Steps.Count == 1 && scene.Steps[0].Kind == StepKind.Go && scene.Needs.Holds(Has)).ToArray();
            var reached = new List<string> { place };
            for (var i = 0; i < reached.Count; i++)
                foreach (var door in doors.Where(item => item.Steps[0].Id == reached[i]))
                {
                    var from = Places.Of(door.Target);
                    if (from == Place) return door.Target;
                    if (!reached.Contains(from)) reached.Add(from);
                }
            return null;
        }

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
            Place = Places.House;
            Board.Clear();
            if (EpisodeNumber == Season.Episodes.Count - 1) Finished = true;
            else EpisodeNumber++;
            Changed?.Invoke();
        }

        /// <summary>Scenes the player can start at a target now: story first, then ordinary talk, then things to ask about.</summary>
        public IReadOnlyList<Scene> ScenesAt(string target)
        {
            var here = Episode.Scenes.Where(scene => scene.Target == target && scene.Needs.Holds(Has)).ToArray();
            var story = here.Where(scene => IsStory(scene) && !Has(scene.Id)).ToArray();
            if (story.Length > 0) return story;
            var always = Season.House.Scenes.Where(scene => scene.Target == target && scene.Needs.Holds(Has)).ToArray();
            // Ordinary talk goes on to something new each time, and then stays at the last thing said.
            var chats = here.Where(scene => scene.Role == SceneRole.Chat).ToArray();
            var talk = chats.FirstOrDefault(scene => !Has(scene.Id)) ?? chats.LastOrDefault() ?? always.FirstOrDefault(scene => scene.Role == SceneRole.Chat);
            var things = here.Concat(always).Where(scene => scene.Role == SceneRole.Thing && !Has(scene.Id));
            return (talk == null ? things : things.Prepend(talk)).Take(9).ToArray();
        }

        private static bool IsStory(Scene scene) => scene.Role == SceneRole.Main || scene.Role == SceneRole.Optional;

        /// <summary>What each station is playing: the first programme not heard yet, or the last one again.</summary>
        public IReadOnlyList<Scene> Programs() => Season.House.Scenes.Concat(Episode.Scenes)
            .Where(scene => scene.Role == SceneRole.Program && scene.Needs.Holds(Has)).GroupBy(scene => scene.Frequency).OrderBy(station => station.Key)
            .Select(station => station.FirstOrDefault(scene => !Has(scene.Id)) ?? station.Last()).ToArray();

        /// <summary>The tone that can be followed now, or null.</summary>
        public Tone Tone => Episode.Tones.Concat(Season.House.Tones).FirstOrDefault(tone => Has(tone.From) && !Has(tone.Until));

        /// <summary>The cards beside the switchboard, one for each line somebody has written one for.</summary>
        public IReadOnlyList<LineCard> LineCards() => Season.House.Lines.Where(card => card.Condition.Holds(Has))
            .GroupBy(card => card.Number).Select(cards => cards.First()).OrderBy(card => card.Number).ToArray();

        public IEnumerable<Scene> KnownThings => Season.Things.Where(scene => Has(scene.Id));

        /// <summary>Open story scenes with a goal, the one that moves the episode on first.</summary>
        public IReadOnlyList<Scene> Goals()
        {
            if (Finished) return Array.Empty<Scene>();
            // Inside a recording there is only the recording, and outside it none of that is in reach.
            var inside = Places.IsRecording(Place);
            var open = Episode.Scenes.Where(scene => IsStory(scene) && !Has(scene.Id) && scene.Goal != null && scene.Needs.Holds(Has)
                && (inside ? Places.Of(scene.Target) == Place : !Places.IsRecording(Places.Of(scene.Target)))).ToList();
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

        public IEnumerable<Source> KeptSources => Season.Episodes.Take(EpisodeNumber + 1).Append(Season.House).SelectMany(item => item.Sources).Where(item => Has(item.Id));
        public IEnumerable<Comparison> SettledComparisons => Season.Episodes.Take(EpisodeNumber + 1).Append(Season.House).SelectMany(item => item.Comparisons).Where(item => Has(item.Id));
        public IEnumerable<Step> KeptNotes => Season.Episodes.Take(EpisodeNumber + 1).Append(Season.House).SelectMany(item => item.NoteSteps).Where(item => Has(item.Id));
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
