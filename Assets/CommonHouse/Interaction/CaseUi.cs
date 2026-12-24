using System;
using CommonHouse.Interface;
using UnityEngine;

namespace CommonHouse.Interaction
{
    /// <summary>Shared IMGUI scale, panel, and keyboard-scroll behavior for essential case text.</summary>
    public static class CaseUi
    {
        public const float MinimumTextScale = 1f;
        public const float MaximumTextScale = 1.5f;
        private static int lastScaleFrame = -1;
        private static int lastScrollFrame = -1;
        public static float TextScale
        {
            get => GameSettings.TextScale;
            set => GameSettings.TextScale = value;
        }

        // Automated runs lay out text for a fixed 720-line window whatever the host screen is.
        private static float ScreenScale => GameSettings.Automated ? 1f : Mathf.Max(1f, Screen.height / 720f);
        private static int FontSize => Mathf.RoundToInt(16f * TextScale * ScreenScale);

        public static GUIStyle WrappedLabel()
        {
            return CreateWrappedStyle(GUI.skin.label);
        }

        public static GUIStyle CreateWrappedStyle(GUIStyle baseStyle) => new GUIStyle(baseStyle) { wordWrap = true, font = GameUi.Font(Face.Body), fontSize = FontSize };

        public static GUIStyle Label() => new GUIStyle(GUI.skin.label) { font = GameUi.Font(Face.Body), fontSize = FontSize };

        public static Rect Panel(float x = .08f, float y = .08f, float width = .84f, float height = .84f)
        {
            return PanelForResolution(Screen.width, Screen.height, x, y, width, height);
        }

        public static Rect PanelForResolution(float screenWidth, float screenHeight, float x = .08f, float y = .08f, float width = .84f, float height = .84f)
        {
            var margin = 12f;
            return new Rect(Mathf.Max(margin, screenWidth * x), Mathf.Max(margin, screenHeight * y),
                Mathf.Min(screenWidth - margin * 2f, screenWidth * width), Mathf.Min(screenHeight - margin * 2f, screenHeight * height));
        }

        public static void DrawOpaquePanel(Rect panel, string title = null)
        {
            GameUi.Panel(panel, GameUi.Teal, 1f);
            if (title != null) GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, panel.width - 24f, 28f), title, Label());
        }

        public static void HandleKeyboardScale()
        {
            if (Application.isBatchMode || string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal)) return;
            if (lastScaleFrame == Time.frameCount) return;
            lastScaleFrame = Time.frameCount;
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) TextScale += .1f;
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) TextScale -= .1f;
        }

        public static Vector2 Scroll(Vector2 value, float page = 120f)
        {
            if (Application.isBatchMode || string.Equals(Environment.GetEnvironmentVariable("COMMON_HOUSE_ENV"), "test", StringComparison.Ordinal)) return value;
            if (lastScrollFrame == Time.frameCount) return value;
            lastScrollFrame = Time.frameCount;
            if (Input.GetKeyDown(KeyCode.PageDown)) value = ApplyScrollKey(value, KeyCode.PageDown, page);
            if (Input.GetKeyDown(KeyCode.PageUp)) value = ApplyScrollKey(value, KeyCode.PageUp, page);
            if (Input.GetKeyDown(KeyCode.Home)) value = ApplyScrollKey(value, KeyCode.Home, page);
            if (Input.GetKeyDown(KeyCode.End)) value = ApplyScrollKey(value, KeyCode.End, page);
            value.y = Mathf.Max(0f, value.y - Pad.Look.y * 700f * ScreenScale * Time.unscaledDeltaTime);
            return value;
        }

        public static Vector2 ApplyScrollKey(Vector2 value, KeyCode key, float page = 120f)
        {
            if (key == KeyCode.PageDown) value.y += page * TextScale;
            if (key == KeyCode.PageUp) value.y = Mathf.Max(0f, value.y - page * TextScale);
            if (key == KeyCode.Home) value.y = 0f;
            if (key == KeyCode.End) value.y = 1000000f;
            return value;
        }
    }
}
