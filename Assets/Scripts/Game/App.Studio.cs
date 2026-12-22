#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using PaintSort.Core;
using UnityEngine;

namespace PaintSort.Game
{
    /// <summary>
    /// PALETTE POUR - AD RECORDING STUDIO (runtime side). Development only: this file is compiled out of release builds.
    /// While a recording session is active the game runs its real rules, board and animations, but
    ///  - nothing is written to the player's save (the save file on disk is not touched, and the real state is reloaded when the session ends),
    ///  - no analytics events leave the app (they go to the log only),
    ///  - no rewards, stats, lives, stuck popups or win popups happen,
    ///  - the banner ad is hidden.
    /// </summary>
    public sealed partial class App
    {
        public bool StudioActive { get; private set; }
        public AdScenarioInfo StudioScenario { get; private set; }
        public int StudioSeed { get; private set; }
        public string StudioLabel { get; private set; } = "";
        int studioRequestedSeed;
        IAnalytics studioSavedAnalytics;

        /// <summary>Starts (or restarts) a scenario. <paramref name="seed"/> 0 = new random seed for the random scenario.</summary>
        public void StudioStart(AdScenarioId id, int seed = 0)
        {
            if (Catalog == null || Board == null) return;
            if (!StudioActive) StudioBegin();
            var info = AdScenarios.Info(id);
            int s = seed;
            LevelDefinition def;
            try { def = AdScenarios.Build(id, Catalog, ref s, Environment.TickCount); }
            catch (Exception e) { Log.W("STUDIO", "Scenario failed: " + e.Message); StudioLabel = "FAILED: " + e.Message; return; }
            StudioScenario = info; StudioSeed = s; studioRequestedSeed = seed;
            StudioLabel = info.Title + (id == AdScenarioId.RandomPuzzle ? "  (seed " + s + ", level " + (def.LevelId) + ")" : "");
            PlayStudioLevel(def);
            Log.I("STUDIO", "Started: " + StudioLabel + ", solution " + def.Witness.Count + " moves");
        }

        /// <summary>Same scenario, same layout and colours, from the start.</summary>
        public void StudioReplay()
        {
            if (StudioScenario == null) return;
            StudioStart(StudioScenario.Id, StudioScenario.Id == AdScenarioId.RandomPuzzle ? StudioSeed : 0);
        }

        void StudioBegin()
        {
            Persist(); FlushSave();                          // anything pending goes to disk first, so the disk copy is the real state to come back to
            StudioActive = true;
            studioSavedAnalytics = Analytics; Analytics = new LogAnalytics();
            Ads.SetBannerHidden(true);
            Relayout();
            Log.I("STUDIO", "Recording session started (save writes, analytics and rewards are off)");
        }

        void PlayStudioLevel(LevelDefinition def)
        {
            CurrentLevel = def.LevelId; AttemptId++;
            CurrentDef = def; State = new PuzzleState(CurrentDef);
            ClearMoveQueue(); selected = -1; attemptEnded = false; winHandled = false; shuffleMode = false; shuffleMarks.Clear();
            extrasAdded = 0; inGame = true; cursor = 0;
            CloseAllPopups();
            ShowGame();
            Board.Build(State, boardSize);
            RefreshHud(); SetShuffleBar(false); ClearPowerHighlight();
            hintBar.gameObject.SetActive(false);
        }

        /// <summary>Leaves the recording session: the real save is reloaded from disk and every dev setting returns to normal.</summary>
        public void StudioEnd()
        {
            if (!StudioActive) return;
            // reload the untouched save and push it back into the live game objects (the same values RestoreFromSave sets at start-up)
            Save.Load();
            string json = JsonUtility.ToJson(Save.Data);
            var d = Save.Data;
            Wallet.Balance = d.gold; Wallet.Ledger = d.ledger ?? new List<GoldTransaction>(); Wallet.ClaimIds = new HashSet<string>(d.claimIds ?? new List<string>());
            Lives.Load(d.livesLastRegenTicks == 0 ? Cfg.MaxLives : d.lives, d.livesLastRegenTicks == 0 ? Clock.UtcNow.Ticks : d.livesLastRegenTicks);
            Lives.InfiniteUntilTicks = d.infiniteLivesUntilTicks;
            Daily.WeekIndex = d.dailyWeek; Daily.ClaimedCount = d.dailyClaimed; Daily.LastClaimDay = d.dailyLastDay; Daily.BonusPaid = d.dailyBonusPaid; Daily.EverCompletedWeek = d.dailyEverCompleted;
            AdPol.LastAdTicks = d.lastAdTicks;
            Audio.SfxOn = d.sfxOn; Audio.HapticsOn = d.hapticsOn; Audio.MusicOn = d.musicOn;
            Loc.SetLanguage(d.language);
            JsonUtility.FromJsonOverwrite(json, Save.Data);           // in case anything above touched the save object

            StudioActive = false;
            if (studioSavedAnalytics != null) Analytics = studioSavedAnalytics;
            studioSavedAnalytics = null; StudioScenario = null; StudioLabel = "";
            AnimSpeed = 1f;
            Ads.SetBannerHidden(false);
            SetStudioUiHidden(false);
            inGame = false; Board.Clear(); CloseAllPopups(); ShowMenu();
            Relayout(); RefreshHud();
            Log.I("STUDIO", "Recording session ended, real save state restored");
        }

        /// <summary>Scenario 8: reset the recording scene to its initial state (back to the real menu, real progress, normal speed, controls visible).</summary>
        public void StudioReset() { if (StudioActive) StudioEnd(); else { AnimSpeed = 1f; SetStudioUiHidden(false); } }

        // The panel's IMGUI button fires first; the same touch reaches the board one frame later, after the panel is already hidden. A short blackout swallows that tap.
        float studioTapBlockUntil;
        public bool StudioPanelCoversBoard => (studioPanel != null && studioPanel.ShowingControls) || Time.unscaledTime < studioTapBlockUntil;

        public void OpenStudioPanel() { if (studioPanel != null) { studioPanel.enabled = true; SetStudioUiHidden(false); } }

        /// <summary>Hides (or shows) the DBG button, the performance readout and the debug menu so they are not in the footage.</summary>
        public void SetStudioUiHidden(bool hidden)
        {
            studioTapBlockUntil = Time.unscaledTime + 0.35f;
            if (hidden && selected >= 0 && Board != null) { Board.SetSelected(selected, false); selected = -1; }   // no lifted pot left over from the tap on the button
            if (devToolsGo != null) devToolsGo.SetActive(!hidden);
            if (hidden && debugMenu != null) debugMenu.enabled = false;
        }

        /// <summary>Shows what the screen would record as: aspect label for the three ad formats.</summary>
        public static string StudioAspectLabel()
        {
            float a = (float)Screen.width / Screen.height;
            if (Mathf.Abs(a - 9f / 16f) < 0.02f) return "9:16 portrait";
            if (Mathf.Abs(a - 1f) < 0.02f) return "1:1 square";
            if (Mathf.Abs(a - 16f / 9f) < 0.03f) return "16:9 landscape";
            return "aspect " + a.ToString("0.00") + " (not an ad format)";
        }
    }
}
#endif
