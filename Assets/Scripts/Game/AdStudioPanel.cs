#if UNITY_EDITOR || DEBUG
using PaintSort.Core;
using UnityEngine;

namespace PaintSort.Game
{
    /// <summary>
    /// PALETTE POUR - AD RECORDING STUDIO control panel. Development only (compiled out of release builds).
    /// F2 or a four-finger tap opens it. Once open, F2 / four-finger tap hides all studio and debug controls so they are not recorded, and shows them again.
    /// </summary>
    public sealed class AdStudioPanel : MonoBehaviour
    {
        string seedField = "0";
        bool controlsHidden;

        /// <summary>True while the panel is drawn over the board. The board ignores taps then: the panel's buttons are IMGUI and the same tap would otherwise also select a pot underneath.</summary>
        public bool ShowingControls => enabled && !controlsHidden;

        App A => App.I;

        /// <summary>F2 / four-finger tap: first press opens the panel; later presses hide or show the controls.</summary>
        public void OnHotkey()
        {
            if (!enabled) { enabled = true; controlsHidden = false; A.SetStudioUiHidden(false); return; }
            controlsHidden = !controlsHidden;
            A.SetStudioUiHidden(controlsHidden);
        }

        void OnGUI()
        {
            if (controlsHidden) return;
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float sw = Screen.width / scale, sh = Screen.height / scale;

            GUILayout.BeginArea(new Rect(4, 4, Mathf.Min(sw - 8, 440), sh - 8), GUI.skin.box);
            GUILayout.Label("PALETTE POUR - AD RECORDING STUDIO");
            GUILayout.Label((A.StudioActive ? "Recording session ON  |  " + A.StudioLabel : "Session off (real save is untouched either way)") + "\nScreen " + Screen.width + "x" + Screen.height + "  " + App.StudioAspectLabel());

            Scenario(AdScenarioId.SatisfyingPour, "1  Satisfying Colour Pour");
            Scenario(AdScenarioId.MysteryPots, "2  Mystery Pots");
            Scenario(AdScenarioId.AlmostSolved, "3  Almost Solved");
            Scenario(AdScenarioId.ColourChaos, "4  Colour Chaos");
            Scenario(AdScenarioId.QuickWin, "5  Quick Win");
            Scenario(AdScenarioId.HardPuzzle, "6  Hard Puzzle");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("7  Random Puzzle")) A.StudioStart(AdScenarioId.RandomPuzzle, 0);
            GUILayout.Label("seed", GUILayout.Width(36));
            seedField = GUILayout.TextField(seedField, GUILayout.Width(80));
            if (GUILayout.Button("Replay seed", GUILayout.Width(100)) && int.TryParse(seedField, out int sd) && sd > 0) A.StudioStart(AdScenarioId.RandomPuzzle, sd);
            GUILayout.EndHorizontal();
            if (A.StudioActive && A.StudioScenario != null && A.StudioScenario.Id == AdScenarioId.RandomPuzzle) seedField = A.StudioSeed.ToString();

            GUILayout.Space(6);
            GUI.enabled = A.StudioActive;
            if (GUILayout.Button("Replay this scenario (same layout and colours)")) A.StudioReplay();
            GUI.enabled = true;
            if (GUILayout.Button("8  Reset recording scene (back to menu, real state)")) A.StudioReset();

            GUILayout.Space(6);
            GUILayout.Label("Animation speed: " + A.AnimSpeed.ToString("0.##") + "x");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0.25x")) A.AnimSpeed = 0.25f;
            if (GUILayout.Button("0.5x")) A.AnimSpeed = 0.5f;
            if (GUILayout.Button("1x")) A.AnimSpeed = 1f;
            if (GUILayout.Button("1.5x")) A.AnimSpeed = 1.5f;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            if (GUILayout.Button("HIDE ALL CONTROLS for recording  (F2 or four-finger tap shows them again)")) { controlsHidden = true; A.SetStudioUiHidden(true); }
            if (GUILayout.Button("Close this panel")) { enabled = false; A.SetStudioUiHidden(false); }   // SetStudioUiHidden also starts the short tap blackout
            GUILayout.EndArea();
        }

        void Scenario(AdScenarioId id, string label)
        {
            if (GUILayout.Button(label)) A.StudioStart(id);
        }
    }
}
#endif
