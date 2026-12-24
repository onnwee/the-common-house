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
    public enum HouseMode { Card, Exploring, Picking, Scene, Dial, Notebook, Ending }

    public struct HouseInput
    {
        public bool Accept, Notebook, Again, Where, Log;
        public int Move;
        /// <summary>1 to 9 for a numbered option, otherwise 0.</summary>
        public int Number;
        /// <summary>The 0 key, which only the switchboard's two-figure lines need.</summary>
        public bool Zero;
        /// <summary>The radio dial, for as long as a key is held: -1 is down and 1 is up.</summary>
        public float Tune;
        /// <summary>Notebook sections.</summary>
        public int Turn;
        public float Scroll;
    }

    /// <summary>
    /// Runs the story in the building: which scene is open, who is where, what has been saved. The rules of
    /// a scene are in <see cref="SceneRun"/>; this class adds time, people, sound, and the player's view.
    /// </summary>
    public sealed class HouseDirector : MonoBehaviour, IModalPanel
    {
        private const float LettersPerSecond = 52f;
        private const float FadeSeconds = 0.45f;
        private const float NoticeSeconds = 4f;
        private const float WhereSeconds = 8f;
        private const float TalkDistance = 8f;
        public const float LowestFrequency = 87.5f, HighestFrequency = 108f;
        private const float DialSpeed = 2.6f;
        /// <summary>How close the needle has to be, in megahertz, before a station can be heard at all.</summary>
        private const float StationWidth = 0.6f;
        private const float RingSeconds = 2.6f;
        private const float ToneReach = 16f;
        /// <summary>How fast a controller moves through a page, in pixels a second.</summary>
        private const float PadScroll = 900f;
        private const string PadControls =
            "[Left stick]  Walk\n[Right stick]  Look, or move through a page\n[E]  Use, talk, go on\n[D-pad or left stick]  Choose an answer\n[Escape]  Go back\n[N]  Notebook, or what was said\n[H]  Show me where to go\n[Esc]  Menu";

        [SerializeField] private FirstPersonMovement movement;
        [SerializeField] private ModalInputCoordinator modal;
        [SerializeField] private Camera view;
        [SerializeField] private PauseMenu pause;
        [SerializeField] private Transform arrivalPoint;
        [SerializeField] private Transform stepPoint;
        [SerializeField] private Transform bedPoint;
        [SerializeField] private GameObject onAirLamp;

        private readonly Dictionary<string, HouseTarget> targets = new Dictionary<string, HouseTarget>();
        private readonly Dictionary<string, HouseSpot> spots = new Dictionary<string, HouseSpot>();
        private readonly Dictionary<string, HousePlace> places = new Dictionary<string, HousePlace>();
        private HouseRoutes routes;
        private HouseTrace[] traces;
        private SeasonSaveStore store;
        private Step shown;
        private float letters, waited, fade = 1f, fadeGoal, cardTime, syllableAt, settling, rungAt, typedAt = -9f;
        private readonly Dictionary<string, HouseSpot> beside = new Dictionary<string, HouseSpot>();
        private bool staging, castChanged, dialing, toneOn;
        private int typed, lastLine = 1;
        private Vector3 leftFrom;
        private float leftHeading;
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
        public IReadOnlyCollection<HousePlace> AllPlaces => places.Values;
        public HousePlace Place => State == null ? null : places[State.Place];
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
        /// <summary>Where the needle of the radio stands.</summary>
        public float Frequency { get; private set; } = 94.2f;
        /// <summary>The programme under the needle, or null.</summary>
        public Scene Tuned { get; private set; }
        /// <summary>0 is hiss and 1 is a clear station.</summary>
        public float Reception { get; private set; }
        /// <summary>How loud the tone on the line is from here, 0 to 1; below 0 there is none to follow.</summary>
        public float Tone { get; private set; } = -1f;
        /// <summary>Whether what is on screen is about the board: a call, or a lamp in a scene that works it.</summary>
        public bool ShowsBoard
        {
            get
            {
                if (Run == null || Run.IsOver) return false;
                if (IsCall(Run.Current)) return true;
                if (!Run.Scene.Steps.Any(step => IsCall(step) || step.Kind == StepKind.Lamp)) return false;
                for (var line = 1; line <= Switchboard.LineCount; line++) if (State.Board[line] != LampState.Off) return true;
                return false;
            }
        }
        private static bool IsCall(Step step) => step.Kind == StepKind.Ring || step.Kind == StepKind.Connect || step.Kind == StepKind.Listen;
        public string SaveProblem { get; private set; }
        public int LettersShown => GameSettings.InstantText ? int.MaxValue : Mathf.FloorToInt(letters);

        public void Configure(FirstPersonMovement player, ModalInputCoordinator input, Camera camera, PauseMenu menu,
            Transform arrival, Transform step, Transform bed, GameObject airLamp)
        {
            movement = player;
            modal = input;
            view = camera;
            pause = menu;
            arrivalPoint = arrival;
            stepPoint = step;
            bedPoint = bed;
            onAirLamp = airLamp;
        }

        private void Awake()
        {
            foreach (var target in FindObjectsByType<HouseTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                targets.Add(target.Id, target);
                target.Director = this;
            }
            foreach (var spot in FindObjectsByType<HouseSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) spots.Add(spot.Id, spot);
            foreach (var place in FindObjectsByType<HousePlace>(FindObjectsInactive.Include, FindObjectsSortMode.None)) places.Add(place.Id, place);
            routes = GetComponent<HouseRoutes>();
            traces = FindObjectsByType<HouseTrace>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Residents = FindObjectsByType<HouseResident>(FindObjectsSortMode.None).OrderBy(item => item.Id, StringComparer.Ordinal).ToArray();
            foreach (var resident in Residents) resident.SetPlayer(view.transform, movement.GetComponent<Collider>());
        }

        private void Start()
        {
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
                else if (HouseLaunch.Request == HouseLaunch.Kind.Episode)
                {
                    state = saves.LoadEpisodeStart(HouseLaunch.Episode);
                    saves.KeepCopy();
                }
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
                try { saves.SetAside(); }
                catch (Exception stuck) when (stuck is IOException || stuck is UnauthorizedAccessException)
                {
                    Tell("The old save cannot be read or moved, so this game is not being saved.");
                    saves = null;
                }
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
            pause.PadControls = PadControls;
            pause.QuitNote = store == null ? null : "The game saves itself as you go.";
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
                SaveProblem = "The game could not be saved: " + exception.Message;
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
            dialing = false;
            Enter(State.Place);
            var start = State.EpisodeNumber > 0 || State.Has("IN-S03") ? bedPoint : State.Has("IN-S01") ? stepPoint : arrivalPoint;
            movement.Place(start.position, start.eulerAngles.y, start.eulerAngles.x);
            ClearPlayer();
        }

        /// <summary>Switches on the place the story has the player in, and puts them where somebody from there comes in.</summary>
        private void Enter(string from)
        {
            var place = Place;
            var recording = Places.IsRecording(place.Id);
            if (recording && !Places.IsRecording(from))
            {
                leftFrom = movement.transform.position;
                leftHeading = movement.transform.eulerAngles.y;
            }
            foreach (var item in places.Values) item.gameObject.SetActive(item == place);
            foreach (var trace in traces) trace.Refresh(State);
            Physics.SyncTransforms();
            // Traces come and go, the front door among them, so routes ignore them.
            routes.Enter(place, Residents.Select(item => item.transform).Concat(traces.Select(item => item.Content)).Append(movement.transform));
            // Whoever takes a headset off is still where they put it on.
            if (Places.IsRecording(from) && !recording) movement.Place(leftFrom, leftHeading);
            else
            {
                var entrance = place.EntranceFrom(from);
                movement.Place(entrance.position, entrance.eulerAngles.y);
            }
            Recast(true);
            if (recording) Notice = null;
            else if (from != place.Id && !Places.IsRecording(from)) Tell(place.Title);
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
            EngageAgain();
            if (Absent().Any()) Run.StageFirst();
            Show();
        }

        private static bool Speaks(Scene scene, HouseResident resident) => scene.Steps.Any(step => step.Kind == StepKind.Line && step.Via == null && step.Speaker == resident.DisplayName);
        private bool Near(HouseResident resident) => Vector3.Distance(resident.transform.position, movement.transform.position) < TalkDistance;

        private bool Visible(Vector3 point)
        {
            var screen = view.WorldToViewportPoint(point);
            return screen.z >= 0f && screen.x >= -0.1f && screen.x <= 1.1f && screen.y >= -0.2f && screen.y <= 1.2f && InSight(point);
        }

        /// <summary>Whether nothing but people stands between the player's eyes and this point.</summary>
        private bool InSight(Vector3 point) => !Physics.Linecast(view.transform.position, point, out var hit) || hit.collider.GetComponentInParent<HouseResident>() != null;

        /// <summary>Who is about to speak, but is in another room or behind a wall.</summary>
        private IEnumerable<HouseResident> Absent() => Run.SpeakersAhead().Select(name => Residents.FirstOrDefault(item => item.DisplayName == name))
            .Where(item => item != null && !(item.Present && Near(item) && InSight(item.Face)));

        /// <summary>
        /// Brings whoever is about to speak to the player, on a free spot in sight of what the scene is about or
        /// else on the floor beside them. They go back to where the story has them once the scene is over.
        /// </summary>
        private void Gather()
        {
            var middle = focus != null ? focus.Centre : movement.transform.position;
            var player = movement.transform.position;
            foreach (var resident in Absent().ToArray())
            {
                // Nobody may stand on anybody, and if there is room, nobody stands in front of anybody either.
                bool Free(Vector3 point, float apart) => Flat(point - player) > 1.1f && Residents.All(item => item == resident || !item.Present
                    || Flat(point - item.transform.position) > 0.8f && (!Near(item) || Vector3.Angle(Level(point - player), Level(item.transform.position - player)) >= apart));
                HouseSpot Find(float apart) => spots.Values.Where(item => Places.Of(item.Id) == State.Place && Vector3.Distance(item.transform.position, middle) < 4.5f && Flat(item.transform.position - player) < 4f && Free(item.transform.position, apart) && InSight(item.transform.position + Vector3.up * 1.4f))
                    .OrderBy(item => Vector3.Distance(item.transform.position, middle)).FirstOrDefault() ?? Beside(resident.Id, point => Free(point, apart));
                var spot = Find(14f) ?? Find(0f);
                if (spot == null) continue;
                resident.PlaceAt(spot);
                castChanged = true;
            }
        }

        /// <summary>Somewhere to stand near the player that is in nobody's way.</summary>
        private HouseSpot Beside(string resident, Func<Vector3, bool> free)
        {
            var player = movement.transform;
            foreach (var reach in new[] { 1.9f, 1.5f, 2.6f })
            foreach (var turn in new[] { 35f, -35f, 65f, -65f, 95f, -95f, 130f, -130f, 180f })
            {
                var point = player.position + Quaternion.Euler(0f, player.eulerAngles.y + turn, 0f) * Vector3.forward * reach;
                if (!HouseRoutes.Nearest(point, out var floor) || Flat(floor - point) > 0.4f || !free(floor) || !InSight(floor + Vector3.up * 1.4f)) continue;
                if (!beside.TryGetValue(resident, out var spot)) beside[resident] = spot = new GameObject("Beside the player").AddComponent<HouseSpot>();
                spot.transform.SetParent(Place.transform);
                var back = player.position - floor;
                spot.transform.SetPositionAndRotation(floor, Quaternion.LookRotation(Level(back)));
                spot.Configure("beside-" + resident, false, null);
                return spot;
            }
            return null;
        }

        private static Vector3 Level(Vector3 gap) => new Vector3(gap.x, 0f, gap.z);
        private static float Flat(Vector3 gap) => Level(gap).magnitude;

        /// <summary>Moves everyone to where the story has them now.</summary>
        private void Recast(bool atOnce)
        {
            castChanged = false;
            foreach (var trace in traces) trace.Refresh(State);
            foreach (var resident in Residents)
            {
                var name = State.SpotOf(resident.Id);
                // Somebody on another floor is simply not here.
                var spot = name == null || Places.Of(name) != State.Place ? null : spots[name];
                if (spot == resident.Spot && (spot != null || !resident.Present)) continue;
                if (atOnce) resident.PlaceAt(spot);
                else if (spot == null) { if (!resident.Leaving) resident.LeaveBy(HiddenDoorway(resident.transform.position)); }
                else if (!resident.Present && !Visible(spot.transform.position + Vector3.up)) resident.PlaceAt(spot);
                else if (!resident.Present) resident.ArriveFrom(HiddenDoorway(spot.transform.position), spot);
                else resident.WalkTo(spot);
            }
            if (atOnce) ClearPlayer();
        }

        private Vector3 HiddenDoorway(Vector3 near) => Place.Entrances.Select(item => item.position)
            .OrderBy(point => Visible(point + Vector3.up * 1.2f)).ThenBy(point => (point - near).sqrMagnitude).First();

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
                Zero = Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0),
                Tune = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f),
                Turn = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1 : 0),
                Scroll = -Input.mouseScrollDelta.y * 60f + (Input.GetKeyDown(KeyCode.PageDown) ? 300f : 0f) - (Input.GetKeyDown(KeyCode.PageUp) ? 300f : 0f),
            };
            for (var i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) input.Number = i + 1;
            ReadPad(ref input);
            return input;
        }

        /// <summary>Adds what a controller asks for. A button has one meaning in each part of the game, so several can share it.</summary>
        public static void ReadPad(ref HouseInput input)
        {
            input.Accept |= Pad.Pressed(PadButton.A);
            input.Notebook |= Pad.Pressed(PadButton.Y);
            input.Log |= Pad.Pressed(PadButton.Y);
            input.Where |= Pad.Pressed(PadButton.X);
            input.Again |= Pad.Pressed(PadButton.RB);
            if (input.Move == 0) input.Move = Pad.StepDown;
            if (input.Turn == 0) input.Turn = Pad.StepRight;
            if (input.Tune == 0f) input.Tune = Pad.Turn;
            input.Scroll -= Pad.Look.y * PadScroll * Time.unscaledDeltaTime;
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
            FollowTone();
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
                case HouseMode.Dial:
                    TickDial(input, seconds);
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
            if (LookPoint() is Vector3 point) movement.TurnToward(point, 260f * seconds);
            if (focus != null)
            {
                // Somebody who walked right up to a door or a person takes a step back to see it.
                if (settling > 0f && FillsTheView) movement.StepBack(focus.Centre, 1.5f, 1.5f * seconds);
                settling -= seconds;
            }
            var moving = Run.Current.Kind == StepKind.Beat || Run.Current.Kind == StepKind.Stage || Run.Current.Kind == StepKind.Go;
            if (input.Log && Run.Heard.Count > 0 && !moving) ShowsLog = !ShowsLog;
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
                    if (fade >= 1f) { Recast(true); Gather(); EngageAgain(); }
                    if (fade < 1f || !staging) return;
                    staging = false;
                    fadeGoal = 0f;
                    Advance();
                    return;
                case StepKind.Go:
                    if (!staging)
                    {
                        staging = true;
                        fadeGoal = 1f;
                        if (!Places.IsRecording(step.Id) && step.Id != "back") HouseSound.Small("door", 0.5f);
                    }
                    if (fade < 1f) return;
                    staging = false;
                    var from = State.Place;
                    // What the scene was about has stayed behind.
                    focus = null;
                    HouseSound.StopCue();
                    Run.Advance();
                    Enter(from);
                    if (!Run.IsOver) { Gather(); EngageAgain(); }
                    fadeGoal = 0f;
                    Show();
                    return;
                case StepKind.Ring:
                    if (waited >= rungAt) { HouseSound.Cue("ring-once"); rungAt = waited + RingSeconds; }
                    if (input.Accept && waited > 0.3f) Answer();
                    return;
                case StepKind.Connect:
                    PickLine(input);
                    if (input.Accept) Plug(Selected);
                    return;
                case StepKind.Listen:
                    Select(input.Move, 2);
                    if (input.Number == 1 || input.Number == 2) Hold(input.Number == 2);
                    else if (input.Accept) Hold(Selected == 1);
                    return;
                case StepKind.Choice:
                    var rows = Rows(Run.Options.Count);
                    Select(input.Move + (rows < Run.Options.Count ? input.Turn * rows : 0), Run.Options.Count);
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

        /// <summary>How many rows a list of answers takes. A long one stands in two columns.</summary>
        public static int Rows(int options) => options > 8 ? (options + 1) / 2 : options;

        // ---- The night desk ------------------------------------------------------------------------

        /// <summary>Answers the lamp that is flashing.</summary>
        public void Answer()
        {
            HouseSound.StopCue();
            HouseSound.Small("plug");
            Run.Advance();
            Show();
        }

        /// <summary>Lines are chosen with the arrows, in two rows of ten, or by typing one or two figures.</summary>
        private void PickLine(HouseInput input)
        {
            var line = Selected;
            if (input.Turn != 0) line = (line - 1 + input.Turn + Switchboard.LineCount) % Switchboard.LineCount + 1;
            if (input.Move != 0) line = (line - 1 + 10) % Switchboard.LineCount + 1;
            if (input.Number > 0 || input.Zero)
            {
                var both = typed * 10 + input.Number;
                typed = Time.unscaledTime - typedAt < 1.2f && both >= 1 && both <= Switchboard.LineCount ? both : input.Number;
                typedAt = Time.unscaledTime;
                if (typed > 0) line = typed;
            }
            if (line == Selected) return;
            Selected = line;
            HouseSound.Small("ui-move");
        }

        /// <summary>Puts the waiting caller through to a line. A caller cannot be plugged into their own.</summary>
        public void Plug(int line)
        {
            if (line < 1 || line > Switchboard.LineCount) return;
            if (line == Run.Current.Line) { HouseSound.Small("ui-back"); return; }
            lastLine = line;
            HouseSound.Small("plug");
            Run.Plug(line);
            Show();
        }

        /// <summary>Takes the hand off the key, or keeps it there.</summary>
        public void Hold(bool stay)
        {
            HouseSound.Small(stay ? "ui-accept" : "switch");
            Run.Listen(stay);
            Show();
        }

        // ---- The radio dial ------------------------------------------------------------------------

        private void OpenDial()
        {
            dialing = true;
            Mode = HouseMode.Dial;
            fadeGoal = 0f;
            focus = targets["receiver"];
            TickDial(default, 0f);
        }

        private void TickDial(HouseInput input, float seconds)
        {
            movement.TurnToward(focus.Centre, 260f * seconds);
            Frequency = Mathf.Clamp(Frequency + input.Tune * DialSpeed * seconds, LowestFrequency, HighestFrequency);
            Tuned = State.Programs().OrderBy(station => Mathf.Abs(station.Frequency - Frequency)).FirstOrDefault(station => Mathf.Abs(station.Frequency - Frequency) < StationWidth);
            Reception = Tuned == null ? 0f : 1f - Mathf.Abs(Tuned.Frequency - Frequency) / StationWidth;
            // The needle settles on a station somebody has stopped beside.
            if (Tuned != null && input.Tune == 0f) Frequency = Mathf.MoveTowards(Frequency, Tuned.Frequency, 0.5f * seconds);
            HouseSound.Music("loop-radio", 0.7f - 0.45f * Reception);
            if (input.Move != 0) Skip(input.Move);
            if (input.Accept && Reception > 0.5f) StartScene(Tuned);
        }

        /// <summary>Goes straight to the next station up or down.</summary>
        private void Skip(int move)
        {
            var stations = State.Programs().Select(station => station.Frequency).OrderBy(value => value).ToArray();
            var next = move < 0 ? stations.Where(value => value > Frequency + 0.05f).DefaultIfEmpty(stations.First()).First() : stations.Where(value => value < Frequency - 0.05f).DefaultIfEmpty(stations.Last()).Last();
            SetFrequency(next);
            HouseSound.Small("tune", 0.4f);
        }

        public void SetFrequency(float frequency) => Frequency = Mathf.Clamp(frequency, LowestFrequency, HighestFrequency);

        private void CloseDial()
        {
            dialing = false;
            HouseSound.Music(null);
            HouseSound.Small("ui-back");
            focus = null;
            Explore();
        }

        private void Explore()
        {
            fadeGoal = 0f;
            Mode = HouseMode.Exploring;
            endedFrame = Time.frameCount;
            endedAt = Time.unscaledTime;
            modal.Release(this);
        }

        // ---- Finding the way -----------------------------------------------------------------------

        /// <summary>What to walk to for something: the thing itself, or the next door on the way to it; null when it cannot be reached.</summary>
        public HouseTarget WayTo(string target)
        {
            var place = State.PlaceOf(target);
            var next = place == State.Place ? target : State.WayTo(place);
            return next != null && targets.TryGetValue(next, out var found) ? found : null;
        }

        private void FollowTone()
        {
            var tone = State.Tone;
            var way = tone == null || Mode == HouseMode.Card ? null : WayTo(tone.Target);
            Tone = way == null ? -1f : Mathf.Clamp01(1f - Vector3.Distance(way.Centre, view.transform.position) / ToneReach) * (way.Id == tone.Target ? 1f : 0.5f);
            // The dial and the ending have music of their own.
            if (dialing || Mode == HouseMode.Ending) return;
            if (way != null) { HouseSound.Music("loop-tone", 0.06f + 0.6f * Tone * Tone); toneOn = true; }
            else if (toneOn) { HouseSound.Music(null); toneOn = false; }
        }

        /// <summary>Finishes the line being written, or moves on from a finished one.</summary>
        public void Continue()
        {
            if (Mode != HouseMode.Scene || Run.IsOver) return;
            if (ShowsLog) { ShowsLog = false; return; }
            var kind = Run.Current.Kind;
            if (kind == StepKind.Ring) { Answer(); return; }
            if (kind == StepKind.Choice || kind == StepKind.Outcome || kind == StepKind.Stage || kind == StepKind.Beat || kind == StepKind.Go || kind == StepKind.Connect || kind == StepKind.Listen) return;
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
                case StepKind.Ring: rungAt = 0f; break;
                case StepKind.Connect:
                    // The cursor stays where the last cord went.
                    Selected = lastLine != shown.Line ? lastLine : lastLine % Switchboard.LineCount + 1;
                    typed = 0;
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

        /// <summary>Whether somebody who lives here is speaking in person and cannot be found.</summary>
        public bool SpeakerIsMissing => Run?.Current != null && Run.Current.Kind == StepKind.Line && Run.Current.Via == null && Residents.Any(item => item.DisplayName == Run.Current.Speaker) && Speaker(Run.Current) == null;

        private void EngageAgain()
        {
            foreach (var resident in Residents) resident.Engage(resident.Present && (resident.Id == Run.Scene.Target || Near(resident) && Speaks(Run.Scene, resident)));
        }

        private Vector3? LookPoint()
        {
            var speaker = Speaker(Run.Current);
            if (speaker != null) return speaker.Face;
            if (focus == null) return null;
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
            if (dialing) ending = SceneEnding.Dial;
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
                case SceneEnding.Dial:
                    OpenDial();
                    return;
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
            Explore();
        }

        private void CloseNotebook()
        {
            HouseSound.Small("ui-back");
            Explore();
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
                case HouseMode.Dial: CloseDial(); break;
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
