using CommonHouse.Content;
using CommonHouse.Interaction;
using CommonHouse.Interface;
using UnityEngine;

namespace CommonHouse.Opening
{
    [RequireComponent(typeof(OpeningHouseholdController))]
    public sealed class OpeningHouseholdOverlay : MonoBehaviour
    {
        private OpeningHouseholdController opening;
        private Vector2 scrollPosition;

        /// <summary>The exact nonspoiling controls copy rendered at the start of the welcome.</summary>
        public string VisibleGuidanceText => opening != null && opening.IsCarePanelOpen ? ControlsReference.WelcomeText : string.Empty;

        private void Awake()
        {
            opening = GetComponent<OpeningHouseholdController>();
        }

        private void OnGUI()
        {
            if (opening == null || !opening.IsCarePanelOpen) return;
            CaseUi.HandleKeyboardScale(); var panel = CaseUi.Panel(); CaseUi.DrawOpaquePanel(panel);
            GUILayout.BeginArea(new Rect(panel.x + 28f, panel.y + 24f, panel.width - 56f, panel.height - 48f));
            var wrapped = CaseUi.WrappedLabel();
            GUILayout.Label("At the radio desk", CaseUi.WrappedLabel());
            GUILayout.Space(12f);
            scrollPosition = CaseUi.Scroll(scrollPosition); scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
            GUILayout.Label(Pad.Hints(VisibleGuidanceText), wrapped);
            GUILayout.Space(14f);
            foreach (var line in OpeningContent.CareLines)
            {
                GUILayout.Label(line.Speaker, CaseUi.WrappedLabel());
                GUILayout.Label(line.Text, wrapped);
                GUILayout.Space(10f);
            }
            GUILayout.Label(OpeningContent.CallAvailableText, wrapped);
            GUILayout.EndScrollView();
            GUILayout.FlexibleSpace();
            GUILayout.Label(Pad.Hints("[PgUp/PgDn] Scroll  [-/=] Text size  [Escape] Return"), CaseUi.WrappedLabel());
            GUILayout.EndArea();
        }
    }
}
