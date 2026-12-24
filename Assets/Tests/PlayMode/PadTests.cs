using System.Collections;
using System.Linq;
using CommonHouse.House;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CommonHouse.Tests
{
    public sealed class PadTests
    {
        private Gamepad pad;

        [SetUp]
        public void Connect()
        {
            pad = InputSystem.AddDevice<Gamepad>();
            pad.MakeCurrent();
        }

        [TearDown]
        public void Disconnect() => InputSystem.RemoveDevice(pad);

        private IEnumerator Send(GamepadState state)
        {
            InputSystem.QueueStateEvent(pad, state);
            yield return null;
        }

        private static HouseInput Read()
        {
            var input = new HouseInput();
            HouseDirector.ReadPad(ref input);
            return input;
        }

        [UnityTest]
        public IEnumerator EveryButtonAsksForWhatItsHintSays()
        {
            yield return Send(new GamepadState());
            Assert.That(Read(), Is.EqualTo(new HouseInput()), "at rest");
            yield return Send(new GamepadState(GamepadButton.A));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Accept = true }));
            yield return null;
            Assert.That(Read().Accept, Is.False, "a button held down counts once");
            yield return Send(new GamepadState(GamepadButton.Y));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Notebook = true, Log = true }));
            yield return Send(new GamepadState(GamepadButton.X));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Where = true }));
            yield return Send(new GamepadState(GamepadButton.RightShoulder));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Again = true }));
            yield return Send(new GamepadState(GamepadButton.DpadDown));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Move = 1 }));
            yield return Send(new GamepadState(GamepadButton.DpadLeft));
            Assert.That(Read(), Is.EqualTo(new HouseInput { Turn = -1, Tune = -1f }));
        }

        [UnityTest]
        public IEnumerator AStickPushedAtASlantTakesOneStepInOneDirection()
        {
            yield return Send(new GamepadState());
            yield return Send(new GamepadState { leftStick = new Vector2(0.6f, 0.75f) });
            var input = Read();
            Assert.That((input.Move, input.Turn, input.Tune), Is.EqualTo((-1, 0, 0f)));
            yield return null;
            Assert.That(Read().Move, Is.EqualTo(0), "a stick held over does not run down the list");
        }

        [UnityTest]
        public IEnumerator ThePressThatOpensOrClosesAPanelGoesNoFurther()
        {
            yield return SceneManager.LoadSceneAsync("OutpostBlockout");
            yield return null;
            var modal = Object.FindAnyObjectByType<ModalInputCoordinator>();
            var panel = new Panel();
            if (modal.HasOwner) modal.HandleCancel();
            yield return Send(new GamepadState());
            yield return Send(new GamepadState(GamepadButton.A));
            Assert.That(Pad.Pressed(PadButton.A), Is.True);
            Assert.That(modal.TryOpen(panel), Is.True);
            Assert.That(Pad.Pressed(PadButton.A), Is.False, "opening");
            yield return Send(new GamepadState());
            yield return Send(new GamepadState(GamepadButton.A));
            Assert.That(Pad.Pressed(PadButton.A), Is.True);
            modal.Release(panel);
            Assert.That(Pad.Pressed(PadButton.A), Is.False, "closing");
        }

        [UnityTest]
        public IEnumerator HintsNameTheButtonsOfTheControllerInUse()
        {
            yield return Send(new GamepadState(GamepadButton.A));
            Assert.That(Pad.InUse, Is.True);
            Assert.That(GameUi.Hint(("E", "Go on"), ("L", "What was said"), ("Esc", "Menu")), Is.EqualTo("[A] Go on    [Y] What was said    [Start] Menu"));
            Assert.That(GameUi.Hint(("E", "Listen"), ("Esc", "Leave it")), Is.EqualTo("[A] Listen    [B] Leave it"));
            var playStation = InputSystem.AddDevice<DualShockGamepad>();
            Assert.That(Pad.Hints("[E] Look  [Esc] Leave", playStation), Is.EqualTo("[Cross] Look  [Circle] Leave"));
            InputSystem.RemoveDevice(playStation);
            // A line about keys a controller has no button for is left out whole.
            var text = Pad.Hints(ControlsReference.WelcomeText, pad).Split('\n');
            Assert.That(text.Any(line => line.Contains("F5") || line.Contains("Text size") || line.Length == 0), Is.False);
            Assert.That(text[1], Is.EqualTo("[Left stick] Move  [Right stick] Look"));
            Assert.That(text.Last(), Is.EqualTo("[Start] Pause or close the current panel."));
            InputSystem.RemoveDevice(pad);
            Assert.That(Pad.Hints("[E] Look"), Is.EqualTo("[E] Look"), "unplugged");
        }

        private sealed class Panel : IModalPanel
        {
            public void CloseFromModalInput() { }
        }
    }
}
