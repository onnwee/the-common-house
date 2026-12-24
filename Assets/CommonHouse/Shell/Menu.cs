using System;
using System.Collections.Generic;
using CommonHouse.Audio;
using CommonHouse.Interface;
using UnityEngine;

namespace CommonHouse.Shell
{
    /// <summary>One line of a menu: an action, or an option that left and right change.</summary>
    public sealed class MenuItem
    {
        public string Label;
        public Func<string> Value;
        public Action Accept;
        public Action<int> Change;
        public string Help;
        public bool Enabled = true;

        public MenuItem(string label, Action accept, string help = null) { Label = label; Accept = accept; Help = help; }

        public static MenuItem Option(string label, Func<string> value, Action<int> change, string help = null)
            => new MenuItem(label, null, help) { Value = value, Change = change };
    }

    /// <summary>A vertical list used with the keyboard, the mouse, or a controller.</summary>
    public sealed class Menu
    {
        public IReadOnlyList<MenuItem> Items { get; private set; }
        public int Selected { get; private set; }

        public Menu(params MenuItem[] items) { Items = items; }

        public void Reset() => Selected = 0;

        public void Move(int step)
        {
            Selected = (Selected + step + Items.Count) % Items.Count;
            HouseSound.Small("ui-move");
        }

        public void Accept()
        {
            var item = Items[Selected];
            if (!item.Enabled) { HouseSound.Small("ui-back"); return; }
            HouseSound.Small("ui-accept");
            if (item.Change != null) item.Change(1);
            else item.Accept?.Invoke();
        }

        public void Change(int step)
        {
            var item = Items[Selected];
            if (item.Change == null) return;
            item.Change(step);
            HouseSound.Small("ui-move");
        }

        /// <summary>Reads the keys a menu uses. Call it once per frame while the menu is the thing in front.</summary>
        public void ReadKeys()
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Pad.StepDown > 0) Move(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Pad.StepDown < 0) Move(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Pad.StepRight > 0) Change(1);
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Pad.StepRight < 0) Change(-1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Pad.Pressed(PadButton.A)) Accept();
        }

        /// <summary>Draws the list from the top of <paramref name="area"/> and returns the height it used.</summary>
        public float Draw(Rect area)
        {
            var style = GameUi.Style(20);
            var y = area.y;
            for (var i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                var height = GameUi.RowHeight(item.Label, area.width, style, false);
                var row = new Rect(area.x, y, area.width, height);
                var clicked = GameUi.Row(row, item.Label, i == Selected, out var hovered, style);
                if (!item.Enabled) GameUi.Fill(row, new Color(GameUi.Ink.r, GameUi.Ink.g, GameUi.Ink.b, 0.55f));
                if (item.Value != null)
                    GameUi.Text(new Rect(row.x, row.y + GameUi.Px(7), row.width - GameUi.Px(16), row.height), "<  " + item.Value() + "  >",
                        GameUi.Style(18, Face.Mono, TextAnchor.UpperRight), i == Selected ? GameUi.Teal : GameUi.Dim);
                if (hovered && Selected != i) Selected = i;
                if (clicked)
                {
                    Selected = i;
                    // The left half of an option's value steps back; the rest steps forward.
                    if (item.Change != null && Event.current.mousePosition.x > row.xMax - GameUi.Px(150) && Event.current.mousePosition.x < row.xMax - GameUi.Px(75)) Change(-1);
                    else Accept();
                }
                y += height + GameUi.Px(4);
            }
            var help = Items[Selected].Help;
            if (help != null)
            {
                help = Pad.Hints(help);
                var small = GameUi.Style(15);
                var height = GameUi.Height(help, area.width, small);
                GameUi.Text(new Rect(area.x, y + GameUi.Px(8), area.width, height), help, small, GameUi.Dim);
                y += height + GameUi.Px(8);
            }
            return y - area.y;
        }

        /// <summary>The options every screen shares.</summary>
        public static Menu Settings(Action back)
        {
            string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
            string OnOff(bool value) => value ? "On" : "Off";
            return new Menu(
                MenuItem.Option("Look speed", () => Percent(GameSettings.Sensitivity), step => GameSettings.Sensitivity = Mathf.Round((GameSettings.Sensitivity + step * 0.1f) * 10f) / 10f),
                MenuItem.Option("Invert vertical look", () => OnOff(GameSettings.InvertLook), step => GameSettings.InvertLook = !GameSettings.InvertLook),
                MenuItem.Option("Volume", () => Percent(GameSettings.Volume), step => GameSettings.Volume = Mathf.Round((GameSettings.Volume + step * 0.1f) * 10f) / 10f,
                    "Every sound that matters is also written on screen."),
                MenuItem.Option("Music", () => Percent(GameSettings.Music), step => GameSettings.Music = Mathf.Round((GameSettings.Music + step * 0.1f) * 10f) / 10f),
                MenuItem.Option("Text size", () => Percent(GameSettings.TextScale), step => GameSettings.TextScale = Mathf.Round((GameSettings.TextScale + step * 0.1f) * 10f) / 10f),
                MenuItem.Option("Show whole lines at once", () => OnOff(GameSettings.InstantText), step => GameSettings.InstantText = !GameSettings.InstantText,
                    "Lines never move on by themselves either way."),
                MenuItem.Option("Always mark the way", () => OnOff(GameSettings.AlwaysShowWay), step => GameSettings.AlwaysShowWay = !GameSettings.AlwaysShowWay,
                    "Keeps a marker on whatever you mean to do next. [H] shows it for a moment."),
                MenuItem.Option("Fullscreen", () => OnOff(GameSettings.Fullscreen), step => GameSettings.Fullscreen = !GameSettings.Fullscreen),
                new MenuItem("Back", back));
        }
    }
}
