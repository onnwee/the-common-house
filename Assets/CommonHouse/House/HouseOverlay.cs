using System.Collections.Generic;
using System.Linq;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>Draws everything the director is presenting. It holds no story state of its own.</summary>
    [RequireComponent(typeof(HouseDirector))]
    public sealed class HouseOverlay : MonoBehaviour
    {
        [SerializeField] private InspectionController inspection;
        private HouseDirector director;
        private readonly Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        private float documentScroll;
        private Step scrolledFor;
        private Rect goalsPanel;

        // Camera clips are sheets of frames: columns, rows, frames per second.
        private static readonly Dictionary<string, (int Columns, int Rows, float Rate)> Clips = new Dictionary<string, (int, int, float)>
        {
            ["md-v01"] = (8, 6, 6f), ["md-v02"] = (8, 6, 6f),
        };

        public void Configure(InspectionController source) => inspection = source;

        private void Awake() => director = GetComponent<HouseDirector>();

        private static float W => Screen.width;
        private static float H => Screen.height;
        private static float Px(float size) => GameUi.Px(size);

        private void OnGUI()
        {
            if (director.State == null) { GameUi.Fill(new Rect(0f, 0f, W, H), Color.black); return; }
            GUI.depth = 0;
            // The pause menu owns the pointer while it is open.
            GUI.enabled = !director.Pause.IsOpen;
            var bare = director.Mode == HouseMode.Exploring && !director.Pause.IsOpen;
            if (bare) { DrawMarkers(); DrawTone(); DrawPrompt(); }
            if (director.Mode == HouseMode.Exploring || director.Mode == HouseMode.Scene) DrawGoals(bare ? 1f : 0f);
            if (director.Fade > 0f) GameUi.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, director.Fade));
            switch (director.Mode)
            {
                case HouseMode.Card: DrawCard(); break;
                case HouseMode.Picking: DrawPicking(); break;
                case HouseMode.Scene: DrawScene(); break;
                case HouseMode.Dial: DrawDial(); break;
                case HouseMode.Notebook: DrawNotebook(); break;
                case HouseMode.Ending: DrawEnding(); break;
            }
            if (director.Mode != HouseMode.Card && director.Mode != HouseMode.Ending) DrawNotice();
        }

        // ---- Walking about ------------------------------------------------------------------------

        private void DrawPrompt()
        {
            var centre = new Vector2(W / 2f, H / 2f);
            var prompt = inspection.CurrentWorldFocus != null ? inspection.CurrentWorldFocus.Prompt : string.Empty;
            var active = !string.IsNullOrEmpty(prompt);
            var size = Px(active ? 6 : 3);
            GameUi.Fill(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), active ? GameUi.Teal : new Color(1f, 1f, 1f, 0.5f));
            if (!active) return;
            var busy = prompt.EndsWith(" is busy", System.StringComparison.Ordinal);
            GameUi.Tag(new Vector2(centre.x, centre.y + Px(110)), busy ? prompt : Pad.Hints("[E]  " + prompt), GameUi.Style(20, Face.Bold, TextAnchor.UpperCenter), busy ? GameUi.Dim : GameUi.Bone);
        }

        private void DrawGoals(float strength)
        {
            if (strength <= 0f) return;
            var goals = director.State.Goals();
            if (goals.Count == 0) return;
            // Full strength when the goal is new, then quieter.
            var alpha = strength * Mathf.Lerp(1f, 0.8f, Mathf.Clamp01((director.GoalAge - 7f) / 2f));
            var x = Px(38);
            var width = Mathf.Min(Px(400) * GameSettings.TextScale, W * 0.45f);
            var next = goals[0].Role == SceneRole.Main;
            var rows = new List<(string Text, GUIStyle Style, Color Color)>
            {
                (next ? "NEXT" : "IF YOU LIKE", GameUi.Style(13, Face.Mono), next ? GameUi.Teal : GameUi.Yellow),
                (goals[0].Goal, GameUi.Style(20, Face.Bold), GameUi.Bone),
            };
            foreach (var goal in goals.Skip(1).Take(3)) rows.Add((goal.Goal, GameUi.Style(16), GameUi.Yellow));
            if (director.State.EpisodeNumber == 0) rows.Add((Pad.Hints("[H] Show me where   [N] Notebook   [Esc] Menu"), GameUi.Style(14, Face.Mono), GameUi.Dim));
            var heights = rows.Select(row => GameUi.Height(row.Text, width, row.Style) + Px(3)).ToArray();
            goalsPanel = new Rect(Px(20), Px(20), width + Px(32), heights.Sum() + Px(20));
            GameUi.Panel(goalsPanel, WithAlpha(rows[0].Color, alpha), 0.72f * alpha);
            var y = Px(30);
            for (var i = 0; i < rows.Count; i++)
            {
                GameUi.Text(new Rect(x, y, width, heights[i]), rows[i].Text, rows[i].Style, WithAlpha(rows[i].Color, alpha));
                y += heights[i];
            }
        }

        private void DrawMarkers()
        {
            var strength = GameSettings.AlwaysShowWay ? 1f : Mathf.Clamp01(director.WhereLeft);
            if (strength <= 0f || Event.current.type != EventType.Repaint) return;
            var first = true;
            foreach (var goal in director.State.Goals())
            {
                var target = director.WayTo(goal.Target);
                if (target == null) continue;
                // Something on another floor is marked at the door that leads there.
                var elsewhere = target.Id == goal.Target ? null : director.AllPlaces.First(item => item.Id == director.State.PlaceOf(goal.Target)).Title;
                DrawMarker(target.MarkerPoint, first && goal.Role == SceneRole.Main ? GameUi.Teal : GameUi.Yellow, strength, elsewhere);
                first = false;
            }
        }

        private void DrawMarker(Vector3 point, Color color, float strength, string elsewhere)
        {
            var screen = director.View.WorldToScreenPoint(point);
            var position = new Vector2(screen.x, H - screen.y);
            var margin = Px(46);
            if (screen.z < 0f)
            {
                // Behind the player: show the side to turn to, along the bottom edge.
                position = new Vector2(screen.x < W / 2f ? W - margin : margin, H - margin * 2f);
            }
            position = new Vector2(Mathf.Clamp(position.x, margin, W - margin), Mathf.Clamp(position.y, margin, H - margin * 2f));
            // Stay clear of the list of goals in the top left corner.
            if (position.x < goalsPanel.xMax + margin) position.y = Mathf.Max(position.y, goalsPanel.yMax + margin / 2f);
            var size = Px(9) * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 4f));
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, position);
            GameUi.Fill(new Rect(position.x - size - Px(2), position.y - size - Px(2), (size + Px(2)) * 2f, (size + Px(2)) * 2f), WithAlpha(GameUi.Ink, strength * 0.8f));
            GameUi.Fill(new Rect(position.x - size, position.y - size, size * 2f, size * 2f), WithAlpha(color, strength));
            GUI.matrix = matrix;
            var distance = Vector3.Distance(director.View.transform.position, point);
            GameUi.Tag(new Vector2(position.x, position.y + Px(18)), Mathf.RoundToInt(distance) + " m" + (elsewhere == null ? "" : ", for the " + char.ToLowerInvariant(elsewhere[0]) + elsewhere.Substring(1)), GameUi.Style(14, Face.Mono, TextAnchor.UpperCenter), color, strength);
        }

        /// <summary>The tone on the line as a row of bars, for anyone who cannot hear it get louder.</summary>
        private void DrawTone()
        {
            if (director.Tone < 0f) return;
            const int bars = 14;
            var rect = new Rect(W / 2f - Px(150), H - Px(84), Px(300), Px(56));
            GameUi.Panel(rect, GameUi.Yellow, 0.8f);
            GameUi.Text(new Rect(rect.x + Px(16), rect.y + Px(6), rect.width, GameUi.TextPx(18)), "TONE ON THE LINE", GameUi.Style(12, Face.Mono), GameUi.Yellow);
            for (var i = 0; i < bars; i++)
            {
                var lit = i < Mathf.CeilToInt(director.Tone * bars) && (i < Mathf.CeilToInt(director.Tone * bars) - 1 || Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.7f);
                var height = Px(6 + i);
                GameUi.Fill(new Rect(rect.x + Px(16) + i * Px(19), rect.yMax - Px(8) - height, Px(13), height), lit ? GameUi.Yellow : new Color(1f, 1f, 1f, 0.10f));
            }
        }

        private void DrawNotice()
        {
            var text = director.SaveProblem ?? director.Notice;
            // It would cover one of the two records.
            if (director.SaveProblem == null && director.Mode == HouseMode.Scene && director.Run?.Current.Kind == StepKind.Compare) return;
            if (text == null) return;
            var problem = director.SaveProblem != null;
            var alpha = problem ? 1f : Mathf.Clamp01(Mathf.Min(director.NoticeAge * 5f, (4f - director.NoticeAge) * 2f));
            var style = GameUi.Style(17);
            var width = Px(360);
            var height = GameUi.Height(text, width - Px(32), style) + Px(18);
            // Below the switchboard while it is up there.
            var rect = new Rect(W - width - Px(24), director.ShowsBoard ? Board.yMax + Px(12) : Px(24), width, height);
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GameUi.Panel(rect, problem ? GameUi.Pink : GameUi.Yellow);
            GameUi.Text(new Rect(rect.x + Px(18), rect.y + Px(9), width - Px(32), height), text, style, GameUi.Bone);
            GUI.color = previous;
        }

        // ---- Cards --------------------------------------------------------------------------------

        private void DrawCard()
        {
            var alpha = Mathf.Clamp01(director.CardTime * 1.4f);
            var episode = director.State.Episode;
            var width = Mathf.Min(Px(760), W - Px(80));
            var x = (W - width) / 2f;
            var y = H * 0.36f;
            GameUi.Text(new Rect(x, y - GameUi.TextPx(26), width, GameUi.TextPx(24)), (episode.Part ?? "The Common House").ToUpperInvariant(), GameUi.Style(15, Face.Mono), WithAlpha(GameUi.Teal, alpha));
            var title = GameUi.Style(44, Face.Bold);
            var height = GameUi.Height(episode.Heading, width, title);
            GameUi.Text(new Rect(x, y, width, height), episode.Heading, title, WithAlpha(GameUi.Bone, alpha));
            y += height + Px(14);
            GameUi.Fill(new Rect(x, y, Px(70) * alpha, Px(3)), GameUi.Pink);
            y += Px(18);
            GameUi.Text(new Rect(x, y, width, H), episode.Card, GameUi.Style(23), WithAlpha(GameUi.Dim, Mathf.Clamp01((director.CardTime - 0.5f) * 1.4f)));
            if (director.CardTime < 1.2f) return;
            GameUi.Text(new Rect(x, H * 0.80f, width, GameUi.TextPx(30)), GameUi.Hint(("E", "Begin")), GameUi.Style(16, Face.Mono), GameUi.Dim);
            if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Tick(new HouseInput { Accept = true }, 0f);
        }

        private void DrawEnding()
        {
            var time = director.CardTime;
            var width = Mathf.Min(Px(820), W - Px(80));
            var x = (W - width) / 2f;
            var y = Px(56);
            GameUi.Text(new Rect(x, y, width, GameUi.TextPx(50)), "The Common House", GameUi.Style(40, Face.Bold), WithAlpha(GameUi.Bone, Mathf.Clamp01(time)));
            y += GameUi.TextPx(60);
            GameUi.Text(new Rect(x, y, width, GameUi.TextPx(24)), "WHAT THE HOUSE REMEMBERS", GameUi.Style(14, Face.Mono), WithAlpha(GameUi.Teal, Mathf.Clamp01(time - 0.6f)));
            y += GameUi.TextPx(26);
            var style = GameUi.Style(18);
            var outcomes = director.State.ChosenOutcomes.ToArray();
            var last = GameUi.Style(20);
            var small = GameUi.Style(15);
            var farewell = Farewell(director.State);
            var credits = "You stayed on the line for " + Calls(director.State) + ", and you know about " + director.State.KnownThings.Count() + " of the " + director.State.Season.Things.Count() + " things in the building.\n\nA SUBCULT game. Surfaces and furniture from Poly Haven. Characters built with MakeHuman. Movement from Mixamo. Lettering in Barlow and Share Tech Mono.";
            var farewellHeight = GameUi.Height(farewell, width, last);
            var creditsHeight = GameUi.Height(credits, width, small);
            var end = time - 1.5f - outcomes.Length * 0.35f;
            // What does not fit at a large text size rolls up once the list has been there for a moment.
            var area = new Rect(0f, y, W, H - y - Px(28));
            var rows = outcomes.Select(outcome => Mathf.Max(GameUi.TextPx(27), GameUi.Height(outcome.Title, width * 0.56f, style) + Px(4))).ToArray();
            var needed = rows.Sum() + Px(22) + farewellHeight + Px(20) + creditsHeight;
            GUI.BeginGroup(area);
            y = -Mathf.Max(0f, needed - area.height) * Mathf.SmoothStep(0f, 1f, (end - 3f) / 4f);
            for (var index = 0; index < outcomes.Length; index++)
            {
                var alpha = Mathf.Clamp01(time - 1f - index * 0.35f);
                GameUi.Text(new Rect(x, y, width * 0.42f, rows[index]), director.State.Season.EpisodeOf(outcomes[index]).Title, style, WithAlpha(GameUi.Dim, alpha));
                GameUi.Text(new Rect(x + width * 0.44f, y, width * 0.56f, rows[index]), outcomes[index].Title, style, WithAlpha(GameUi.Bone, alpha));
                y += rows[index];
            }
            y += Px(22);
            GameUi.Text(new Rect(x, y, width, farewellHeight), farewell, last, WithAlpha(GameUi.Bone, Mathf.Clamp01(end)));
            y += farewellHeight + Px(20);
            GameUi.Text(new Rect(x, y, width, creditsHeight), credits, small, WithAlpha(GameUi.Dim, Mathf.Clamp01(end)));
            GUI.EndGroup();
            if (time > 1.5f) GameUi.Text(new Rect(x, Px(66), width, GameUi.TextPx(30)), GameUi.Hint(("E", "Back to the title")), GameUi.Style(15, Face.Mono, TextAnchor.UpperRight), GameUi.Dim);
            if (time > 1.5f && GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Tick(new HouseInput { Accept = true }, 0f);
        }

        private static string Calls(SeasonState state) => state.Count("HEARD") == 0 ? "none of the calls" : state.Fill("{HEARD:call}");

        private static string Farewell(SeasonState state)
        {
            if (state.Has("CC-O01")) return "The board is dark. Everybody on it is out in the daylight, finding out how near they were.";
            return state.Has("CC-O02") ? "It is still dark, and there is somebody on every line. You are on again on Tuesday."
                : "The lines are open, and nobody is on them. There is a pen beside the book, and the book is turned to face the door.";
        }

        // ---- Scenes -------------------------------------------------------------------------------

        private void DrawPicking()
        {
            var rect = LowerPanel(OptionsHeight(director.Choices.Select(scene => scene.Prompt)) + GameUi.TextPx(30), GameUi.Teal);
            var y = rect.y + Px(16);
            GameUi.Text(new Rect(rect.x + Px(24), y, rect.width, GameUi.TextPx(26)), "There is more than one thing to do here.", GameUi.Style(17), GameUi.Dim);
            var picked = DrawOptions(rect, y + GameUi.TextPx(28), director.Choices.Select(scene => scene.Prompt));
            Footer(rect, GameUi.Hint(("1-9", "Choose"), ("Esc", "Leave")));
            if (picked >= 0) director.Tick(new HouseInput { Number = picked + 1 }, 0f);
        }

        private void DrawScene()
        {
            var run = director.Run;
            if (run == null || run.IsOver || director.Fade > 0.95f) return;
            if (director.ShowsLog) { DrawLog(); return; }
            if (director.ShowsBoard) DrawBoard();
            switch (run.Current.Kind)
            {
                case StepKind.Beat:
                case StepKind.Go:
                case StepKind.Stage: return;
                case StepKind.Ring: DrawRing(); return;
                case StepKind.Connect: DrawConnect(); return;
                case StepKind.Listen: DrawListen(); return;
                case StepKind.Choice: DrawChoice(); return;
                case StepKind.Source: DrawSource(); return;
                case StepKind.Compare: DrawCompare(); return;
                case StepKind.Outcome: DrawOutcome(); return;
                case StepKind.Note: DrawNote(run.Current); return;
                default: DrawLine(run.Current); return;
            }
        }

        private void DrawLine(Step step)
        {
            var body = LineStyle(step);
            var width = PanelWidth - Px(48);
            var rect = LowerPanel(Mathf.Max(GameUi.TextPx(84), GameUi.Height(step.Text, width, body)) + GameUi.TextPx(26), Accent(step));
            var y = rect.y + Px(14);
            if (step.Kind != StepKind.Narration)
            {
                Speaker(step, new Rect(rect.x + Px(24), y, width, GameUi.TextPx(24)));
                y += GameUi.TextPx(27);
            }
            GameUi.Text(new Rect(rect.x + Px(24), y, width, rect.height), Written(step.Text), body, step.Kind == StepKind.Line ? GameUi.Bone : new Color(0.78f, 0.82f, 0.82f));
            var done = director.LettersShown >= step.Text.Length;
            Footer(rect, GameUi.Hint(("E", done ? "Go on" : "Show it all"), ("L", "What was said"), ("Esc", "Menu")));
            if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Continue();
        }

        private void DrawChoice()
        {
            var run = director.Run;
            var lead = run.Current.Text;
            var last = run.Heard.LastOrDefault();
            var lines = run.Options.Select(option => option.Text).ToArray();
            var width = PanelWidth - Px(48);
            var small = GameUi.Style(17);
            var context = last == null || last.Kind == StepKind.Sound ? null : HouseNotebook.Line(last);
            var top = (context == null ? 0f : GameUi.Height(context, width, small) + Px(8)) + (string.IsNullOrEmpty(lead) ? 0f : GameUi.Height(lead, width, small) + Px(8));
            var rect = LowerPanel(OptionsHeight(lines) + top, GameUi.Pink);
            var y = rect.y + Px(16);
            foreach (var (text, color) in new[] { (context, GameUi.Dim), (lead, new Color(0.78f, 0.82f, 0.82f)) })
            {
                if (string.IsNullOrEmpty(text)) continue;
                var height = GameUi.Height(text, width, small);
                GameUi.Text(new Rect(rect.x + Px(24), y, width, height), text, small, color);
                y += height + Px(8);
            }
            var picked = DrawOptions(rect, y, lines, GameUi.Pink);
            Footer(rect, GameUi.Hint(("1-9", "Say it"), ("L", "What was said"), ("Esc", "Menu")));
            if (picked >= 0) director.Choose(picked);
        }

        // ---- The night desk ------------------------------------------------------------------------

        private static Rect Board => new Rect((W - Px(1060)) / 2f, Px(20), Px(1060), Px(206));

        /// <summary>Where a line's hole is on the drawn board.</summary>
        private static Vector2 Hole(int line) => new Vector2(Board.x + Px(63) + (line - 1) % 10 * Px(104), Board.y + Px(52) + (line - 1) / 10 * Px(94));

        private void DrawBoard()
        {
            GameUi.Shade(Board, 0.94f);
            GameUi.Fill(new Rect(Board.x, Board.y, Board.width, Px(4)), new Color(0.62f, 0.46f, 0.24f));
            var choosing = director.Run.Current.Kind == StepKind.Connect;
            var cards = director.State.LineCards();
            for (var line = 1; line <= Switchboard.LineCount; line++)
            {
                var hole = Hole(line);
                var cell = new Rect(hole.x - Px(50), hole.y - Px(42), Px(100), Px(90));
                var chosen = choosing && director.Selected == line;
                if (chosen) GameUi.Fill(cell, WithAlpha(GameUi.Teal, 0.22f));
                var state = director.State.Board[line];
                var lit = state == LampState.On || state == LampState.Blinking && HouseBoard.BlinkOn;
                var lamp = line == 14 ? new Color(1f, 0.72f, 0.24f) : new Color(1f, 0.93f, 0.72f);
                if (lit) Dot(hole + new Vector2(0f, -Px(26)), Px(13), WithAlpha(lamp, 0.28f));
                Dot(hole + new Vector2(0f, -Px(26)), Px(7), lit ? lamp : new Color(0.20f, 0.19f, 0.16f));
                Dot(hole, Px(10), new Color(0.70f, 0.56f, 0.30f));
                Dot(hole, Px(5.5f), Color.black);
                GameUi.Text(new Rect(cell.x + Px(5), cell.y + Px(2), Px(40), GameUi.TextPx(16)), line.ToString(), GameUi.Style(12, Face.Mono), chosen ? GameUi.Teal : GameUi.Dim);
                var card = cards.FirstOrDefault(item => item.Number == line);
                if (card != null) GameUi.Text(new Rect(cell.x, hole.y + Px(14), cell.width, Px(34)), card.Name, Fitted(card.Name, cell.width), chosen ? Color.white : GameUi.Bone);
                if (choosing && GUI.enabled && GameUi.Clicked(cell)) { if (chosen) director.Plug(line); else director.Point(line); }
            }
            if (Event.current.type != EventType.Repaint) return;
            foreach (var (from, to) in director.State.Board.Cords) Cord(Hole(from), Hole(to), new Color(0.72f, 0.24f, 0.22f));
            // The caller's cord follows the player's choice.
            if (choosing && director.Selected != director.Run.Current.Line) Cord(Hole(director.Run.Current.Line), Hole(director.Selected) + new Vector2(0f, Px(5)), WithAlpha(GameUi.Teal, 0.65f));
        }

        private static GUIStyle Fitted(string text, float width)
        {
            var size = 12f;
            GUIStyle style;
            // The text size setting must not push names out of their cells.
            while (true)
            {
                style = GameUi.Style(size / GameSettings.TextScale, Face.Body, TextAnchor.UpperCenter);
                if (size <= 9f || GameUi.Height(text, width, style) <= Px(34)) return style;
                size -= 1f;
            }
        }

        private static Texture2D disc;

        private static void Dot(Vector2 centre, float radius, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (disc == null)
            {
                const int size = 64;
                disc = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    disc.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f))));
                disc.Apply(false, true);
            }
            GameUi.Fill(new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f), color, disc);
        }

        private static void Cord(Vector2 from, Vector2 to, Color color)
        {
            var sag = (from + to) / 2f + new Vector2(0f, Px(40) + Vector2.Distance(from, to) * 0.12f);
            var last = from;
            const int parts = 16;
            for (var i = 1; i <= parts; i++)
            {
                var t = i / (float)parts;
                var next = (1f - t) * (1f - t) * from + 2f * t * (1f - t) * sag + t * t * to;
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(next.y - last.y, next.x - last.x) * Mathf.Rad2Deg, last);
                GameUi.Fill(new Rect(last.x, last.y - Px(2), Vector2.Distance(last, next) + 1f, Px(4)), color);
                GUI.matrix = matrix;
                last = next;
            }
        }

        private void DrawRing()
        {
            var line = director.Run.Current.Line;
            var card = director.State.LineCards().FirstOrDefault(item => item.Number == line);
            Said("LINE " + line + " IS RINGING", card == null ? "There is no card for it." : card.Name + ". " + card.Text, GameUi.Yellow, GameUi.Hint(("E", "Plug in and answer")));
            if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Answer();
        }

        private void DrawConnect()
        {
            var card = director.State.LineCards().FirstOrDefault(item => item.Number == director.Selected);
            Said("LINE " + director.Selected + (card == null ? "" : ", " + card.Name.ToUpperInvariant()), card == null ? "There is no card for it." : card.Text, GameUi.Teal,
                GameUi.Hint(("Arrows or 1-20", "Choose a line"), ("E", "Put them through"), ("L", "What was said")));
        }

        /// <summary>What the caller last said, above a heading and a line about it.</summary>
        private void Said(string heading, string text, Color accent, string hints)
        {
            var width = PanelWidth - Px(48);
            var said = director.Run.Heard.LastOrDefault(step => step.Kind == StepKind.Line);
            var words = director.Run.Current.Kind == StepKind.Ring || said == null ? null : HouseNotebook.Line(said);
            var body = GameUi.Style(20);
            var first = words == null ? 0f : GameUi.Height(words, width, body) + Px(12);
            var rect = LowerPanel(first + GameUi.TextPx(24) + GameUi.Height(text, width, body), accent);
            var y = rect.y + Px(14);
            if (words != null) GameUi.Text(new Rect(rect.x + Px(24), y, width, first), words, body, GameUi.Bone);
            y += first;
            GameUi.Text(new Rect(rect.x + Px(24), y, width, GameUi.TextPx(20)), heading, GameUi.Style(14, Face.Mono), accent);
            y += GameUi.TextPx(22);
            GameUi.Text(new Rect(rect.x + Px(24), y, width, rect.height), text, body, GameUi.Dim);
            Footer(rect, hints);
        }

        private void DrawListen()
        {
            var options = new[] { "Take your hand off the key.", "Stay on the line." };
            var rect = LowerPanel(OptionsHeight(options) + GameUi.TextPx(30), GameUi.Pink);
            var y = rect.y + Px(16);
            GameUi.Text(new Rect(rect.x + Px(24), y, rect.width, GameUi.TextPx(26)), "They are through. They cannot tell if you are still there.", GameUi.Style(17), GameUi.Dim);
            var picked = DrawOptions(rect, y + GameUi.TextPx(28), options, GameUi.Pink);
            Footer(rect, GameUi.Hint(("1-2", "Choose"), ("L", "What was said"), ("Esc", "Menu")));
            if (picked >= 0) director.Hold(picked == 1);
        }

        // ---- The radio dial ------------------------------------------------------------------------

        private void DrawDial()
        {
            var tuned = director.Reception > 0.5f ? director.Tuned : null;
            var rect = LowerPanel(GameUi.TextPx(56) + Px(96), GameUi.Yellow);
            var x = rect.x + Px(40);
            var width = rect.width - Px(80);
            var y = rect.y + Px(16);
            GameUi.Text(new Rect(x, y, width, GameUi.TextPx(34)), tuned != null ? tuned.Title : director.Reception > 0f ? "Somebody, under the hiss" : "Hiss", GameUi.Style(24, Face.Bold), WithAlpha(tuned != null ? GameUi.Bone : GameUi.Dim, 0.55f + 0.45f * director.Reception));
            GameUi.Text(new Rect(x, y, width, GameUi.TextPx(34)), director.Frequency.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), GameUi.Style(24, Face.Mono, TextAnchor.UpperRight), GameUi.Yellow);
            y += GameUi.TextPx(44);
            float At(float frequency) => x + width * Mathf.InverseLerp(HouseDirector.LowestFrequency, HouseDirector.HighestFrequency, frequency);
            for (var step = 0; step <= 41; step++)
            {
                var frequency = HouseDirector.LowestFrequency + step * 0.5f;
                var whole = step % 2 == 1;
                GameUi.Fill(new Rect(At(frequency), y, Px(1.5f), Px(whole ? 18 : 10)), WithAlpha(GameUi.Bone, whole ? 0.6f : 0.3f));
                if (whole && Mathf.RoundToInt(frequency) % 4 == 0) GameUi.Text(new Rect(At(frequency) - Px(30), y + Px(20), Px(60), GameUi.TextPx(18)), Mathf.RoundToInt(frequency).ToString(), GameUi.Style(12, Face.Mono, TextAnchor.UpperCenter), GameUi.Dim);
            }
            // A station somebody has listened to is marked in pencil.
            foreach (var station in director.State.Season.House.Scenes.Where(scene => scene.Role == SceneRole.Program && director.State.Has(scene.Id)).GroupBy(scene => scene.Frequency))
                Dot(new Vector2(At(station.Key), y - Px(7)), Px(3.5f), GameUi.Teal);
            GameUi.Fill(new Rect(At(director.Frequency) - Px(1.5f), y - Px(4), Px(3), Px(44)), GameUi.Pink);
            Footer(rect, tuned != null ? GameUi.Hint(("A/D", "Turn the dial"), ("W/S", "Next station"), ("E", "Listen"), ("Esc", "Leave it"))
                : GameUi.Hint(("A/D", "Turn the dial"), ("W/S", "Next station"), ("Esc", "Leave it")));
            var band = new Rect(x, y - Px(14), width, Px(60));
            if (GUI.enabled && Event.current.type == EventType.MouseDrag && band.Contains(Event.current.mousePosition) || GameUi.Clicked(band))
                director.SetFrequency(Mathf.Lerp(HouseDirector.LowestFrequency, HouseDirector.HighestFrequency, (Event.current.mousePosition.x - x) / width));
            else if (tuned != null && GameUi.Clicked(new Rect(rect.x, rect.y, rect.width, y - Px(16) - rect.y))) director.Tick(new HouseInput { Accept = true }, 0f);
        }

        // ---- Records -------------------------------------------------------------------------------

        private void DrawNote(Step step)
        {
            var width = Mathf.Min(Px(640) * GameSettings.TextScale, W - Px(80));
            var body = GameUi.Style(21);
            var inner = width - Px(56);
            var head = GameUi.Style(24, Face.Bold);
            var headHeight = GameUi.Height(step.Speaker, inner, head);
            var height = GameUi.Height(step.Text, inner, body) + headHeight + GameUi.TextPx(76);
            var rect = new Rect((W - width) / 2f, (H - height) / 2f, width, height);
            GameUi.Panel(rect, GameUi.Yellow, 0.96f);
            var y = rect.y + Px(18);
            GameUi.Text(new Rect(rect.x + Px(28), y, inner, GameUi.TextPx(20)), step.Via.ToUpperInvariant(), GameUi.Style(13, Face.Mono), GameUi.Yellow);
            y += GameUi.TextPx(22);
            GameUi.Text(new Rect(rect.x + Px(28), y, inner, headHeight), step.Speaker, head, GameUi.Bone);
            y += headHeight + Px(8);
            GameUi.Text(new Rect(rect.x + Px(28), y, inner, height), Written(step.Text), body, GameUi.Bone);
            Footer(rect, GameUi.Hint(("E", "Go on")) + "    You will remember this.");
            if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Continue();
        }

        private void DrawSource()
        {
            var run = director.Run;
            var source = run.Source;
            var style = GameUi.Style(19);
            var full = GamePanelWidth - Px(60);
            var limit = "What this does not show: " + source.Limit;
            // Without a picture the panel is as tall as the finished record needs.
            var needed = source.Steps.Select(HouseNotebook.Line).Append(limit).Sum(text => GameUi.Height(text, full - Px(12), style) + Px(10));
            var kind = (source.Tag ?? "Record").ToUpperInvariant();
            var small = GameUi.Style(13, Face.Mono);
            var kindHeight = Mathf.Max(GameUi.TextPx(20), GameUi.Height(kind, full, small));
            var rect = GamePanel(GameUi.Yellow, source.Image == null ? needed + Px(80) + GameUi.TextPx(70) + kindHeight : float.MaxValue);
            var x = rect.x + Px(30);
            var y = rect.y + Px(22);
            GameUi.Text(new Rect(x, y, full, kindHeight), kind, small, GameUi.Yellow);
            y += kindHeight;
            var head = GameUi.Style(28, Face.Bold);
            var headHeight = GameUi.Height(source.Title, full, head);
            GameUi.Text(new Rect(x, y, full, headHeight), source.Title, head, GameUi.Bone);
            y += headHeight + Px(12);
            var bottom = rect.yMax - Px(20) - GameUi.TextPx(24);
            var textX = x;
            var textWidth = full;
            if (source.Image != null)
            {
                var imageWidth = full * 0.46f;
                DrawImage(source.Image, new Rect(x, y, imageWidth, bottom - y - Px(8)));
                textX += imageWidth + Px(26);
                textWidth -= imageWidth + Px(26);
            }
            var lines = new List<(string Text, Color Color)>();
            for (var i = 0; i < run.SourceStepsShown; i++)
            {
                var step = source.Steps[i];
                var current = run.SourceStep == step;
                var text = HouseNotebook.Line(step);
                if (current && director.LettersShown < step.Text.Length) text = text.Substring(0, text.Length - step.Text.Length + director.LettersShown);
                lines.Add((text, current ? GameUi.Bone : new Color(0.72f, 0.74f, 0.71f)));
            }
            var finished = run.SourceStep == null;
            if (finished) lines.Add((limit, GameUi.Teal));
            Lines(new Rect(textX, y, textWidth, bottom - y - Px(8)), lines, style, run.Current);
            Footer(rect, finished ? GameUi.Hint(("E", "Keep it in your notebook"), ("R", "Again"), ("Esc", "Leave it")) : GameUi.Hint(("E", "Go on"), ("Esc", "Menu")));
            if (!GUI.enabled) return;
            if (finished)
            {
                if (Button(new Rect(rect.xMax - Px(30) - Px(210), bottom - Px(6), Px(210), GameUi.TextPx(30)), "Keep it")) director.Keep();
            }
            else if (GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Continue();
        }

        private void DrawCompare()
        {
            var run = director.Run;
            var rect = GamePanel(GameUi.Teal);
            var x = rect.x + Px(30);
            var y = rect.y + Px(20);
            var full = rect.width - Px(60);
            GameUi.Text(new Rect(x, y, full, GameUi.TextPx(20)), "TWO RECORDS SIDE BY SIDE", GameUi.Style(13, Face.Mono), GameUi.Teal);
            y += GameUi.TextPx(24);
            var question = run.Question;
            var style = GameUi.Style(18);
            // The lower part is measured first, and the records take what is left.
            float lower;
            string[] options = null;
            var footer = rect.yMax - Px(20) - GameUi.TextPx(24);
            if (question == null) lower = GameUi.Height("Together they show: " + run.Comparison.Shows, full, style) + GameUi.Height("Still open: " + run.Comparison.Open, full, style) + Px(24);
            else
            {
                options = question.Statements.Select(item => item.Text).ToArray();
                lower = GameUi.Height(question.Text, full, GameUi.Style(20, Face.Bold)) + Px(12)
                    + (run.Answer != null ? GameUi.Height(run.Answer.Text, full, style) + GameUi.Height(run.Answer.Response, full, style) + Px(22) : options.Sum(item => GameUi.RowHeight(item, full, GameUi.Style(19), true) + Px(4)));
            }
            var recordsHeight = Mathf.Max(GameUi.TextPx(120), footer - y - lower - Px(20));
            var column = (full - Px(24)) / 2f;
            var records = new[] { run.Comparison.FirstSourceId, run.Comparison.SecondSourceId }.Select(id => director.State.Season.Source(id)).ToArray();
            var titles = GameUi.Style(18, Face.Bold);
            var titleHeight = records.Max(source => GameUi.Height(source.Title, column - Px(24), titles)) + Px(4);
            if (scrolledFor != run.Current) { scrolledFor = run.Current; documentScroll = 0f; }
            documentScroll += Scrolled();
            var furthest = 0f;
            foreach (var (source, index) in records.Select((source, index) => (source, index)))
            {
                var box = new Rect(x + index * (column + Px(24)), y, column, recordsHeight);
                GameUi.Fill(box, new Color(1f, 1f, 1f, 0.05f));
                GameUi.Text(new Rect(box.x + Px(12), box.y + Px(8), column - Px(24), titleHeight), source.Title, titles, GameUi.Yellow);
                var text = string.Join("\n\n", source.Steps.Select(HouseNotebook.Line));
                var inner = new Rect(box.x + Px(12), box.y + Px(8) + titleHeight, column - Px(24), box.height - Px(16) - titleHeight);
                // Long records shrink a little, because comparing needs both in view at once. The rest scrolls.
                var size = 17f;
                while (size > 14f && GameUi.Height(text, inner.width - Px(12), GameUi.Style(size)) > inner.height) size -= 1f;
                var content = GameUi.Height(text, inner.width - Px(12), GameUi.Style(size));
                var offset = Mathf.Min(documentScroll, Mathf.Max(0f, content - inner.height));
                furthest = Mathf.Max(furthest, content - inner.height);
                GUI.BeginGroup(inner);
                GameUi.Text(new Rect(0f, -offset, inner.width - Px(12), content), text, GameUi.Style(size), GameUi.Bone);
                GUI.EndGroup();
                ScrollBar(inner, content, offset);
            }
            documentScroll = Mathf.Clamp(documentScroll, 0f, furthest);
            var more = furthest > 1f ? "   " + GameUi.Hint(("PgUp/PgDn", "Read more")) : "";
            y += recordsHeight + Px(16);
            if (question == null)
            {
                var shows = "Together they show: " + run.Comparison.Shows;
                GameUi.Text(new Rect(x, y, full, H), shows, style, GameUi.Bone);
                y += GameUi.Height(shows, full, style) + Px(10);
                GameUi.Text(new Rect(x, y, full, H), "Still open: " + run.Comparison.Open, style, GameUi.Teal);
                Footer(rect, GameUi.Hint(("E", "Keep this"), ("Esc", "Menu")) + more);
                if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Continue();
                return;
            }
            var ask = GameUi.Style(20, Face.Bold);
            GameUi.Text(new Rect(x, y, full, H), question.Text, ask, GameUi.Bone);
            y += GameUi.Height(question.Text, full, ask) + Px(12);
            if (run.Answer != null)
            {
                GameUi.Text(new Rect(x, y, full, H), run.Answer.Text, style, GameUi.Dim);
                y += GameUi.Height(run.Answer.Text, full, style) + Px(10);
                GameUi.Text(new Rect(x, y, full, H), Written(run.Answer.Response), style, run.Answer.Supported ? GameUi.Teal : GameUi.Yellow);
                Footer(rect, GameUi.Hint(("E", run.Answer.Supported ? "Go on" : "Look again"), ("Esc", "Menu")) + more);
                if (GUI.enabled && GameUi.Clicked(new Rect(0f, 0f, W, H))) director.Continue();
                return;
            }
            var picked = DrawRows(new Rect(x, y, full, H), options, GameUi.Teal);
            Footer(rect, GameUi.Hint(("1-9", "Suggest it"), ("Esc", "Menu")) + more);
            if (picked >= 0) director.Suggest(picked);
        }

        private void DrawOutcome()
        {
            var outcome = director.Run.Outcome;
            var width = Mathf.Min(Px(720) * Mathf.Lerp(1f, GameSettings.TextScale, 0.5f), W - Px(60));
            var inner = width - Px(64);
            var style = GameUi.Style(20);
            var label = GameUi.Style(13, Face.Mono);
            var parts = new[] { ("WHO RECEIVES IT", outcome.To), ("WHAT IS SENT", outcome.Sends), ("OUTSIDE THE HOUSE", outcome.Outside) };
            var head = GameUi.Style(28, Face.Bold);
            var height = GameUi.TextPx(46) + GameUi.Height(outcome.Title, inner, head) + GameUi.Height(outcome.Act, inner, style) + Px(30)
                + parts.Sum(part => GameUi.TextPx(20) + GameUi.Height(part.Item2, inner, style) + Px(12)) + GameUi.TextPx(40);
            var rect = new Rect((W - width) / 2f, Mathf.Max(Px(16), (H - height) / 2f), width, height);
            GameUi.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.45f));
            GameUi.Panel(rect, GameUi.Pink, 0.97f);
            var x = rect.x + Px(32);
            var y = rect.y + Px(20);
            GameUi.Text(new Rect(x, y, inner, GameUi.TextPx(20)), "BEFORE YOU DO THIS", label, GameUi.Pink);
            y += GameUi.TextPx(20);
            GameUi.Text(new Rect(x, y, inner, H), outcome.Title, head, GameUi.Bone);
            y += GameUi.Height(outcome.Title, inner, head) + Px(6);
            GameUi.Text(new Rect(x, y, inner, H), outcome.Act, style, GameUi.Bone);
            y += GameUi.Height(outcome.Act, inner, style) + Px(16);
            foreach (var (name, text) in parts)
            {
                GameUi.Text(new Rect(x, y, inner, GameUi.TextPx(20)), name, label, GameUi.Yellow);
                y += GameUi.TextPx(18);
                GameUi.Text(new Rect(x, y, inner, H), text, style, GameUi.Bone);
                y += GameUi.Height(text, inner, style) + Px(12);
            }
            Footer(rect, GameUi.Hint(("E", "Do it"), ("Esc", "Not yet")));
            if (!GUI.enabled) return;
            if (Button(new Rect(rect.xMax - Px(32) - Px(230), rect.yMax - Px(14) - GameUi.TextPx(32), Px(110), GameUi.TextPx(30)), "Do it")) director.Confirm();
            else if (Button(new Rect(rect.xMax - Px(32) - Px(110), rect.yMax - Px(14) - GameUi.TextPx(32), Px(110), GameUi.TextPx(30)), "Not yet")) director.Leave();
        }

        private void DrawLog()
        {
            var rect = GamePanel(GameUi.Dim);
            var x = rect.x + Px(30);
            var y = rect.y + Px(22);
            GameUi.Text(new Rect(x, y, rect.width, GameUi.TextPx(36)), "What was said", GameUi.Style(28, Face.Bold), GameUi.Bone);
            y += GameUi.TextPx(42);
            var lines = director.Run.Heard.Select(step => (HouseNotebook.Line(step), step.Kind == StepKind.Line ? GameUi.Bone : GameUi.Dim)).ToList();
            Lines(new Rect(x, y, rect.width - Px(60), rect.yMax - y - Px(26) - GameUi.TextPx(24)), lines, GameUi.Style(18), null);
            Footer(rect, GameUi.Hint(("L", "Back")));
        }

        // ---- Notebook -----------------------------------------------------------------------------

        private void DrawNotebook()
        {
            var book = director.Notebook;
            GameUi.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.4f));
            var rect = GamePanel(GameUi.Yellow);
            var x = rect.x + Px(30);
            var y = rect.y + Px(22);
            var tabs = GameUi.Style(20, Face.Bold);
            var tabX = x;
            for (var i = 0; i < HouseNotebook.Sections.Length; i++)
            {
                var width = tabs.CalcSize(new GUIContent(HouseNotebook.Sections[i])).x;
                var tab = new Rect(tabX, y, width, GameUi.TextPx(28));
                // A little wider than the words, or rounding wraps the last one.
                GameUi.Text(new Rect(tabX, y, width + Px(12), tab.height), HouseNotebook.Sections[i], tabs, i == book.Section ? GameUi.Yellow : GameUi.Dim);
                if (i == book.Section) GameUi.Fill(new Rect(tabX, y + GameUi.TextPx(27), width, Px(2)), GameUi.Yellow);
                if (GUI.enabled && GameUi.Clicked(tab)) { book.Show(i); return; }
                tabX += width + Px(28);
            }
            y += GameUi.TextPx(44);
            var bottom = rect.yMax - Px(24) - GameUi.TextPx(24);
            Footer(rect, GameUi.Hint(("A/D", "Section"), ("W/S", "Entry"), ("PgUp/PgDn", "Scroll"), ("N", "Close")));
            if (book.Entries.Count == 0) { GameUi.Text(new Rect(x, y, rect.width - Px(60), H), book.EmptyText, GameUi.Style(19), GameUi.Dim); return; }
            var listWidth = (rect.width - Px(60)) * 0.36f;
            var list = new Rect(x, y, listWidth, bottom - y);
            var rowStyle = GameUi.Style(17);
            // Keep the chosen entry in view when the list is longer than the page.
            var heights = book.Entries.Select(entry => GameUi.RowHeight(entry.Title, listWidth, rowStyle, false) + Px(4)).ToArray();
            var offset = Mathf.Max(0f, heights.Take(book.Selected + 1).Sum() - list.height);
            GUI.BeginGroup(list);
            var rowY = -offset;
            for (var i = 0; i < book.Entries.Count; i++)
            {
                if (GameUi.Row(new Rect(0f, rowY, listWidth, heights[i] - Px(4)), book.Entries[i].Title, i == book.Selected, out _, rowStyle, GameUi.Yellow)) book.Select(i);
                rowY += heights[i];
            }
            GUI.EndGroup();
            var chosen = book.Entries[book.Selected];
            var detailX = x + listWidth + Px(28);
            var detailWidth = rect.width - Px(60) - listWidth - Px(28);
            var tag = GameUi.Style(13, Face.Mono);
            var tagHeight = GameUi.Height(chosen.Tag.ToUpperInvariant(), detailWidth, tag);
            GameUi.Text(new Rect(detailX, y, detailWidth, tagHeight), chosen.Tag.ToUpperInvariant(), tag, GameUi.Yellow);
            y += tagHeight + Px(6);
            var head = GameUi.Style(24, Face.Bold);
            var headHeight = GameUi.Height(chosen.Title, detailWidth, head);
            GameUi.Text(new Rect(detailX, y, detailWidth, headHeight), chosen.Title, head, GameUi.Bone);
            y += headHeight + Px(10);
            if (chosen.Image != null)
            {
                var imageHeight = (bottom - y) * 0.42f;
                DrawImage(chosen.Image, new Rect(detailX, y, detailWidth, imageHeight));
                y += imageHeight + Px(12);
            }
            var body = GameUi.Style(18);
            var view = new Rect(detailX, y, detailWidth, bottom - y);
            var content = GameUi.Height(chosen.Body, detailWidth - Px(12), body);
            book.Scroll = Mathf.Clamp(book.Scroll, 0f, Mathf.Max(0f, content - view.height));
            GUI.BeginGroup(view);
            GameUi.Text(new Rect(0f, -book.Scroll, detailWidth - Px(12), content), chosen.Body, body, GameUi.Bone);
            GUI.EndGroup();
            ScrollBar(view, content, book.Scroll);
        }

        // ---- Pieces -------------------------------------------------------------------------------

        private static float PanelWidth => Mathf.Min(Px(980), W - Px(48));

        /// <summary>The dialogue panel, grown upwards from the bottom of the screen.</summary>
        private static Rect LowerPanel(float content, Color accent)
        {
            var height = content + Px(34) + GameUi.TextPx(24);
            var rect = new Rect((W - PanelWidth) / 2f, H - height - Px(28), PanelWidth, height);
            GameUi.Panel(rect, accent);
            return rect;
        }

        private static float GamePanelWidth => Mathf.Min(Px(1140), W - Px(60));

        private static Rect GamePanel(Color accent, float height = float.MaxValue)
        {
            height = Mathf.Min(height, H - Px(72));
            var rect = new Rect((W - GamePanelWidth) / 2f, (H - height) / 2f, GamePanelWidth, height);
            GameUi.Panel(rect, accent, 0.96f);
            return rect;
        }

        private static void Footer(Rect rect, string text)
            => GameUi.Text(new Rect(rect.x + Px(24), rect.yMax - Px(12) - GameUi.TextPx(18), rect.width - Px(48), GameUi.TextPx(20)), text, GameUi.Style(14, Face.Mono), GameUi.Dim);

        private static bool Button(Rect rect, string text)
        {
            var hovered = rect.Contains(Event.current.mousePosition);
            GameUi.Fill(rect, hovered ? GameUi.Teal : new Color(1f, 1f, 1f, 0.12f));
            GameUi.Text(rect, text, GameUi.Style(17, Face.Bold, TextAnchor.MiddleCenter), hovered ? GameUi.Ink : GameUi.Bone);
            return GameUi.Clicked(rect);
        }

        private static float OptionsHeight(IEnumerable<string> options)
            => RowHeights(options.ToArray(), PanelWidth - Px(48)).Sum() + Px(4);

        /// <summary>How tall each row of answers is, with the space under it. Two answers share a row when the list is long.</summary>
        private static float[] RowHeights(string[] options, float width)
        {
            var rows = HouseDirector.Rows(options.Length);
            if (rows < options.Length) width = (width - Px(8)) / 2f;
            return Enumerable.Range(0, rows).Select(row => options.Where((_, index) => index % rows == row).Max(option => GameUi.RowHeight(option, width, GameUi.Style(19), true)) + Px(4)).ToArray();
        }

        private int DrawOptions(Rect panel, float y, IEnumerable<string> options, Color? accent = null)
            => DrawRows(new Rect(panel.x + Px(24), y, panel.width - Px(48), H), options.ToArray(), accent ?? GameUi.Teal);

        private int DrawRows(Rect area, string[] options, Color accent)
        {
            var picked = -1;
            var style = GameUi.Style(19);
            var heights = RowHeights(options, area.width);
            var width = heights.Length < options.Length ? (area.width - Px(8)) / 2f : area.width;
            for (var index = 0; index < options.Length; index++)
            {
                var row = index % heights.Length;
                var place = new Rect(area.x + index / heights.Length * (width + Px(8)), area.y + heights.Take(row).Sum(), width, heights[row] - Px(4));
                var clicked = GameUi.Row(place, options[index], index == director.Selected, out var hovered, style, accent, Pad.InUse ? null : (index + 1).ToString());
                if (GUI.enabled && hovered) director.Point(index);
                if (GUI.enabled && clicked) picked = index;
            }
            return picked;
        }

        private string Written(string text) => text.Substring(0, Mathf.Min(director.LettersShown, text.Length));

        private static GUIStyle LineStyle(Step step) => GameUi.Style(step.Kind == StepKind.Line ? 23 : 21);

        private static Color Accent(Step step)
        {
            if (step.Kind == StepKind.Sound) return GameUi.Yellow;
            if (step.Kind != StepKind.Line) return GameUi.Dim;
            return step.Speaker == "You" ? GameUi.Pink : NameColor(step.Speaker);
        }

        private static Color NameColor(string name)
        {
            switch (name)
            {
                case "Ren": return new Color(0.55f, 0.75f, 0.95f);
                case "Ivo": return new Color(0.88f, 0.80f, 0.62f);
                case "Jo": return new Color(0.93f, 0.50f, 0.47f);
                case "Min": return new Color(0.86f, 0.88f, 0.92f);
                case "Dev": return new Color(0.47f, 0.66f, 0.98f);
                case "Kit": return new Color(0.68f, 0.60f, 0.98f);
                case "Nell": return new Color(0.90f, 0.66f, 0.80f);
                case "Sable": return new Color(0.62f, 0.82f, 0.50f);
                case "Tess": return new Color(0.95f, 0.66f, 0.40f);
                case "Recorded voice":
                case "The line":
                case "The Caller": return new Color(1f, 0.80f, 0.42f);
                default: return GameUi.Teal;
            }
        }

        private static void Speaker(Step step, Rect rect)
        {
            if (step.Kind == StepKind.Sound) { GameUi.Text(rect, "SOUND", GameUi.Style(14, Face.Mono), GameUi.Yellow); return; }
            if (step.Kind != StepKind.Line) return;
            var style = GameUi.Style(20, Face.Bold);
            GameUi.Text(rect, step.Speaker, style, Accent(step));
            if (step.Via == null) return;
            var width = style.CalcSize(new GUIContent(step.Speaker)).x + Px(12);
            GameUi.Text(new Rect(rect.x + width, rect.y + GameUi.TextPx(5), rect.width - width, rect.height), step.Via, GameUi.Style(14, Face.Mono), GameUi.Dim);
        }

        /// <summary>Paragraphs from the top, kept scrolled to the newest one unless the reader scrolls back.</summary>
        private void Lines(Rect area, List<(string Text, Color Color)> lines, GUIStyle style, Step scene)
        {
            var width = area.width - Px(12);
            var gap = Px(10);
            var total = lines.Sum(line => GameUi.Height(line.Text, width, style) + gap);
            var furthest = Mathf.Max(0f, total - area.height);
            if (scrolledFor != scene) { scrolledFor = scene; documentScroll = 0f; }
            documentScroll = Mathf.Clamp(documentScroll - Scrolled(), 0f, furthest);
            var y = -(furthest - documentScroll);
            GUI.BeginGroup(area);
            foreach (var (text, color) in lines)
            {
                var height = GameUi.Height(text, width, style);
                GameUi.Text(new Rect(0f, y, width, height), text, style, color);
                y += height + gap;
            }
            GUI.EndGroup();
            ScrollBar(area, total, furthest - documentScroll);
        }

        /// <summary>How far down the reader has just asked to go.</summary>
        private static float Scrolled()
        {
            var asked = Event.current;
            var down = asked.type == EventType.ScrollWheel ? asked.delta.y * Px(24)
                : asked.type == EventType.KeyDown && asked.keyCode == KeyCode.PageDown ? Px(180)
                : asked.type == EventType.KeyDown && asked.keyCode == KeyCode.PageUp ? -Px(180) : 0f;
            if (down != 0f) asked.Use();
            // A stick is held rather than pressed, so it moves the page a little in every frame drawn.
            if (asked.type == EventType.Repaint) down = -Pad.Look.y * Px(700) * Time.unscaledDeltaTime;
            return GUI.enabled ? down : 0f;
        }

        private static void ScrollBar(Rect view, float content, float offset)
        {
            if (content <= view.height + 1f) return;
            var size = view.height * view.height / content;
            GameUi.Fill(new Rect(view.xMax - Px(4), view.y, Px(4), view.height), new Color(1f, 1f, 1f, 0.08f));
            GameUi.Fill(new Rect(view.xMax - Px(4), view.y + (view.height - size) * offset / (content - view.height), Px(4), size), GameUi.Dim);
        }

        private void DrawImage(string id, Rect area)
        {
            if (!images.TryGetValue(id, out var image)) images[id] = image = Resources.Load<Texture2D>("Images/" + id);
            if (image == null) return;
            if (!Clips.TryGetValue(id, out var clip))
            {
                GUI.DrawTexture(Fit(area, image.width / (float)image.height), image);
                return;
            }
            var count = clip.Columns * clip.Rows;
            var frame = (int)(Time.time * clip.Rate) % (count + 6);
            // Hold the last frame for a moment before the clip starts again.
            frame = Mathf.Min(frame, count - 1);
            var rect = Fit(area, image.width / (float)clip.Columns / (image.height / (float)clip.Rows));
            GUI.DrawTextureWithTexCoords(rect, image, new Rect(frame % clip.Columns / (float)clip.Columns, 1f - (frame / clip.Columns + 1) / (float)clip.Rows, 1f / clip.Columns, 1f / clip.Rows));
        }

        private static Rect Fit(Rect area, float aspect)
        {
            var width = Mathf.Min(area.width, area.height * aspect);
            return new Rect(area.x, area.y, width, width / aspect);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);
    }
}
