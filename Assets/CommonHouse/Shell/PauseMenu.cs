using System;
using CommonHouse.Audio;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using CommonHouse.Player;
using UnityEngine;

namespace CommonHouse.Shell
{
    /// <summary>
    /// The Escape menu, and the link between the player's options and their controls. It opens in the
    /// existing plain pause state, or over a conversation when its owner asks for it.
    /// </summary>
    [RequireComponent(typeof(ModalInputCoordinator))]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField, TextArea] private string controls;
        private ModalInputCoordinator modal;
        private FirstPersonMovement movement;
        private float baseSensitivity;
        private Menu menu, settings;
        private bool inSettings, wasOpen;
        private string leaveLabel;
        private Action leave;

        /// <summary>True while the menu covers something else, such as a conversation.</summary>
        public bool IsOver { get; private set; }
        public bool IsOpen => IsOver || (modal != null && modal.IsPaused);
        /// <summary>Set by the scene when quitting is safe, for example after an automatic save.</summary>
        public string QuitNote { get; set; }
        /// <summary>The controls to show while a controller is in use, when they are more than the keys renamed.</summary>
        public string PadControls { get; set; }

        public void Configure(string controlsText) => controls = controlsText;

        private void Awake()
        {
            modal = GetComponent<ModalInputCoordinator>();
            movement = GetComponent<FirstPersonMovement>();
            baseSensitivity = movement.MouseSensitivity;
            var inspection = GetComponent<InspectionOverlay>();
            if (inspection != null) inspection.DrawsPauseText = false;
            settings = Menu.Settings(() => inSettings = false);
            modal.StepBack = LeaveSettings;
            GameSettings.Changed += ApplyControls;
            ApplyControls();
        }

        private void OnDestroy() => GameSettings.Changed -= ApplyControls;

        private void ApplyControls()
        {
            movement.MouseSensitivity = baseSensitivity * GameSettings.Sensitivity;
            movement.InvertLook = GameSettings.InvertLook;
        }

        /// <summary>Opens over the current panel, offering to leave it.</summary>
        public void OpenOver(string label, Action onLeave)
        {
            leaveLabel = label;
            leave = onLeave;
            IsOver = true;
        }

        public void CloseOver() => IsOver = false;

        private void Resume()
        {
            if (IsOver) IsOver = false;
            else movement.SetMenuOpen(false);
        }

        private void Opened()
        {
            inSettings = false;
            var over = IsOver;
            menu = over
                ? new Menu(new MenuItem("Resume", Resume), new MenuItem(leaveLabel, () => { IsOver = false; leave(); }, "What you have kept stays kept. You can come back and start again."),
                    new MenuItem("Settings", OpenSettings), new MenuItem("Quit to title", QuitToTitle, QuitNote))
                : new Menu(new MenuItem("Resume", Resume), new MenuItem("Settings", OpenSettings), new MenuItem("Quit to title", QuitToTitle, QuitNote));
            HouseSound.Small("ui-back");
        }

        private void OpenSettings() { inSettings = true; settings.Reset(); }
        /// <summary>B goes from the settings to the menu they were opened from.</summary>
        private bool LeaveSettings()
        {
            if (!IsOpen || !inSettings) return false;
            inSettings = false;
            HouseSound.Small("ui-back");
            return true;
        }

        private void QuitToTitle() => SceneFlow.Go(SceneFlow.Title);

        private void Update()
        {
            if (IsOpen != wasOpen)
            {
                wasOpen = IsOpen;
                if (wasOpen) { Opened(); return; }
            }
            if (!IsOpen || GameSettings.Automated || SceneFlow.Busy) return;
            (inSettings ? settings : menu).ReadKeys();
        }

        private void OnGUI()
        {
            if (!IsOpen || menu == null) return;
            GUI.depth = -10;
            GameUi.Shade(new Rect(0f, 0f, Screen.width, Screen.height), 0.72f);
            var width = Mathf.Min(GameUi.Px(470) * Mathf.Lerp(1f, GameSettings.TextScale, 0.6f), Screen.width * 0.5f);
            var left = GameUi.Px(72);
            var heading = GameUi.Style(34, Face.Bold);
            GameUi.Text(new Rect(left, GameUi.Px(60), width, GameUi.TextPx(48)), inSettings ? "Settings" : "Paused", heading, GameUi.Bone);
            (inSettings ? settings : menu).Draw(new Rect(left, GameUi.Px(74) + GameUi.TextPx(44), width, Screen.height));
            if (string.IsNullOrEmpty(controls) || inSettings) return;
            var style = GameUi.Style(17);
            var x = left + width + GameUi.Px(56);
            var column = Screen.width - x - GameUi.Px(48);
            var shown = Pad.Hints(Pad.InUse && PadControls != null ? PadControls : controls);
            var height = GameUi.Height(shown, column, style);
            GameUi.Text(new Rect(x, GameUi.Px(74) + GameUi.TextPx(44), column, height), shown, style, GameUi.Dim);
        }
    }
}
