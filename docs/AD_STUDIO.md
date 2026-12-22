# Palette Pour - Ad Recording Studio, analytics checks and campaign setup

Development only. The studio is compiled out of release builds (`#if UNITY_EDITOR || DEBUG`); a release AAB contains none of it.

## 1. What the studio guarantees

While a recording session is on:

- The real game runs: real rules, board, animations, art and UI. Nothing is faked.
- Every scenario is a real puzzle. Hand-made boards are solved by the game's own solver; catalog levels carry their audited solution. Unit tests replay each one.
- The player's save file on disk is **not written** (verified: byte-identical during a session), no rewards, stats, lives or win/stuck popups happen, analytics go to the log only, and the banner is hidden.
- "8 Reset recording scene" (or leaving to the menu) reloads the untouched save and returns to normal.

## 2. Recording workflow (Editor, recommended)

1. Open the project, menu **Paint Sort > Ad Studio > Add ad sizes to Game view**, then pick **9x16 / 1x1 / 16x9** in the Game tab's size dropdown (set the Game view to *Free Aspect off*, scale 1x if the picture is cropped).
2. Menu **Paint Sort > Ad Studio > Open Recorder window**. Create a *Movie* recorder, source *Game View*, output resolution matching the dropdown (1080x1920, 1080x1080, 1920x1080), 60 fps, MP4.
3. Press Play. Press **F2** to open the studio panel (or DBG > "Ad Studio" tab).
4. Click a scenario (1 to 7). The board loads immediately.
5. Optional: set animation speed (0.25x to 1.5x). 1x is true speed; 0.5x often looks better for pours.
6. Click **HIDE ALL CONTROLS** (or press **F2** again). The panel, DBG button and FPS readout disappear.
7. Start the Recorder, play the puzzle with the mouse, stop the Recorder.
8. Press **F2** to show the controls. **Replay this scenario** gives the same layout and colours for another take; **8 Reset recording scene** returns to the real menu.

On a phone: use a development APK, open the panel with a **four-finger tap** (hide/show with another four-finger tap), and record with the phone's screen recorder.

Keys: F1 / backquote = debug menu, F2 = studio, four-finger tap = studio on device.

## 3. Scenarios

| # | Button | What it is | Pours |
|---|---|---|---|
| 1 | Satisfying Colour Pour | 6 colours, 1 spare pot, big 3-unit pours that each finish a pot and set up the next | 7 |
| 2 | Mystery Pots | Catalog level 81: cloth-covered pots plus hidden colours that reveal | 15 |
| 3 | Almost Solved | 3 pots done, 2 tangled, 1 empty pot is the trick | 3 |
| 4 | Colour Chaos | Catalog level 354: 8 colours, 10 pots, hidden layers, a cover | 26 |
| 5 | Quick Win | 3 colours, 2 spare pots | 7 |
| 6 | Hard Puzzle | Catalog level 290, Super Hard, 8 hidden layers | 31 |
| 7 | Random Puzzle | Random real level (12 to 300, at most 34 pours). The seed is shown; type it into the box and press *Replay seed* to repeat a take | varies |

Colours for catalog scenarios use a fixed palette seed, so footage matches between takes.

## 4. Suggested 15-20 second ads

All footage is real gameplay. Add text overlays in your editor, not in the game.

1. **"Sort them all" (Scenario 1, 0.5x speed).** Hook: first pour of three at once. Cut at the last pot completing. End card: name + Play Store badge.
2. **"One move left" (Scenario 3).** Open on the nearly solved board, 2 seconds of hesitation, then the empty-pot trick. Overlay: "Can you see it?"
3. **"What is under the cloth?" (Scenario 2).** Show covers, pour until one uncovers and hidden layers reveal. Overlay: "Mystery pots".
4. **"Looks impossible" (Scenario 4, speed up the middle in editing).** Start on the busy board, end on the clean sorted result.
5. **"Under 10 seconds" (Scenario 5).** Easy and fast. Overlay: "Easy to learn".
6. **"Hard one" (Scenario 6).** Use honest challenge text such as "Hard one. Try it." and avoid made-up statistics.

Keep the first 2 seconds visually interesting, end with the app name, and keep text inside the safe area for 9:16.

## 5. Analytics: what is logged

Custom events (typed parameters):

| Event | When | Parameters |
|---|---|---|
| `level_start` | A level starts (including restart / resume) | `level`, `level_type`, `session_id`, `resumed` |
| `level_complete` | A level is won | `level`, `level_type`, `session_id`, `moves`, `first_completion` |
| `level_5_complete` | First time level 5 is beaten | `level`, `session_id` |
| `tutorial_complete` | First time the last tutorial level (4) is beaten | `session_id` |
| `rewarded_ad_completed` | Only after the reward callback succeeded | `ad_placement`, `ad_format`=rewarded, `session_id` |

`level_type` is tutorial, normal, hard, superhard, hidden or covered.

Not logged on purpose, because Firebase collects them automatically and a second copy would double-count: `first_open`, `session_start`, `ad_impression` (ad revenue, once AdMob is linked to Firebase). Other older events (`level_failed`, `ad_requested`, ...) are unchanged and carry a single `detail` parameter.

No event is sent before the player's consent choice (events wait in a 50-event queue until Firebase is ready **and** consent allows data use).

## 6. Verify analytics (needs a phone and `Assets/google-services.json`)

> Updated: development builds send nothing to Firebase until you tick **Send analytics to Firebase** in the debug menu (Ads / Shop tab), so test installs cannot pollute production data. The up-to-date steps, the Google Ads setup and the release checklist are in `docs/AD_LAUNCH_CHECKLIST.md`.

1. Copy `google-services.json` from the Mac into `Assets/` (git-ignored). Build **Paint Sort > Build > Android APK (development)**. Install it on a phone.
2. `adb shell setprop debug.firebase.analytics.app com.misalinteractive.palettepour`
3. Firebase console > Analytics > **DebugView**, pick the device.
4. Accept the consent form (if shown), play levels 1 to 5. You should see `first_open`, `session_start`, `level_start`, `level_complete`, `tutorial_complete` (after level 4), `level_5_complete` (after level 5). Watch an ad to see `rewarded_ad_completed`.
5. Check `ad_impression` appears with `value` and `currency` after an ad shows. If it does **not** appear, tell me and I will add an `OnAdPaid` logger (only then, to avoid double revenue).
6. Turn debug off: `adb shell setprop debug.firebase.analytics.app .none.`

## 7. Dashboard work that only you can do

- **Firebase > Project settings > Integrations:** link AdMob (revenue / `ad_impression`) and link Google Ads.
- **Firebase > Events:** after the events appear (up to 24 h), mark `level_5_complete`, `tutorial_complete` and `rewarded_ad_completed` as **key events** (conversions).
- **Google Ads:** import the key events as conversions (Tools > Conversions > Firebase). For revenue-based bidding use `ad_impression` value (tROAS) once data exists.
- **AdMob:** Settings > link Firebase project; confirm "User metrics" and "Ad impression revenue" are on.
- **Google Ads app campaign:** budget up to INR 5,000, India, optimise for the install first, switch to `tutorial_complete` / `level_5_complete` once it has about 30+ conversions.
- **Privacy:** privacy policy already mentions analytics; confirm Data safety still matches.
- **Do not click your own live ads.** Development builds use Google's test ad units.
