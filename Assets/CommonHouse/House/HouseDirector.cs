using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Audio;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using CommonHouse.Player;
using CommonHouse.Shell;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    public enum HouseMode { Card, Exploring, Picking, Scene, Notebook, Ending }

    public struct HouseInput
    {
        public bool Accept, Notebook, Again, Where, Log;
        public int Move;
        /// <summary>1 to 9 for a numbered option, otherwise 0.</summary>
        public int Number;
        /// <summary>Notebook sections.</summary>
        public int Turn;
        public float Scroll;
    }

    /// <summary>
    /// Runs the season in the house: which scene is open, who is where, what has been saved. The rules of
    /// a scene are in <see cref="SceneRun"/>; this class adds time, people, sound, and the player's view.
    /// </summary>
    public sealed class HouseDirector : MonoBehaviour, IModalPanel
    {
        private const float LettersPerSecond = 52f;
        private const float FadeSeconds = 0.45f;
        private const float NoticeSeconds = 4f;
        private const float WhereSeconds = 8f;
        private const float TalkDistance = 8f;

        [SerializeField] private FirstPersonMovement movement;
        [SerializeField] private ModalInputCoordinator modal;
        [SerializeField] private Camera view;
        [SerializeField] private PauseMenu pause;
        [SerializeField] private Transform arrivalPoint;
        [SerializeField] private Transform bedPoint;
        [SerializeField] private GameObject onAirLamp;
        [SerializeField] private Transform[] doorways;

        private readonly Dictionary<string, HouseTarget> targets = new Dictionary<string, HouseTarget>();
        private readonly Dictionary<string, HouseSpot> spots = new Dictionary<string, HouseSpot>();
        private HouseTrace[] traces;
        private SeasonSaveStore store;
        private Step shown;
        private float letters, waited, fade = 1f, fadeGoal, cardTime, syllableAt, settling;
        private bool staging, castChanged;
        private int startedFrame = -1, endedFrame = -1, pausedFrame = -2;
        private float endedAt = -1f;
        private HouseTarget focus;

        public SeasonState State { get; private set; }
        public SceneRun Run { get; private set; }
        public HouseMode Mode { get; private set; }
        public IReadOnlyList<Scene> Choices { get; private set; } = Array.Empty<Scene>();
        public int Selected { get; private set; }
        public IReadOnlyList<HouseResident> Residents { get; private set; }
        public IReadOnlyCollection<HouseTarget> Targets => targets.Values;
        public IReadOnlyCollection<HouseSpot> Spots => spots.Values;
        public HouseNotebook Notebook { get; private set; }
        public Camera View => view;
        public PauseMenu Pause => pause;

        /// <summary>0 is a clear view and 1 is black.</summary>
        public float Fade => fade;
        public float CardTime => cardTime;
        /// <summary>A short message, such as a record being kept; null when there is none.</summary>
        public string Notice { get; private set; }
        public float NoticeAge { get; private set; }
        public float WhereLeft { get; private set; }
        public float GoalAge { get; private set; }
        public bool ShowsLog { get; private set; }
        public string SaveProblem { get; private set; }
        public int LettersShown => GameSettings.InstantText ? int.MaxValue : Mathf.FloorToInt(letters);

        public void Configure(FirstPersonMovement player, ModalInputCoordinator input, Camera camera, PauseMenu menu,
            Transform arrival, Transform bed, GameObject airLamp, Transform[] entrances)
        {
            movement = player;
            modal = input;
            view = camera;
            pause = menu;
            arrivalPoint = arrival;
            bedPoint = bed;
            onAirLamp = airLamp;
            doorways = entrances;
        }

        private void Awake()
        {
            foreach (var target in FindObjectsByType<HouseTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                targets.Add(target.Id, target);
                target.Director = this;
            }
            foreach (var spot in FindObjectsByType<HouseSpot>(FindObjectsSortMode.None)) spots.Add(spot.Id, spot);
            traces = FindObjectsByType<HouseTrace>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Residents = FindObjectsByType<HouseResident>(FindObjectsSortMode.None).OrderBy(item => item.Id, StringComparer.Ordinal).ToArray();
            foreach (var resident in Residents) resident.SetPlayer(view.transform, movement.GetComponent<Collider>());
        }

        private void Start()
        {
            // Traces come and go, the front door among them, so routes ignore them.
            GetComponent<HouseRoutes>()?.Build(Residents.Select(item => item.transform).Concat(traces.Select(item => item.Content)).Append(movement.transform), bedPoint.position);
            // Tests start a state of their own.
            if (State != null || GameSettings.Automated && !HouseSmoke.Requested) return;
            Launch(SeasonLibrary.Saves);
        }

        /// <summary>Starts what the title screen asked for, or the saved season, or a new one.</summary>
        public void Launch(SeasonSaveStore saves)
        {
            SeasonState state = null;
            try
            {
                if (HouseLaunch.Request == HouseLaunch.Kind.New) saves.SetAside();
                else if (HouseLaunch.Request == HouseLaunch.Kind.Episode) state = saves.LoadEpisodeStart(HouseLaunch.Episode);
                else if (saves.Exists)
                {
                    state = saves.Load(out var fromBackup);
                    if (fromBackup) Tell("The last save was damaged, so this is the one before it.");
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is IOException || exception is UnauthorizedAccessException)
            {
                // Never overwrite a save that could not be read.
                Tell("The save could not be read. It has been moved aside.");
                saves.SetAside();
            }
            // Coming back to the scene later continues instead of repeating the request.
            HouseLaunch.Set(HouseLaunch.Kind.Continue);
            Begin(state ?? new SeasonState(SeasonLibrary.Season), saves);
        }

        /// <summary>Starts from a state. Without a store nothing is written.</summary>
        public void Begin(SeasonState state, SeasonSaveStore saves = null)
        {
            if (State != null) State.Changed -= OnChanged;
            State = state ?? throw new ArgumentNullException(nameof(state));
            store = saves;
            State.Changed += OnChanged;
            Notebook = new HouseNotebook(State);
            Run = null;
            pause.QuitNote = store == null ? null : "The season saves itself as you go.";
            HouseSound.Music(null);
            StartEpisode();
        }

        private void OnDestroy()
        {
            if (State != null) State.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            castChanged = true;
            GoalAge = 0f;
            Save(() => store.Save(State));
        }

        private void Save(Action write)
        {
            if (store == null) return;
            try
            {
                write();
                SaveProblem = null;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                SaveProblem = "The season could not be saved: " + exception.Message;
            }
        }

        private void StartEpisode()
        {
            // Continuing part way through must not replace how the episode began.
            var untouched = !State.Episode.Scenes.Any(scene => State.Has(scene.Id));
            Save(() => { if (untouched) store.SaveEpisodeStart(State); store.Save(State); });
            Mode = HouseMode.Card;
            cardTime = 0f;
            fade = fadeGoal = 1f;
            modal.TryOpen(this);
            if (onAirLamp != null) onAirLamp.SetActive(false);
            var start = State.EpisodeNumber == 0 && !State.Has("IN-S03") ? arrivalPoint : bedPoint;
            movement.Place(start.position, start.eulerAngles.y);
            Recast(true);
        }

        public string PromptAt(string target)
        {
            if (Mode != HouseMode.Exploring || endedFrame == Time.frameCount) return string.Empty;
            var scenes = State.ScenesAt(target);
            var resident = Residents.FirstOrDefault(item => item.Id == target);
            if (scenes.Count == 0) return resident == null ? string.Empty : resident.DisplayName + " is busy";
            return scenes.Count == 1 ? scenes[0].Prompt : resident == null ? "Look closer" : "Talk to " + resident.DisplayName;
        }

        public bool Interact(string target)
        {
            // The key that ended a scene must not start the next one.
            if (Mode != HouseMode.Exploring || endedFrame == Time.frameCount || Time.unscaledTime - endedAt < 0.2f && !GameSettings.Automated) return false;
            var scenes = State.ScenesAt(target);
            if (scenes.Count == 0 || !modal.TryOpen(this)) return false;
            focus = targets[target];
            startedFrame = Time.frameCount;
            if (scenes.Count == 1) { StartScene(scenes[0]); return true; }
            Mode = HouseMode.Picking;
            Choices = scenes;
            Selected = 0;
            HouseSound.Small("ui-accept");
            return true;
        }

        private void StartScene(Scene scene)
        {
            Mode = HouseMode.Scene;
            Choices = Array.Empty<Scene>();
            // Anyone still on the way who cannot be seen is already there.
            foreach (var resident in Residents)
                if (resident.State == HouseResident.Stance.Walking && !Visible(resident.Face)) resident.PlaceAt(resident.Spot);
            Run = new SceneRun(State, scene);
            settling = 1f;
            foreach (var resident in Residents) resident.Engage(resident.Present && (resident.Id == scene.Target || Near(resident) && Speaks(scene, resident)));
            Show();
        }

        private static bool Speaks(Scene scene, HouseResident resident) => scene.Steps.Any(step => step.Kind == StepKind.Line && step.Via == null && step.Speaker == resident.DisplayName);
        private bool Near(HouseResident resident) => Vector3.Distance(resident.transform.position, movement.transform.position) < TalkDistance;

        private bool Visible(Vector3 point)
        {
            var screen = view.WorldToViewportPoint(point);
            if (screen.z < 0f || screen.x < -0.1f || screen.x > 1.1f || screen.y < -0.2f || screen.y > 1.2f) return false;
            return !Physics.Linecast(view.transform.position, point, out var hit) || hit.collider.GetComponentInParent<HouseResident>() != null;
        }

        /// <summary>Moves everyone to where the story has them now.</summary>
        private void Recast(bool atOnce)
        {
            castChanged = false;
            foreach (var trace in traces) trace.Refresh(State);
            foreach (var resident in Residents)
            {
                var name = State.SpotOf(resident.Id);
                var spot = name == null ? null : spots[name];
                if (spot == resident.Spot) continue;
                if (atOnce || !resident.Present && !Visible(spot.transform.position + Vector3.up)) resident.PlaceAt(spot);
                else if (!resident.Present) resident.ArriveFrom(HiddenDoorway(spot), spot);
                else resident.WalkTo(spot);
            }
            if (atOnce) ClearPlayer();
        }

        private Vector3 HiddenDoorway(HouseSpot spot) => doorways.Select(item => item.position)
            .OrderBy(point => Visible(point + Vector3.up * 1.2f)).ThenBy(point => (point - spot.transform.position).sqrMagnitude).First();

        /// <summary>Steps the player back when somebody has just been placed where they are standing.</summary>
        private void ClearPlayer()
        {
            var position = movement.transform.position;
            foreach (var resident in Residents)
            {
                if (!resident.Present) continue;
                var gap = position - resident.transform.position;
                gap.y = 0f;
                if (gap.magnitude > 0.9f) continue;
                var away = gap.magnitude > 0.05f ? gap.normalized : -movement.transform.forward;
                if (HouseRoutes.Nearest(resident.transform.position + away * 1.3f, out var free)) movement.Place(free, movement.transform.eulerAngles.y);
                return;
            }
        }

        private void Update()
        {
            if (State == null) return;
            var paused = pause.IsOpen;
            if (paused) pausedFrame = Time.frameCount;
            if (GameSettings.Automated) { if (HouseSmoke.Requested) Tick(default, Time.deltaTime); return; }
            // The key that closes the menu must not also answer what is under it.
            Tick(Time.frameCount - pausedFrame <= 1 || SceneFlow.Busy ? default : ReadInput(), paused ? 0f : Time.deltaTime);
        }

        private HouseInput ReadInput()
        {
            if (startedFrame == Time.frameCount) return default;
            var input = new HouseInput
            {
                Accept = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space),
                Notebook = Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.Tab),
                Again = Input.GetKeyDown(KeyCode.R),
                Where = Input.GetKeyDown(KeyCode.H),
                Log = Input.GetKeyDown(KeyCode.L),
                Move = (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ? 1 : 0) - (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ? 1 : 0),
                Turn = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1 : 0),
                Scroll = -Input.mouseScrollDelta.y * 60f + (Input.GetKeyDown(KeyCode.PageDown) ? 300f : 0f) - (Input.GetKeyDown(KeyCode.PageUp) ? 300f : 0f),
            };
            for (var i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) input.Number = i + 1;
            return input;
        }

        /// <summary>Everything that happens in one frame. Tests drive this directly.</summary>
        public void Tick(HouseInput input, float seconds)
        {
            fade = Mathf.MoveTowards(fade, fadeGoal, seconds / FadeSeconds);
            NoticeAge += seconds;
            if (NoticeAge > NoticeSeconds) Notice = null;
            WhereLeft = Mathf.Max(0f, WhereLeft - seconds);
            GoalAge += seconds;
            foreach (var resident in Residents) resident.Tick(seconds);
            switch (Mode)
            {
                case HouseMode.Card:
                    cardTime += seconds;
                    if (input.Accept && cardTime > 0.6f) BeginPlay();
                    break;
                case HouseMode.Exploring:
                    if (castChanged) Recast(false);
                    if (input.Where) WhereLeft = WhereSeconds;
                    if (input.Notebook && modal.TryOpen(this)) { Mode = HouseMode.Notebook; Notebook.Open(); HouseSound.Small("ui-accept"); }
                    break;
                case HouseMode.Picking:
                    Select(input.Move, Choices.Count);
                    if (input.Number > 0 && input.Number <= Choices.Count) StartScene(Choices[input.Number - 1]);
                    else if (input.Accept) StartScene(Choices[Selected]);
                    break;
                case HouseMode.Scene:
                    TickScene(input, seconds);
                    break;
                case HouseMode.Notebook:
                    Notebook.Move(input.Turn, input.Move, input.Scroll);
                    if (input.Notebook) CloseNotebook();
                    break;
                case HouseMode.Ending:
                    cardTime += seconds;
                    if (input.Accept && cardTime > 1.5f) SceneFlow.Go(SceneFlow.Title);
                    break;
            }
        }

        private void BeginPlay()
        {
            fadeGoal = 0f;
            Mode = HouseMode.Exploring;
            GoalAge = 0f;
            modal.Release(this);
            HouseSound.Small("ui-accept");
        }

        private void TickScene(HouseInput input, float seconds)
        {
            waited += seconds;
            if (focus != null)
            {
                movement.TurnToward(LookPoint(), 260f * seconds);
                // Somebody who walked right up to a door or a person takes a step back to see it.
                if (settling > 0f && FillsTheView) movement.StepBack(focus.Centre, 1.5f, 1.5f * seconds);
                settling -= seconds;
            }
            if (input.Log && Run.Heard.Count > 0) ShowsLog = !ShowsLog;
            if (ShowsLog)
            {
                if (input.Accept) ShowsLog = false;
                return;
            }
            var step = Run.Current;
            switch (step.Kind)
            {
                case StepKind.Beat:
                    if (waited > 0.7f) Advance();
                    return;
                case StepKind.Stage:
                    // Black, then everyone is where they should be, then the view returns.
                    if (!staging) { staging = true; fadeGoal = 1f; }
                    if (fade >= 1f) { Recast(true); EngageAgain(); }
                    if (fade < 1f || !staging) return;
                    staging = false;
                    fadeGoal = 0f;
                    Advance();
                    return;
                case StepKind.Choice:
                    Select(input.Move, Run.Options.Count);
                    if (input.Number > 0 && input.Number <= Run.Options.Count) Choose(input.Number - 1);
                    else if (input.Accept) Choose(Selected);
                    return;
                case StepKind.Compare when Run.Question != null && Run.Answer == null:
                    Select(input.Move, Run.Question.Statements.Count);
                    if (input.Number > 0 && input.Number <= Run.Question.Statements.Count) Suggest(input.Number - 1);
                    else if (input.Accept) Suggest(Selected);
                    return;
                case StepKind.Source when Run.SourceStep == null:
                    if (input.Again) Again();
                    else if (input.Accept) Keep();
                    return;
                case StepKind.Outcome:
                    if (input.Accept) Confirm();
                    return;
            }
            Type(seconds);
            if (input.Accept) Continue();
        }

        private void Select(int move, int count)
        {
            if (move == 0 || count == 0) return;
            Selected = (Selected + move + count) % count;
            HouseSound.Small("ui-move");
        }

        public void Point(int option) => Selected = option;

        /// <summary>Finishes the line being written, or moves on from a finished one.</summary>
        public void Continue()
        {
            if (Mode != HouseMode.Scene || Run.IsOver) return;
            if (ShowsLog) { ShowsLog = false; return; }
            var kind = Run.Current.Kind;
            if (kind == StepKind.Choice || kind == StepKind.Outcome || kind == StepKind.Stage || kind == StepKind.Beat) return;
            if (kind == StepKind.Source && Run.SourceStep == null || kind == StepKind.Compare && Run.Question != null && Run.Answer == null) return;
            var text = LineOnScreen;
            if (text != null && LettersShown < text.Length) { letters = text.Length; Silence(); return; }
            Advance();
        }

        public void Choose(int option)
        {
            if (option < 0 || option >= Run.Options.Count) return;
            HouseSound.Small("ui-accept");
            Run.Choose(option);
            Show();
        }

        public void Suggest(int statement)
        {
            Run.Suggest(statement);
            HouseSound.Small(Run.Answer.Supported ? "ui-accept" : "ui-back");
            Reset();
        }

        public void Keep()
        {
            var title = Run.Source.Title;
            Run.KeepSource();
            HouseSound.Small("ui-keep");
            Tell("Kept in your notebook: " + title);
            Show();
        }

        public void Again()
        {
            Run.ReplaySource();
            ShowSourceStep();
        }

        public void Confirm()
        {
            // A key or click meant for the line before must not send anything.
            if (waited <= 0.4f) return;
            var outcome = Run.Outcome;
            Run.Confirm();
            HouseSound.Small("ui-keep");
            Tell("Decided: " + outcome.Title);
            Show();
        }

        /// <summary>"Not yet" on a confirmation, or walking away from anything else.</summary>
        public void Leave()
        {
            if (Mode == HouseMode.Picking) { EndScene(); return; }
            if (Mode != HouseMode.Scene) return;
            HouseSound.Small("ui-back");
            if (Run.Current != null && Run.Current.Kind == StepKind.Outcome) { Run.Cancel(); Show(); return; }
            Run.Leave();
            Show();
        }

        private void Advance()
        {
            var wasSource = Run.Current.Kind == StepKind.Source;
            var comparison = Run.Comparison;
            HouseSound.StopCue();
            Run.Advance();
            if (wasSource) ShowSourceStep();
            else if (comparison != null && Run.Comparison == comparison) Reset();
            else
            {
                if (comparison != null) { HouseSound.Small("ui-keep"); Tell("Settled, and kept in your notebook."); }
                Show();
            }
        }

        /// <summary>Text currently being written out, or null when the step has none.</summary>
        public string LineOnScreen
        {
            get
            {
                if (Run == null || Run.IsOver) return null;
                switch (Run.Current.Kind)
                {
                    case StepKind.Source: return Run.SourceStep?.Text;
                    case StepKind.Compare: return Run.Answer?.Response;
                    default: return Run.Current.Text;
                }
            }
        }

        private void Reset()
        {
            letters = 0f;
            waited = 0f;
            syllableAt = 0f;
            Selected = 0;
        }

        private void ShowSourceStep()
        {
            Reset();
            if (Run.SourceStep != null && Run.SourceStep.Kind == StepKind.Sound) HouseSound.Cue(Run.SourceStep.Id);
        }

        /// <summary>Presents whatever the scene has reached.</summary>
        private void Show()
        {
            Reset();
            Silence();
            ShowsLog = false;
            if (Run.IsOver) { EndScene(); return; }
            shown = Run.Current;
            switch (shown.Kind)
            {
                case StepKind.Sound:
                    HouseSound.Cue(shown.Id);
                    if (shown.Id == "transmit" && onAirLamp != null) onAirLamp.SetActive(true);
                    break;
                case StepKind.Source: ShowSourceStep(); break;
                case StepKind.Note: HouseSound.Small("ui-keep", 0.6f); break;
                case StepKind.Outcome: HouseSound.Small("ui-accept"); break;
                case StepKind.Line when shown.Via == null:
                    var speaker = Speaker(shown);
                    if (speaker != null) speaker.Speak(shown.Text);
                    break;
            }
        }

        private void Silence()
        {
            foreach (var resident in Residents) resident.Speak(null);
        }

        private HouseResident Speaker(Step step) => step == null || step.Kind != StepKind.Line || step.Via != null ? null
            : Residents.FirstOrDefault(item => item.Present && item.DisplayName == step.Speaker && Near(item));

        private void EngageAgain()
        {
            foreach (var resident in Residents) resident.Engage(resident.Present && (resident.Id == Run.Scene.Target || Near(resident) && Speaks(Run.Scene, resident)));
        }

        private Vector3 LookPoint()
        {
            var speaker = Speaker(Run.Current);
            if (speaker != null) return speaker.Face;
            var resident = Residents.FirstOrDefault(item => item.Id == focus.Id && item.Present);
            if (resident != null) return resident.Face;
            // Something as tall as a door is looked at straight ahead, however close the player stands.
            var point = focus.Centre;
            if (FillsTheView) point.y = view.transform.position.y;
            return point;
        }

        /// <summary>What the scene is about reaches from below the player's eyes to above them.</summary>
        private bool FillsTheView
        {
            get
            {
                var bounds = focus.GetComponent<Collider>().bounds;
                var eye = view.transform.position.y;
                return eye > bounds.min.y && eye < bounds.max.y;
            }
        }

        private void Type(float seconds)
        {
            var text = LineOnScreen;
            if (text == null) return;
            var before = LettersShown;
            letters += seconds * LettersPerSecond;
            if (before >= text.Length) return;
            if (LettersShown >= text.Length) { Silence(); return; }
            var step = Run.Current.Kind == StepKind.Source ? Run.SourceStep : Run.Current;
            if (step.Kind != StepKind.Line || letters < syllableAt) return;
            syllableAt = letters + 4f;
            if (char.IsLetter(text[Mathf.Min(LettersShown, text.Length - 1)])) HouseSound.Syllable(step.Speaker, step.Via != null);
        }

        private void EndScene()
        {
            var ending = Run?.Ending ?? SceneEnding.LeftOpen;
            Run = null;
            shown = null;
            focus = null;
            staging = false;
            endedFrame = Time.frameCount;
            endedAt = Time.unscaledTime;
            HouseSound.StopCue();
            if (onAirLamp != null) onAirLamp.SetActive(false);
            foreach (var resident in Residents) resident.Engage(false);
            Choices = Array.Empty<Scene>();
            switch (ending)
            {
                case SceneEnding.NextEpisode:
                    StartEpisode();
                    return;
                case SceneEnding.SeasonFinished:
                    Mode = HouseMode.Ending;
                    cardTime = 0f;
                    fadeGoal = 1f;
                    HouseSound.Music("loop-title");
                    return;
            }
            fadeGoal = 0f;
            Mode = HouseMode.Exploring;
            modal.Release(this);
        }

        private void CloseNotebook()
        {
            Mode = HouseMode.Exploring;
            endedFrame = Time.frameCount;
            HouseSound.Small("ui-back");
            modal.Release(this);
        }

        private void Tell(string text)
        {
            Notice = text;
            NoticeAge = 0f;
        }

        /// <summary>Escape: back out of small things, and ask before leaving a conversation.</summary>
        public void CloseFromModalInput()
        {
            if (pause.IsOver) { pause.CloseOver(); return; }
            switch (Mode)
            {
                case HouseMode.Notebook: CloseNotebook(); break;
                case HouseMode.Picking: Leave(); break;
                case HouseMode.Scene:
                    if (ShowsLog) ShowsLog = false;
                    else if (Run.Current.Kind == StepKind.Outcome || Run.Current.Kind == StepKind.Source && Run.SourceStep == null) Leave();
                    else pause.OpenOver(Run.Scene.Target.StartsWith("trace-", StringComparison.Ordinal) || Run.Current.Kind == StepKind.Source || Run.Current.Kind == StepKind.Compare
                        ? "Leave this for now" : "Leave the conversation", Leave);
                    break;
                case HouseMode.Card:
                case HouseMode.Ending: break;
            }
        }
    }
}
