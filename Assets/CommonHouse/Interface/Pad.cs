using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CommonHouse.Interface
{
    /// <summary>The buttons the game uses, named as on an Xbox controller. Other controllers use the one in the same place.</summary>
    public enum PadButton { A, B, X, Y, LB, RB, Start }

    /// <summary>
    /// A game controller, read beside the keyboard and mouse. While it is what the player is using, key
    /// hints name its buttons and the pointer is out of the way.
    /// </summary>
    public static class Pad
    {
        private const float MouseWait = 0.5f;
        private static readonly PadButton[] Buttons = { PadButton.A, PadButton.B, PadButton.X, PadButton.Y, PadButton.LB, PadButton.RB, PadButton.Start };
        private static readonly Regex KeyHint = new Regex(@"\[([^\]\n]+)\]([^\[\n]*)");
        private static int spentFrame = -1;
        private static float usedAt;
        private static Gamepad used;

        /// <summary>True from the first touch of a controller until a key or the mouse is used again, or it is unplugged.</summary>
        public static bool InUse => used != null && used.added;

        /// <summary>The left stick, or nothing.</summary>
        public static Vector2 Move => Gamepad.current == null ? Vector2.zero : Gamepad.current.leftStick.ReadValue();

        /// <summary>The right stick, or nothing. Small movements count for less, so that aiming at a thing is easy.</summary>
        public static Vector2 Look
        {
            get
            {
                var stick = Gamepad.current == null ? Vector2.zero : Gamepad.current.rightStick.ReadValue();
                return stick * stick.magnitude;
            }
        }

        /// <summary>One step through a list: 1 is down and -1 is up.</summary>
        public static int StepDown => Usable(out var pad) ? Step(pad, pad.dpad.down, pad.leftStick.down, true) - Step(pad, pad.dpad.up, pad.leftStick.up, true) : 0;

        /// <summary>One step sideways: 1 is right and -1 is left.</summary>
        public static int StepRight => Usable(out var pad) ? Step(pad, pad.dpad.right, pad.leftStick.right, false) - Step(pad, pad.dpad.left, pad.leftStick.left, false) : 0;

        /// <summary>Left or right for as long as it is held: -1 to 1.</summary>
        public static float Turn
        {
            get
            {
                if (!Usable(out var pad)) return 0f;
                var stick = pad.leftStick.ReadValue();
                return Mathf.Clamp(pad.dpad.x.ReadValue() + (Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? stick.x : 0f), -1f, 1f);
            }
        }

        public static bool Pressed(PadButton button) => Usable(out var pad) && Control(pad, button).wasPressedThisFrame;

        /// <summary>
        /// Nothing more is read from the controller in this frame. One button does what several keys do, so
        /// the press that opens or closes a panel must not also reach what is in front afterwards.
        /// </summary>
        public static void Spend() => spentFrame = Time.frameCount;

        /// <summary>Turns "[E] Look" into "[A] Look" while a controller is in use. Keys it has no button for are left out.</summary>
        public static string Hints(string text) => InUse ? Hints(text, used) : text;

        public static string Hints(string text, Gamepad pad)
        {
            var lines = new List<string>();
            foreach (var line in text.Split('\n'))
            {
                var changed = KeyHint.Replace(line, match =>
                {
                    var name = Name(match.Groups[1].Value, match.Groups[2].Value.Trim(), pad);
                    return name == null ? string.Empty : "[" + name + "]" + match.Groups[2].Value;
                });
                if (changed.Trim().Length > 0 || line.Trim().Length == 0) lines.Add(changed.TrimEnd());
            }
            return string.Join("\n", lines);
        }

        /// <summary>What does the work of a key, or null when nothing does.</summary>
        private static string Name(string key, string action, Gamepad pad)
        {
            switch (key)
            {
                case "E": case "Enter": case "1-9": case "1-2": return Label(pad, PadButton.A);
                // B only goes back. The menu has a button of its own.
                case "Esc": case "Escape": return Label(pad, action.StartsWith("Menu") || action.StartsWith("Pause") ? PadButton.Start : PadButton.B);
                case "N": case "L": case "D": return Label(pad, PadButton.Y);
                case "H": case "A": case "C": case "V": return Label(pad, PadButton.X);
                case "R": return Label(pad, PadButton.RB);
                case "Tab": return Label(pad, PadButton.LB);
                case "W/S": case "Left/Right or Up/Down": return "Up/Down";
                case "A/D": return "Left/Right";
                case "Arrows or 1-20": return "D-pad";
                case "WASD": case "W/A/S/D": return "Left stick";
                case "Arrow keys": case "Mouse or arrows": case "PgUp/PgDn": return "Right stick";
                case "-/=": case "F5": case "F8": case "F9": return null;
                default: return key;
            }
        }

        /// <summary>What is printed on the button: A, Cross, or B, depending on who made the controller.</summary>
        private static string Label(Gamepad pad, PadButton button)
        {
            var control = Control(pad, button);
            return string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName;
        }

        private static ButtonControl Control(Gamepad pad, PadButton button)
        {
            switch (button)
            {
                case PadButton.A: return pad.buttonSouth;
                case PadButton.B: return pad.buttonEast;
                case PadButton.X: return pad.buttonWest;
                case PadButton.Y: return pad.buttonNorth;
                case PadButton.LB: return pad.leftShoulder;
                case PadButton.RB: return pad.rightShoulder;
                default: return pad.startButton;
            }
        }

        private static bool Usable(out Gamepad pad)
        {
            pad = Gamepad.current;
            return pad != null && spentFrame != Time.frameCount;
        }

        /// <summary>A stick pushed at a slant counts only for the direction it leans to most.</summary>
        private static int Step(Gamepad pad, ButtonControl arrow, ButtonControl push, bool upright)
        {
            var stick = pad.leftStick.ReadValue();
            return arrow.wasPressedThisFrame || push.wasPressedThisFrame && Mathf.Abs(stick.y) > Mathf.Abs(stick.x) == upright ? 1 : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Follow()
        {
            InputSystem.onAfterUpdate -= Notice;
            InputSystem.onAfterUpdate += Notice;
        }

        /// <summary>Works out which the player is using now.</summary>
        private static void Notice()
        {
            var pad = Gamepad.current;
            if (pad != null && (Buttons.Any(button => Control(pad, button).isPressed) || pad.dpad.ReadValue() != Vector2.zero
                || pad.leftStick.ReadValue().magnitude > 0.3f || pad.rightStick.ReadValue().magnitude > 0.3f))
            {
                used = pad;
                usedAt = Time.unscaledTime;
            }
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || MouseUsed()) used = null;
            if (!GameSettings.Automated && Cursor.lockState == CursorLockMode.None && Cursor.visible == InUse) Cursor.visible = !InUse;
        }

        private static bool MouseUsed()
        {
            var mouse = Mouse.current;
            if (mouse == null) return false;
            // Letting go of the pointer moves it by itself, just after a press that opened a menu.
            return mouse.leftButton.wasPressedThisFrame || Time.unscaledTime - usedAt > MouseWait && mouse.delta.ReadValue().sqrMagnitude > 9f;
        }
    }
}
