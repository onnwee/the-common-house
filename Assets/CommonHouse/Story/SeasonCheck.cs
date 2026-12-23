using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonHouse.Story
{
    /// <summary>Finds mistakes in the written content that would strand a player or invent a fact.</summary>
    internal static class SeasonCheck
    {
        /// <summary>Every fact the season can record, which is also all a save may contain.</summary>
        internal static IEnumerable<string> Facts(Season season) => season.Episodes.Append(season.House).SelectMany(episode =>
            episode.Scenes.Select(item => item.Id)
                .Concat(episode.Scenes.SelectMany(scene => scene.Steps).Where(step => step.Kind == StepKind.Set || step.Kind == StepKind.Note || step.Kind == StepKind.Listen).Select(step => step.Id))
                .Concat(episode.Sources.Select(item => item.Id))
                .Concat(episode.Comparisons.Select(item => item.Id))
                .Concat(episode.Outcomes.Select(item => item.Id))
                .Append(episode.DoneFact));

        internal static List<string> Problems(Season season)
        {
            var problems = new List<string>();
            void Unique(string what, IEnumerable<string> ids)
            {
                foreach (var group in ids.GroupBy(id => id).Where(group => group.Count() > 1)) problems.Add("Duplicate " + what + " " + group.Key);
            }
            var all = season.Episodes.Append(season.House).ToArray();
            for (var i = 0; i < season.Episodes.Count; i++)
                if (season.Episodes[i].Number != i) problems.Add("Episode numbers must run from 0 without gaps, at " + season.Episodes[i].Code);
            var places = new HashSet<string>(all.SelectMany(item => item.Scenes).Select(scene => Places.Of(scene.Target)).Append("back"));
            foreach (var tone in all.SelectMany(item => item.Tones))
                foreach (var fact in new[] { tone.From, tone.Until }.Where(fact => !Facts(season).Contains(fact))) problems.Add("A tone depends on unknown fact " + fact);
            foreach (var number in season.House.Lines.Select(card => card.Number).Where(number => number < 1 || number > Switchboard.LineCount)) problems.Add("No line " + number + " on the board");
            Unique("scene, record or outcome", all.SelectMany(item => item.Scenes.Select(scene => scene.Id).Concat(item.Sources.Select(source => source.Id))
                .Concat(item.Comparisons.Select(compare => compare.Id)).Concat(item.Outcomes.Select(outcome => outcome.Id)).Concat(item.NoteSteps.Select(note => note.Id))));
            var facts = new HashSet<string>(Facts(season), StringComparer.Ordinal);
            foreach (var episode in all)
            {
                void Known(string where, Condition condition)
                {
                    foreach (var fact in condition.Facts.Where(fact => fact.Length == 0 || fact[0] != '#' && !facts.Contains(fact))) problems.Add(where + " depends on unknown fact " + fact);
                }
                foreach (var placement in episode.Cast) Known(episode.Code + " cast of " + placement.Resident, placement.Condition);
                foreach (var compare in episode.Comparisons)
                {
                    if (!season.HasRecord(compare.FirstSourceId) || !season.HasRecord(compare.SecondSourceId))
                        problems.Add(compare.Id + " compares a record that does not exist");
                    foreach (var question in compare.Questions)
                        if (question.Statements.Count < 2 || question.Statements.Count(item => item.Supported) != 1)
                            problems.Add(compare.Id + " needs exactly one supported statement for: " + question.Text);
                }
                foreach (var scene in episode.Scenes)
                {
                    Known(scene.Id, scene.Needs);
                    if (scene.Role == SceneRole.Main && string.IsNullOrEmpty(scene.Goal)) problems.Add(scene.Id + " is a main scene without a goal");
                    foreach (var step in scene.Steps)
                    {
                        if (step.Condition != null) Known(scene.Id, step.Condition);
                        foreach (var option in step.Options.Where(item => item.Condition != null)) Known(scene.Id, option.Condition);
                        if (step.Kind == StepKind.Go && !places.Contains(step.Id)) problems.Add(scene.Id + " goes to " + step.Id + ", where there is nothing");
                        if (step.Kind == StepKind.Connect && (step.Line > Switchboard.LineCount || step.Options.SelectMany(option => option.Lines).Any(line => line < 1 || line > Switchboard.LineCount || line == step.Line)))
                            problems.Add(scene.Id + " connects a line the board does not have");
                        if ((step.Kind == StepKind.Ring || step.Kind == StepKind.Lamp) && (step.Line < 1 || step.Line > Switchboard.LineCount)) problems.Add(scene.Id + " lights a lamp the board does not have");
                        var missing = step.Kind == StepKind.Source ? episode.Sources.All(item => item.Id != step.Id)
                            : step.Kind == StepKind.Compare ? episode.Comparisons.All(item => item.Id != step.Id)
                            : step.Kind == StepKind.Outcome ? episode.Outcomes.All(item => item.Id != step.Id)
                            : step.Kind == StepKind.Run && episode.Scenes.All(item => item.Id != step.Id);
                        if (missing) problems.Add(scene.Id + " uses unknown " + step.Kind + " " + step.Id);
                    }
                }
            }
            foreach (var episode in season.Episodes)
            {
                var last = episode.Number == season.Episodes.Count - 1;
                var endings = episode.Scenes.SelectMany(scene => scene.Steps).Count(step => step.Kind == (last ? StepKind.Finish : StepKind.Next));
                if (endings == 0 || endings > 1 && !last) problems.Add(episode.Code + " needs exactly one ending instruction");
                foreach (var outcome in episode.Outcomes)
                    if (episode.Scenes.SelectMany(scene => scene.Steps).All(step => step.Kind != StepKind.Outcome || step.Id != outcome.Id))
                        problems.Add(outcome.Id + " can never be chosen");
            }
            return problems;
        }
    }
}
