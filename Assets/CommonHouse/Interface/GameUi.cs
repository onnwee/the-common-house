using System;
using System.Collections.Generic;
using UnityEngine;

namespace CommonHouse.Interface
{
    public enum Face { Body, Bold, Mono }

    /// <summary>
    /// The game's look for IMGUI: palette, fonts, panels, and buttons, sized from the screen height so
    /// that text stays sharp at any resolution. Sizes are given in pixels of a 720-line screen.
    /// </summary>
    public static class GameUi
    {
        public static readonly Color Ink = new Color(0.045f, 0.06f, 0.085f);
        public static readonly Color Bone = new Color(0.90f, 0.89f, 0.82f);
        public static readonly Color Dim = new Color(0.62f, 0.66f, 0.66f);
        public static readonly Color Teal = new Color(0.28f, 0.80f, 0.74f);
        public static readonly Color Pink = new Color(0.95f, 0.42f, 0.58f);
        public static readonly Color Yellow = new Color(0.95f, 0.77f, 0.36f);

        private static readonly Dictionary<Face, Font> Fonts = new Dictionary<Face, Font>();
        private static readonly Dictionary<(Face, int, TextAnchor), GUIStyle> Styles = new Dictionary<(Face, int, TextAnchor), GUIStyle>();

        /// <summary>Screen pixels for one pixel of the 720-line layout.</summary>
        public static float Unit => Mathf.Max(0.75f, Screen.height / 720f);
        public static float Px(float size) => Mathf.Round(size * Unit);
        /// <summary>Like <see cref="Px"/>, but following the player's text size.</summary>
        public static float TextPx(float size) => Mathf.Round(size * Unit * GameSettings.TextScale);

        public static Font Font(Face face)
        {
            if (Fonts.TryGetValue(face, out var font) && font != null) return font;
            var name = face == Face.Mono ? "ShareTechMono-Regular" : face == Face.Bold ? "BarlowSemiCondensed-Bold" : "BarlowSemiCondensed-Medium";
            return Fonts[face] = Resources.Load<Font>("Fonts/" + name);
        }

        public static GUIStyle Style(float size, Face face = Face.Body, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var key = (face, Mathf.Max(8, Mathf.RoundToInt(size * Unit * GameSettings.TextScale)), anchor);
            if (Styles.TryGetValue(key, out var style) && style.font != null) return style;
            style = new GUIStyle { font = Font(face), fontSize = key.Item2, alignment = anchor, wordWrap = true, richText = false };
            style.normal.textColor = Color.white;
            return Styles[key] = style;
        }

        public static float Height(string text, float width, GUIStyle style) => style.CalcHeight(new GUIContent(text), width);

        public static void Text(Rect rect, string text, GUIStyle style, Color color)
        {
            var previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        /// <summary>A few words on a dark plate, for drawing straight over the scene. The style has to be centred.</summary>
        public static void Tag(Vector2 top, string text, GUIStyle style, Color color, float opacity = 1f)
        {
            var size = style.CalcSize(new GUIContent(text)) + new Vector2(Px(20), Px(8));
            var rect = new Rect(Mathf.Round(top.x - size.x / 2f), Mathf.Round(top.y), size.x, size.y);
            Shade(rect, 0.72f * opacity);
            Text(new Rect(rect.x, rect.y + Px(4), rect.width, rect.height), text, style, new Color(color.r, color.g, color.b, color.a * opacity));
        }

        public static void Fill(Rect rect, Color color, Texture shape = null)
        {
            var previous = GUI.color;
            // Unity converts the colour of text for linear rendering, but not the tint of a texture.
            var tint = color.linear;
            GUI.color = new Color(tint.r, tint.g, tint.b, color.a * previous.a);
            GUI.DrawTexture(rect, shape != null ? shape : Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>
        /// Darkens what is behind a rectangle. Blending happens in linear light, where a bright window
        /// shines through a plain 90%, so the opacity is what the eye should see.
        /// </summary>
        public static void Shade(Rect rect, float opacity) => Fill(rect, new Color(Ink.r, Ink.g, Ink.b, 1f - Mathf.Pow(1f - Mathf.Clamp01(opacity), 2.2f)));

        /// <summary>An ink panel with one coloured edge.</summary>
        public static void Panel(Rect rect, Color accent, float opacity = 0.93f)
        {
            Shade(rect, opacity);
            Fill(new Rect(rect.x, rect.y, Px(4), rect.height), accent);
        }

        /// <summary>
        /// One row of a list. Returns true when clicked; <paramref name="selected"/> follows the pointer
        /// while it moves, so the mouse and the keyboard share one selection.
        /// </summary>
        public static bool Row(Rect rect, string text, bool selected, out bool hovered, GUIStyle style = null, Color? accent = null, string key = null)
        {
            var tone = accent ?? Teal;
            style = style ?? Style(19);
            Fill(rect, selected ? new Color(tone.r, tone.g, tone.b, 0.20f) : new Color(1f, 1f, 1f, 0.035f));
            if (selected) Fill(new Rect(rect.x, rect.y, Px(4), rect.height), tone);
            var inset = Px(14);
            if (key != null)
            {
                Text(new Rect(rect.x + inset, rect.y + Px(7), Px(26) * GameSettings.TextScale, rect.height), key, style, selected ? tone : Dim);
                inset += Px(26) * GameSettings.TextScale;
            }
            Text(new Rect(rect.x + inset, rect.y + Px(7), rect.width - inset - Px(10), rect.height), text, style, selected ? Color.white : Bone);
            var current = Event.current;
            hovered = GUI.enabled && rect.Contains(current.mousePosition) && (current.type == EventType.MouseMove || current.delta != Vector2.zero);
            return Clicked(rect);
        }

        public static float RowHeight(string text, float width, GUIStyle style, bool keyed)
            => Height(text, width - Px(24) - (keyed ? Px(26) * GameSettings.TextScale : 0f), style) + Px(14);

        /// <summary>A click here that nothing on top has used. It does not reach what is underneath.</summary>
        public static bool Clicked(Rect rect)
        {
            var current = Event.current;
            if (!GUI.enabled || current.type != EventType.MouseDown || current.button != 0 || !rect.Contains(current.mousePosition)) return false;
            current.Use();
            return true;
        }

        /// <summary>Keeps key hints in one form everywhere: "[E] Look", or "[A] Look" with a controller.</summary>
        public static string Hint(params (string Key, string Action)[] hints)
            => Pad.Hints(string.Join("    ", Array.ConvertAll(hints, hint => "[" + hint.Key + "] " + hint.Action)));
    }
}
