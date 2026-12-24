using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommonHouse.Audio;
using CommonHouse.Interface;
using CommonHouse.Persistence;
using CommonHouse.Shell;
using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>The first screen: continue, start again, go back to a chapter, or open the case file.</summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        [SerializeField] private Transform view;
        private SeasonSaveStore saves;
        private Menu main, episodes, settings, confirm, caseFile, current;
        private string heading;
        private Vector3 home;
        private float age;

        public Menu Current => current;

        public void Configure(Transform camera) => view = camera;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            home = view.position;
            saves = SeasonLibrary.Saves;
            Open(saves);
            if (!GameSettings.Automated) HouseSound.Music("loop-title", 0.75f);
        }

        /// <summary>Builds the menus for what is saved. Tests call this with a store of their own.</summary>
        public void Open(SeasonSaveStore store)
        {
            saves = store;
            settings = Menu.Settings(() => Show(main, null));
            confirm = new Menu(
                new MenuItem("Keep my game", () => Show(main, null)),
                new MenuItem("Start again", () => StartHouse(HouseLaunch.Kind.New), "The game you have now is moved aside on this computer, not deleted."));
            var list = new List<MenuItem>();
            for (var i = 0; i < SeasonLibrary.Season.Episodes.Count; i++)
            {
                if (!saves.HasEpisodeStart(i)) continue;
                var number = i;
                list.Add(new MenuItem(SeasonLibrary.Season.Episodes[i].Heading, () => Show(new Menu(
                    new MenuItem("Keep my game", () => Show(main, null)),
                    new MenuItem("Go back", () => StartHouse(HouseLaunch.Kind.Episode, number), "Goes back to how this chapter began. Anything you decided from here on is undone.")),
                    "Go back to " + SeasonLibrary.Season.Episodes[number].Title + "?")));
            }
            list.Add(new MenuItem("Back", () => Show(main, null)));
            episodes = new Menu(list.ToArray());
            caseFile = new Menu(
                new MenuItem("Continue", OpenCase),
                new MenuItem("Start again", () => { SetCaseAside(); OpenCase(); }, "The case you have now is moved aside on this computer, not deleted."),
                new MenuItem("Back", () => Show(main, null)));
            var items = new List<MenuItem>();
            if (saves.Exists) items.Add(new MenuItem("Continue", () => StartHouse(HouseLaunch.Kind.Continue), Where()));
            items.Add(new MenuItem("New game", () => { if (saves.Exists) Show(confirm, "Start a new game?"); else StartHouse(HouseLaunch.Kind.New); }));
            if (list.Count > 1) items.Add(new MenuItem("Chapters", () => Show(episodes, "Chapters")));
            items.Add(new MenuItem("Case file: " + CaseTitle, () => { if (CaseSaves.Any(File.Exists)) Show(caseFile, CaseTitle); else OpenCase(); }, "A separate investigation, with its own notebook and its own save."));
            items.Add(new MenuItem("Settings", () => Show(settings, "Settings")));
            items.Add(new MenuItem("Quit", SceneFlow.Quit));
            main = new Menu(items.ToArray());
            Show(main, null);
        }

        private const string CaseTitle = "The Road Is Clear";
        private static string[] CaseSaves => new[] { "case-01.json", "case-01.json.bak" }.Select(name => Path.Combine(CaseRuntimeSaveController.PlayerRoot, name)).ToArray();

        private static void OpenCase()
        {
            HouseSound.Music(null);
            SceneFlow.Go(SceneFlow.CaseFile);
        }

        private static void SetCaseAside()
        {
            foreach (var path in CaseSaves)
            {
                if (!File.Exists(path)) continue;
                File.Delete(path + ".previous");
                File.Move(path, path + ".previous");
            }
        }

        private string Where()
        {
            try
            {
                var state = saves.Load(out _);
                return state.Finished ? "You have finished it. The house is still up." : state.Episode.Heading;
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is IOException || exception is UnauthorizedAccessException)
            {
                return "This save cannot be read. Continuing moves it aside and starts again.";
            }
        }

        private void Show(Menu menu, string title)
        {
            current = menu;
            heading = title;
            menu.Reset();
        }

        private static void StartHouse(HouseLaunch.Kind kind, int episode = 0)
        {
            HouseLaunch.Set(kind, episode);
            HouseSound.Music(null);
            SceneFlow.Go(SceneFlow.House);
        }

        private void Update()
        {
            age += Time.deltaTime;
            // A slow drift, as if somebody were standing there making up their mind.
            view.position = home + new Vector3(Mathf.Sin(age * 0.11f) * 0.45f, Mathf.Sin(age * 0.17f) * 0.06f, Mathf.Sin(age * 0.07f) * 0.6f);
            if (GameSettings.Automated || SceneFlow.Busy) return;
            if ((Input.GetKeyDown(KeyCode.Escape) || Pad.Pressed(PadButton.B)) && current != main) { HouseSound.Small("ui-back"); Show(main, null); }
            else current.ReadKeys();
        }

        private void OnGUI()
        {
            if (current == null) return;
            float w = Screen.width, h = Screen.height;
            var width = Mathf.Min(GameUi.Px(400) * Mathf.Lerp(1f, GameSettings.TextScale, 0.6f), w * 0.5f);
            var left = GameUi.Px(64);
            // Darken only the side the words are on.
            for (var i = 0; i < 24; i++) GameUi.Fill(new Rect(i * (width + left * 2f) / 24f, 0f, (width + left * 2f) / 24f + 1f, h), new Color(GameUi.Ink.r, GameUi.Ink.g, GameUi.Ink.b, 0.82f * (1f - i / 24f)));
            GUI.enabled = !SceneFlow.Busy;
            var title = GameUi.Style(62, Face.Bold);
            title.wordWrap = false;
            var y = GameUi.Px(70);
            GameUi.Text(new Rect(left, y, w, GameUi.TextPx(70)), "The Common", title, GameUi.Bone);
            GameUi.Text(new Rect(left, y + GameUi.TextPx(54), w, GameUi.TextPx(70)), "House", title, GameUi.Bone);
            y += GameUi.TextPx(128);
            GameUi.Fill(new Rect(left, y, GameUi.Px(64), GameUi.Px(3)), GameUi.Pink);
            y += GameUi.Px(20);
            if (heading != null)
            {
                GameUi.Text(new Rect(left, y, width, GameUi.TextPx(34)), heading, GameUi.Style(24, Face.Bold), GameUi.Teal);
                y += GameUi.TextPx(38);
            }
            current.Draw(new Rect(left, y, width, h - y));
            GameUi.Text(new Rect(left, h - GameUi.Px(36), w, GameUi.TextPx(20)), GameUi.Hint(("W/S", "Move"), ("A/D", "Change"), ("E", "Choose")), GameUi.Style(13, Face.Mono), GameUi.Dim);
        }
    }
}
