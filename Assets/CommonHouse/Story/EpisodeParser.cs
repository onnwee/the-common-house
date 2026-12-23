using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CommonHouse.Story
{
    /// <summary>
    /// Reads the season's text format, described in docs/development/season-content.md. Blocks start in
    /// the first column; everything that belongs to a line is indented below it.
    /// </summary>
    public sealed class EpisodeParser
    {
        private sealed class Row
        {
            public int Number;
            public int Indent;
            public string Text;
        }

        private static readonly Regex Header = new Regex(@"^(\S+) (\S+) (.+)$");
        private static readonly Regex SceneHeader = new Regex("^scene (\\S+) at (\\S+) \"(.+)\"$");
        private static readonly Regex CastLine = new Regex(@"^cast (\S+) (\S+)(?: if (.+))?$");
        private static readonly Regex SpokenLine = new Regex(@"^([A-Za-z][A-Za-z0-9' -]*?)(?: \(([^)]+)\))?(?: \[([A-Z0-9-]+)\])?: (.+)$");
        private static readonly Regex OptionLine = new Regex(@"^([*+]) (?:\[([A-Z0-9-]+)\] )?(.+?)(?: \{([^}]+)\})?$");
        private static readonly Regex Fact = new Regex(@"^[A-Z0-9-]+$");
        private static readonly Regex ToneLine = new Regex(@"^tone ([A-Z0-9-]+) at (\S+) until ([A-Z0-9-]+)$");
        private static readonly Regex CardLine = new Regex(@"^line (\d+) (.+?)(?: if (.+))?$");
        private static readonly Regex ProgramHeader = new Regex("^program (\\S+) (\\d+\\.\\d) \"(.+)\"$");
        private static readonly Regex PlugLine = new Regex(@"^([+-]) (\*|\d+(?:, ?\d+)*)$");

        private readonly string name;
        private readonly List<Row> rows = new List<Row>();
        private int cursor;

        private EpisodeParser(string name, string text)
        {
            this.name = name;
            var number = 0;
            foreach (var raw in text.Replace("\r", "").Split('\n'))
            {
                number++;
                var trimmed = raw.Trim();
                if (trimmed.Length == 0 || trimmed[0] == '#') continue;
                rows.Add(new Row { Number = number, Indent = raw.Length - raw.TrimStart().Length, Text = trimmed });
            }
        }

        public static Episode Parse(string name, string text) => new EpisodeParser(name, text).Read();

        private Exception Error(Row row, string message) => new FormatException(name + ":" + row.Number + ": " + message + " (" + row.Text + ")");

        private Episode Read()
        {
            var episode = new Episode();
            var cast = new List<Placement>();
            var sources = new List<Source>();
            var comparisons = new List<Comparison>();
            var outcomes = new List<Outcome>();
            var scenes = new List<Scene>();
            var tones = new List<Tone>();
            var lines = new List<LineCard>();
            while (cursor < rows.Count)
            {
                var row = rows[cursor++];
                if (row.Indent != 0) throw Error(row, "unexpected indentation");
                switch (row.Text.Split(' ')[0])
                {
                    case "episode": ReadEpisode(row, episode); break;
                    case "cast":
                        var placed = CastLine.Match(row.Text);
                        if (!placed.Success) throw Error(row, "cast needs a resident and a spot");
                        cast.Add(new Placement { Resident = placed.Groups[1].Value, Spot = placed.Groups[2].Value, Condition = Condition.Parse(placed.Groups[3].Value) });
                        break;
                    case "source": sources.Add(ReadSource(row)); break;
                    case "compare": comparisons.Add(ReadComparison(row)); break;
                    case "outcome": outcomes.Add(ReadOutcome(row)); break;
                    case "scene": scenes.Add(ReadScene(row)); break;
                    case "program": scenes.Add(ReadProgram(row)); break;
                    case "tone":
                        var tone = ToneLine.Match(row.Text);
                        if (!tone.Success) throw Error(row, "a tone needs a fact, a target and the fact that ends it");
                        tones.Add(new Tone { From = tone.Groups[1].Value, Target = tone.Groups[2].Value, Until = tone.Groups[3].Value });
                        break;
                    case "line":
                        var card = CardLine.Match(row.Text);
                        if (!card.Success) throw Error(row, "a line card needs a number and a name");
                        var words = Body(0).ToLookup(item => item.Text.StartsWith("wrong: ", StringComparison.Ordinal));
                        lines.Add(new LineCard
                        {
                            Number = int.Parse(card.Groups[1].Value), Name = card.Groups[2].Value, Condition = Condition.Parse(card.Groups[3].Value),
                            Text = string.Join(" ", words[false].Select(item => item.Text)),
                            Wrong = words[true].Select(item => Simple(new Row { Number = item.Number, Text = item.Text.Substring(7) }) ?? throw Error(item, "a wrong number needs somebody to say something")).ToArray(),
                        });
                        break;
                    default: throw Error(row, "unknown block");
                }
            }
            if (episode.Code == null) throw new FormatException(name + ": missing episode line");
            episode.Cast = cast;
            episode.Sources = sources;
            episode.Comparisons = comparisons;
            episode.Outcomes = outcomes;
            episode.Scenes = scenes;
            episode.Tones = tones;
            episode.Lines = lines;
            return episode;
        }

        private List<Row> Body(int indent)
        {
            var body = new List<Row>();
            while (cursor < rows.Count && rows[cursor].Indent > indent) body.Add(rows[cursor++]);
            return body;
        }

        private void ReadEpisode(Row row, Episode episode)
        {
            var match = Header.Match(row.Text.Substring("episode ".Length));
            if (!match.Success || !int.TryParse(match.Groups[2].Value, out var number)) throw Error(row, "episode needs a code, a number and a title");
            episode.Code = match.Groups[1].Value;
            episode.Number = number;
            episode.Title = match.Groups[3].Value;
            episode.Card = string.Empty;
            foreach (var item in Body(0))
                if (Field(item, "card", out var card)) episode.Card = card;
                else if (Field(item, "part", out var part)) episode.Part = part;
                else throw Error(item, "unknown episode field");
        }

        private static bool Field(Row row, string key, out string value)
        {
            var prefix = key + ": ";
            value = row.Text.StartsWith(prefix, StringComparison.Ordinal) ? row.Text.Substring(prefix.Length) : null;
            return value != null;
        }

        private Source ReadSource(Row row)
        {
            var match = Regex.Match(row.Text, @"^source ([A-Z0-9-]+) (.+)$");
            if (!match.Success) throw Error(row, "source needs an ID and a title");
            var source = new Source { Id = match.Groups[1].Value, Title = match.Groups[2].Value };
            var steps = new List<Step>();
            foreach (var item in Body(0))
            {
                if (Field(item, "tag", out var tag)) source.Tag = tag;
                else if (Field(item, "image", out var image)) source.Image = image;
                else if (Field(item, "limit", out var limit)) source.Limit = limit;
                else steps.Add(Simple(item) ?? throw Error(item, "a source holds only lines, narration and sounds"));
            }
            if (source.Tag == null || source.Limit == null || steps.Count == 0) throw Error(row, "source needs a tag, a limit and content");
            source.Steps = steps;
            return source;
        }

        private Comparison ReadComparison(Row row)
        {
            var parts = row.Text.Split(' ');
            if (parts.Length != 4) throw Error(row, "compare needs an ID and two sources");
            var comparison = new Comparison { Id = parts[1], FirstSourceId = parts[2], SecondSourceId = parts[3] };
            var questions = new List<Question>();
            List<Statement> statements = null;
            foreach (var item in Body(0))
            {
                if (Field(item, "ask", out var ask)) questions.Add(new Question { Text = ask, Statements = statements = new List<Statement>() });
                else if (Field(item, "shows", out var shows)) comparison.Shows = shows;
                else if (Field(item, "open", out var open)) comparison.Open = open;
                else
                {
                    var split = item.Text.Split(new[] { " => " }, StringSplitOptions.None);
                    if (statements == null || split.Length != 2 || (item.Text[0] != '+' && item.Text[0] != '-')) throw Error(item, "unknown comparison line");
                    statements.Add(new Statement { Supported = item.Text[0] == '+', Text = split[0].Substring(2), Response = split[1] });
                }
            }
            if (comparison.Shows == null || comparison.Open == null || questions.Count == 0) throw Error(row, "compare needs questions, shows and open");
            comparison.Questions = questions;
            return comparison;
        }

        private Outcome ReadOutcome(Row row)
        {
            var match = Regex.Match(row.Text, @"^outcome ([A-Z0-9-]+) (.+)$");
            if (!match.Success) throw Error(row, "outcome needs an ID and a title");
            var outcome = new Outcome { Id = match.Groups[1].Value, Title = match.Groups[2].Value };
            foreach (var item in Body(0))
            {
                if (Field(item, "act", out var act)) outcome.Act = act;
                else if (Field(item, "to", out var to)) outcome.To = to;
                else if (Field(item, "sends", out var sends)) outcome.Sends = sends;
                else if (Field(item, "outside", out var outside)) outcome.Outside = outside;
                else throw Error(item, "unknown outcome field");
            }
            if (outcome.Act == null || outcome.To == null || outcome.Sends == null || outcome.Outside == null)
                throw Error(row, "outcome needs act, to, sends and outside");
            return outcome;
        }

        private Scene ReadScene(Row row)
        {
            var match = SceneHeader.Match(row.Text);
            if (!match.Success) throw Error(row, "scene needs an ID, a target and a quoted prompt");
            return ReadScene(row, new Scene { Id = match.Groups[1].Value, Target = match.Groups[2].Value, Prompt = match.Groups[3].Value });
        }

        private Scene ReadProgram(Row row)
        {
            var match = ProgramHeader.Match(row.Text);
            if (!match.Success) throw Error(row, "a programme needs an ID, a frequency and a quoted title");
            return ReadScene(row, new Scene
            {
                Id = match.Groups[1].Value, Target = "receiver", Prompt = match.Groups[3].Value, Title = match.Groups[3].Value, Role = SceneRole.Program,
                Frequency = float.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
            });
        }

        private Scene ReadScene(Row row, Scene scene)
        {
            var body = Body(0);
            var first = 0;
            for (; first < body.Count && body[first].Text[0] == '@'; first++)
            {
                var text = body[first].Text;
                if (text.StartsWith("@needs ", StringComparison.Ordinal)) scene.Needs = Condition.Parse(text.Substring(7));
                else if (text.StartsWith("@goal ", StringComparison.Ordinal)) scene.Goal = text.Substring(6);
                else if (text == "@optional") scene.Role = SceneRole.Optional;
                else if (text == "@chat") scene.Role = SceneRole.Chat;
                else if (text.StartsWith("@thing ", StringComparison.Ordinal))
                {
                    var thing = text.Substring(7).Split(new[] { " | " }, 2, StringSplitOptions.None);
                    if (thing.Length != 2) throw Error(body[first], "a thing needs a name and its line in the ledger");
                    scene.Role = SceneRole.Thing;
                    scene.Title = thing[0];
                    scene.Entry = thing[1];
                }
                else throw Error(body[first], "unknown scene attribute");
            }
            var steps = new List<Step>();
            var labels = new Dictionary<string, int>(StringComparer.Ordinal);
            Compile(body, first, body.Count, steps, labels);
            foreach (var step in steps.Where(step => step.Label != null))
            {
                if (!labels.TryGetValue(step.Label, out var target)) throw new FormatException(name + ":" + step.LineNumber + ": unknown label " + step.Label);
                step.JumpTo = target;
            }
            if (steps.Count == 0) throw Error(row, "empty scene");
            scene.Steps = steps;
            return scene;
        }

        /// <summary>Flattens one indentation level: options and conditions become jumps.</summary>
        private void Compile(List<Row> body, int from, int to, List<Step> steps, Dictionary<string, int> labels)
        {
            if (from >= to) return;
            var indent = body[from].Indent;
            var index = from;
            int Children(int parent)
            {
                var end = parent + 1;
                while (end < to && body[end].Indent > indent) end++;
                return end;
            }
            while (index < to)
            {
                var row = body[index];
                if (row.Indent != indent) throw Error(row, "inconsistent indentation");
                var text = row.Text;
                if (text[0] == ':')
                {
                    labels.Add(text.Substring(1), steps.Count);
                    index++;
                }
                else if (text[0] == '?')
                {
                    var options = new List<Option>();
                    var choice = new Step { Kind = StepKind.Choice, Text = text.Substring(1).Trim(), Options = options, LineNumber = row.Number };
                    steps.Add(choice);
                    var exits = new List<Step>();
                    index++;
                    while (index < to && body[index].Indent == indent && (body[index].Text[0] == '*' || body[index].Text[0] == '+'))
                    {
                        var match = OptionLine.Match(body[index].Text);
                        if (!match.Success) throw Error(body[index], "malformed option");
                        options.Add(new Option
                        {
                            Once = match.Groups[1].Value == "*",
                            Id = match.Groups[2].Success ? match.Groups[2].Value : null,
                            Text = match.Groups[3].Value,
                            Condition = Condition.Parse(match.Groups[4].Value),
                            JumpTo = steps.Count,
                        });
                        var end = Children(index);
                        Compile(body, index + 1, end, steps, labels);
                        var exit = new Step { Kind = StepKind.Jump, LineNumber = body[index].Number };
                        steps.Add(exit);
                        exits.Add(exit);
                        index = end;
                    }
                    if (options.Count == 0) throw Error(row, "a question needs options");
                    choice.JumpTo = steps.Count;
                    foreach (var exit in exits) exit.JumpTo = steps.Count;
                }
                else if (text.StartsWith("connect ", StringComparison.Ordinal))
                {
                    // Like a question, except that a wrong line brings the caller back to the board.
                    var options = new List<Option>();
                    var choice = new Step { Kind = StepKind.Connect, Line = Number(row, text.Substring(8)), Options = options, LineNumber = row.Number };
                    var back = steps.Count;
                    steps.Add(choice);
                    var exits = new List<Step>();
                    index++;
                    while (index < to && body[index].Indent == indent && (body[index].Text[0] == '+' || body[index].Text[0] == '-') && body[index].Text[1] == ' ')
                    {
                        var match = PlugLine.Match(body[index].Text);
                        if (!match.Success) throw Error(body[index], "malformed line answer");
                        var right = match.Groups[1].Value == "+";
                        options.Add(new Option
                        {
                            Right = right, JumpTo = steps.Count,
                            Lines = match.Groups[2].Value == "*" ? new int[0] : match.Groups[2].Value.Split(',').Select(item => int.Parse(item.Trim())).ToArray(),
                        });
                        var end = Children(index);
                        Compile(body, index + 1, end, steps, labels);
                        var exit = new Step { Kind = StepKind.Jump, JumpTo = back, LineNumber = body[index].Number };
                        steps.Add(exit);
                        if (right) exits.Add(exit);
                        index = end;
                    }
                    if (exits.Count == 0) throw Error(row, "no line is the right one");
                    foreach (var exit in exits) exit.JumpTo = steps.Count;
                }
                else if (text.StartsWith("listen ", StringComparison.Ordinal))
                {
                    var fact = text.Substring(7);
                    if (!Fact.IsMatch(fact)) throw Error(row, "listen needs a fact");
                    var listen = new Step { Kind = StepKind.Listen, Id = fact + "-HEARD", LineNumber = row.Number };
                    steps.Add(listen);
                    var end = Children(index);
                    if (end == index + 1) throw Error(row, "there is nothing to hear");
                    Compile(body, index + 1, end, steps, labels);
                    listen.JumpTo = steps.Count;
                    index = end;
                }
                else if (text.StartsWith("if ", StringComparison.Ordinal))
                {
                    var branch = new Step { Kind = StepKind.Branch, Condition = Condition.Parse(text.Substring(3)), LineNumber = row.Number };
                    steps.Add(branch);
                    var end = Children(index);
                    Compile(body, index + 1, end, steps, labels);
                    index = end;
                    if (index < to && body[index].Text == "else")
                    {
                        var skip = new Step { Kind = StepKind.Jump, LineNumber = body[index].Number };
                        steps.Add(skip);
                        branch.JumpTo = steps.Count;
                        end = Children(index);
                        Compile(body, index + 1, end, steps, labels);
                        index = end;
                        skip.JumpTo = steps.Count;
                    }
                    else branch.JumpTo = steps.Count;
                }
                else
                {
                    var step = Simple(row) ?? Command(row);
                    step.LineNumber = row.Number;
                    steps.Add(step);
                    index++;
                }
            }
        }

        private int Number(Row row, string text) => int.TryParse(text, out var number) && number > 0 ? number : throw Error(row, "expected a line number");

        private Step Command(Row row)
        {
            var text = row.Text;
            var words = text.Split(' ');
            switch (words[0])
            {
                case "->" when words.Length == 2: return new Step { Kind = StepKind.Jump, Label = words[1] };
                case "set" when words.Length == 2 && Fact.IsMatch(words[1]): return new Step { Kind = StepKind.Set, Id = words[1] };
                case "source" when words.Length == 2: return new Step { Kind = StepKind.Source, Id = words[1] };
                case "compare" when words.Length == 2: return new Step { Kind = StepKind.Compare, Id = words[1] };
                case "outcome" when words.Length == 4 && words[2] == "else": return new Step { Kind = StepKind.Outcome, Id = words[1], Label = words[3] };
                case "go" when words.Length == 2: return new Step { Kind = StepKind.Go, Id = words[1] };
                case "ring" when words.Length == 2: return new Step { Kind = StepKind.Ring, Line = Number(row, words[1]) };
                case "lamp" when words.Length == 3 && (words[2] == "on" || words[2] == "off" || words[2] == "blink"): return new Step { Kind = StepKind.Lamp, Line = Number(row, words[1]), Id = words[2] };
                case "run" when words.Length == 2: return new Step { Kind = StepKind.Run, Id = words[1] };
                case "note":
                    var fields = text.Split('|').Select(item => item.Trim()).ToArray();
                    var head = Regex.Match(fields[0], @"^note ([A-Z0-9-]+) (.+)$");
                    if (fields.Length != 3 || !head.Success) throw Error(row, "note needs an ID, a title, who said it and a text");
                    return new Step { Kind = StepKind.Note, Id = head.Groups[1].Value, Speaker = head.Groups[2].Value, Via = fields[1], Text = fields[2] };
            }
            switch (text)
            {
                case "end": return new Step { Kind = StepKind.End };
                case "end undone": return new Step { Kind = StepKind.End, LeavesUndone = true };
                case "clear": return new Step { Kind = StepKind.Clear };
                case "dial": return new Step { Kind = StepKind.Dial };
                case "stage": return new Step { Kind = StepKind.Stage };
                case "pause": return new Step { Kind = StepKind.Beat };
                case "next": return new Step { Kind = StepKind.Next };
                case "finish": return new Step { Kind = StepKind.Finish };
            }
            throw Error(row, "unknown instruction");
        }

        private static readonly HashSet<string> Commands = new HashSet<string> { "->", "set", "source", "compare", "outcome", "run", "note", "end", "stage", "pause", "next", "finish", "go", "ring", "connect", "listen", "lamp", "clear", "dial" };

        private Step Simple(Row row)
        {
            var text = row.Text;
            if (text.StartsWith("> ", StringComparison.Ordinal)) return new Step { Kind = StepKind.Narration, Text = text.Substring(2) };
            if (text.StartsWith("~ ", StringComparison.Ordinal))
            {
                var split = text.Substring(2).Split(new[] { " | " }, 2, StringSplitOptions.None);
                if (split.Length != 2) throw Error(row, "a sound needs a caption");
                return new Step { Kind = StepKind.Sound, Id = split[0], Text = split[1] };
            }
            if (Commands.Contains(text.Split(' ')[0])) return null;
            var match = SpokenLine.Match(text);
            if (!match.Success) return null;
            return new Step
            {
                Kind = StepKind.Line,
                Speaker = match.Groups[1].Value,
                Via = match.Groups[2].Success ? match.Groups[2].Value : null,
                Id = match.Groups[3].Success ? match.Groups[3].Value : null,
                Text = match.Groups[4].Value,
            };
        }
    }
}
