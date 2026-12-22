# Palette Pour - ad launch checklist (measurement, recording, release)

Companion to `docs/AD_STUDIO.md` (studio usage, scenario list, ad ideas). Dashboard clicks are yours; nothing here assumes dashboard access.

## 0. Facts that decide the setup

- Package `com.misalinteractive.palettepour`. Production 1.0.0 (code 2). Next release 1.0.1.
- AdMob SDK 11.7.0, UMP consent before ads. Revenue today comes from the **banner and rewarded** ads. An interstitial is loaded but nothing in the game shows it (no revenue from it, and ad frequency was deliberately not changed).
- Firebase Analytics is on (`PP_FIREBASE`, Android only). Collection starts OFF and is switched on after the consent flow.
- `Assets/google-services.json` is git-ignored. The copy in use belongs to the dedicated Firebase project **palette-pour-9dab5** (app "Palette Pour Android", app id ends `...baff44`). Verified 2026-12-23: the live app reports there; an unused Palette Pour app also exists inside project `arrow-breaker-e1c67` and must NOT be used.

## 1. Firebase configuration

1. Download the file from Firebase console > Project settings > your Android app `com.misalinteractive.palettepour` > `google-services.json`.
2. Put it at `J:\Unity Projects HDD\Water Sort\Assets\google-services.json`. Never commit it (git ignores it) and never paste it into chat.
3. Check it contains the right app: open it and search for `"package_name": "com.misalinteractive.palettepour"`. A file that lists several apps is fine as long as that one is present.
4. Focus the Unity window. Firebase generates `Assets/Plugins/Android/FirebaseApp.androidlib` from it (git-ignored).
5. A **release** build now refuses to start if the file is missing.

## 2. AdMob revenue reaches Firebase (no code needed, do not add any)

Flow today:

1. An ad is shown by the Google Mobile Ads SDK.
2. When the AdMob app is **linked to Firebase**, the Firebase SDK itself records an `ad_impression` event with `value`, `currency`, `ad_format`, `ad_source`, `ad_unit_name`.
3. The game logs nothing for revenue. That is intentional: a second logger from `OnAdPaid` would make every impression count twice (Google tells mediation users not to link AdMob for the same reason).

Double-counting risks and what prevents them:

| Risk | Guard |
|---|---|
| Hand-written `ad_impression` in the game | EditMode test `NoDuplicateAutoEventsTests` fails if any game script contains it or subscribes to `OnAdPaid` |
| Hand-written `first_open` / `session_start` | same test, plus PlayMode test `FirebaseAutomaticEventsAreNeverLoggedByTheGame` |
| Same event on resume/replay | milestone events only fire on the first completion (PlayMode test) |
| Dev/test installs adding events or test-ad revenue to the production property | Development builds send nothing to Firebase unless "Send analytics to Firebase" is ticked in the debug menu (Ads / Shop tab). When ticked, events carry user property `build_type=dev`. Test ad units never earn real revenue. |

Why code is not added: Google documents `ad_impression` as automatic for AdMob once linked, and the AdMob revenue is paid by Google, not logged by the game. **This is not yet confirmed on your account**, so do the check in section 4 (step 6).

## 3. Event reference

| Event | Fires | Parameters (type) |
|---|---|---|
| `level_start` | a level starts, restarts or resumes | `level` (int), `level_type` (text), `session_id` (text), `resumed` (0/1) |
| `level_complete` | a level is won | `level`, `level_type`, `session_id`, `moves` (int), `first_completion` (0/1) |
| `tutorial_complete` | first win of level 4 (last hand-made level) | `session_id` |
| `level_5_complete` | first win of level 5 | `level` (int), `session_id` |
| `rewarded_ad_completed` | only after the reward callback succeeded | `ad_placement` (rescue, double_gold), `ad_format` (rewarded), `session_id` |

`level_type`: tutorial, normal, hard, superhard, hidden, covered. `session_id` is a random id per app launch.
Automatic (Firebase, do not log): `first_open`, `session_start`, `ad_impression`.
Older events (`level_failed`, `ad_requested`, `ad_failed`, `gold_earned`, ...) still send one text parameter `detail`.

Verified in the real game by PlayMode tests: names, parameter types, level values, session id constant per launch, no duplicates on replay, no reward event unless the reward was earned. Not verified: arrival in Firebase (needs a phone).

## 4. Verify in Firebase DebugView

1. Build **Paint Sort > Build > Android APK (development)**. Install: `adb install -r Builds\PalettePour_2_debug.apk` (phone: USB debugging on).
2. `adb shell setprop debug.firebase.analytics.app com.misalinteractive.palettepour`
3. Open the app, accept the consent form. Open the debug menu (F1 / backquote, or three-finger tap) > **Ads / Shop** > tick **Send analytics to Firebase from this dev build**.
4. Firebase console > Analytics > DebugView > pick the phone.
5. Play: expect `first_open`, `session_start`, `level_start`, `level_complete`; finish level 4 for `tutorial_complete`, level 5 for `level_5_complete`; watch a rescue ad for `rewarded_ad_completed`. Check parameter types in the event detail.
6. **Revenue check:** dev builds show *test* ads, so you will not see revenue there. Confirm the link instead: AdMob > Settings > the app is linked to Firebase; after the production release, `ad_impression` with `value` appears in Firebase > Events within about a day. If it does not, tell me; only then add a revenue logger.
7. Finish: untick the dev toggle, `adb shell setprop debug.firebase.analytics.app .none.`

## 5. Link AdMob, Firebase and Google Ads (you, in dashboards)

1. **AdMob to Firebase:** AdMob > Apps > Palette Pour > App settings > Linked services > Firebase, or Firebase > Project settings > Integrations > AdMob > Link. Needs Owner/Editor rights in both.
2. **Firebase to Google Ads:** Firebase > Project settings > Integrations > Google Ads > Link (same Google account as the Ads account).
3. **Mark key events** (Firebase > Analytics > Events, after they have appeared once): `tutorial_complete`, `level_5_complete`, `rewarded_ad_completed`.
4. **Import to Google Ads:** Tools > Conversions > New conversion action > App > "Google Analytics 4 (Firebase)" > pick the Palette Pour Android app > choose:

| Conversion | Role at launch |
|---|---|
| Install / first open (`first_open`, Google Play installs) | **Primary**: what the campaign optimises for |
| `tutorial_complete` | Secondary (observe only) |
| `level_5_complete` | Secondary (observe only) |
| `rewarded_ad_completed` | Secondary, analytics only |

5. Do not optimise for `tutorial_complete`, `level_5_complete` or rewarded ads at launch. Consider moving to `level_5_complete` only after about 30+ of them in a short window.
6. Campaign: App campaign for installs, India, budget up to INR 5,000. Creative: the videos from `docs/AD_STUDIO.md`.

## 6. Ad Recording Studio and recording formats

- Editor: Play, press **F2**, pick a scenario, set speed, **HIDE ALL CONTROLS**, record, **F2** to show again. Reset with button 8.
- Formats: menu **Paint Sort > Ad Studio > Add ad sizes to Game view**, then choose 9x16 (1080x1920), 1x1 (1080x1080) or 16x9 (1920x1080). Use **Paint Sort > Ad Studio > Open Recorder window** (Unity Recorder 5.1.8).
- Phone: development APK, four-finger tap opens/hides the studio, record with the phone's screen recorder.
- Dev-only: not in release builds. While recording nothing is saved, no analytics, rewards or banner.

### Manual phone checklist (not yet done on a device)
1. Install the dev APK. Four-finger tap: the studio panel opens. Tap again: it hides. Again: it shows.
2. Press scenarios 1 to 7. Each loads in a couple of seconds, no popup appears.
3. Solve one scenario by hand. Win effect plays, no reward popup, no Gold change in the menu afterwards.
4. Animation 0.25x, 0.5x, 1x, 1.5x each visibly change pour speed.
5. Random: note the seed, press another scenario, type the seed and **Replay seed**: same board.
6. Button 8: you return to the real menu with your real Gold and level.
7. Close the app, reopen: your progress is unchanged.
8. The banner is hidden during recording.

## 7. Remaining manual items and decisions

- **Firebase project (resolved 2026-12-23).** Palette Pour uses its own project `palette-pour-9dab5`, so its events, AdMob link and Google Ads link are separate from Arrow Breaker. Do the AdMob link and Google Ads link on that project. The AdMob link and Google Ads link are still NOT set up there (checked in the console).
- Copy `google-services.json` to the Mac too if you build there (it is not in git).
- Link AdMob and Google Ads (section 5) and mark key events.
- Check Play Console data safety still matches (no new SDK was added).
- Consent: the in-game Privacy button reopens the consent form. A later opt-out does not yet switch Firebase collection off in the same session (existing behaviour, not changed).

## 8. Production release checklist (1.0.1) - only after your approval

1. `git pull`; confirm `version.json` says 1.0.1.
2. `Assets/google-services.json` and `Signing/` (keystore + password file) present.
3. Run all EditMode and PlayMode tests.
4. Menu **Paint Sort > Build > Android AAB (release, bumps build code)** (code becomes 3).
5. Verify the AAB: `keytool -printcert -jarfile <aab>` SHA-256 equals the Play upload key; real AdMob IDs present, Google test ids (`3940256099942544`) absent; `firebase_analytics_collection_enabled` and `AD_ID` in the manifest; no `AdStudioPanel` in the metadata.
6. Upload, staged rollout (start 5 to 20%), watch crashes in Android vitals.
7. Commit `version.json`; do not commit dev-only `ProjectSettings.asset` changes.
