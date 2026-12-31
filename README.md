# Super Maze

**Team:** Lior Zahavi · Hila Yankonsky
**Course:** Mobile Game Development, Shenkar

## The game in one sentence

Race through a supermarket maze to collect your shopping list and reach the checkout before time runs out, then return to beat your best rating, earn three stars, upgrade your gear, and unlock the next challenge.

Most gameplay is designed but not yet implemented. See `AGENTS.md` for the confirmed design and the current implementation status.

## How to open and build

1. Open the Unity project using the editor version specified in ProjectSettings/ProjectVersion.txt.
2. To test in the Editor, open Assets/Scenes/Bootstrap.unity and press Play.
3. To build for Android, go to File → Build Profiles, select Android, and switch to that platform.
4. Ensure Bootstrap is the first enabled scene in the Scene List, followed by Home and Level.
5. Connect an Android phone with USB debugging enabled, select it, and choose Build And Run.

## Repo map

| File           | What it is                                                    |
| -------------- | ------------------------------------------------------------- |
| `pitch.md`     | One-page pitch of the game                                    |
| `DECISIONS.md` | Every real decision the team made, and why                    |
| `AGENTS.md`    | Context for AI coding tools: architecture, rules, conventions |

## Android demo

[Watch the 20-second demo: Home → Level → Home](media/android-demo.mp4)

## Device Simulator screenshots

### iPhone 7 — 16:9 display

![Super Maze on iPhone 7](media/iphone7.png)

### iPhone X — notched display

![Super Maze on iPhone X](media/iphoneX.png)

## Architecture Diagram

![Super Maze Architecture Diagram](media/architecture-diagram.png)

## Data Flow v2 – Cloud Save & Offline Support

![Super Maze Data Flow v2](media/data-flow-v2.png)

## Economy Sheet

Link to the sheet: https://docs.google.com/spreadsheets/d/16F01y5Ss_J4bYc2QLOovwGutLY_hx4dCfPBgnVCvnnE/edit?usp=sharing

## Account Recovery Demo

[Watch the account recovery demo: Reinstall → Sign in → Progress restored](media/account-recovery-demo.mp4)

## Milestone 7 – Analytics & Game Overrides

### Analytics Events

Eight custom analytics events were configured to track gameplay,
player progression, economy interactions, and Remote Config assignments:

- `level_started`
- `level_completed`
- `boost_bought`
- `boost_used`
- `upgrade_bought`
- `life_bought`
- `daily_reward_claimed`
- `config_assigned`

![Custom Analytics Events](media/m7/event-manager.png)

### Event Browser

Custom events were verified in the Unity Analytics Event Browser
in the development environment.

![Valid Analytics Events](media/m7/event-browser.png)

### Level Start to Win Funnel

The funnel measures how many players who start a level go on to win it.

- Step 1: `level_started`
- Step 2: `level_completed` with `result = won`

![Level Start to Win Funnel](media/m7/funnel.png)

### Game Override – Level Duration

A Game Override was configured in the development environment
to test a longer level duration.

- Override name: `levelDuration_150_test`
- Remote Config key: `levelDuration`
- Default value: 120 seconds
- Override value: 150 seconds
- Rollout percentage: 50%

The `config_assigned` event records the assignment ID and the
level duration received by the game.

![Level Duration Game Override](media/m7/game-override.png)

### Config Assignment Verification

The `config_assigned` event was verified on both Android
and PC, with distinct user IDs and assignment IDs.

Both tested clients reported a level duration of 120 seconds.
The 150-second override remains configured with a 50% rollout.

#### Android

![Android Config Assignment](media/m7/config-assigned-android.jpg)

#### PC

![PC Config Assignment](media/m7/config-assigned-pc.jpg)

#### Both Clients in Event Browser

![Config Assignments from Both Clients](media/m7/config-assigned-both.jpg)

## Milestone 8 – Mobile Experience

### App Lifecycle and Interruptions

- Player progress is saved when the application loses focus or moves to the background.
- Active gameplay is automatically paused during interruptions.
- A pause overlay with a Resume button allows the player to continue manually.
- The level timer remains paused until the player resumes gameplay.

### Local Notifications

- A reminder permission prompt is displayed after completing the first level.
- The player's permission choice is saved and respected.
- Reminders are scheduled when the application moves to the background.
- Previous notifications are cancelled to prevent duplicates.
- Pending notifications are cancelled when the player returns to the application.
- Release builds restrict reminder delivery to 09:00–22:00.

Notification delivery was demonstrated on a physical Android device.

![Android Reminder Notification](media/m8/notification-android.jpg)

### Android Permissions Audit

The final merged Android Manifest and Gradle manifest merger reports were reviewed to identify declared permissions, their sources, and their purpose.

- [Permissions Audit](PERMISSIONS.md)
- [Merged Android Manifest](media/permissions/AndroidManifest.xml)
- [Launcher Manifest Report](media/permissions/launcher-report.txt)
- [Unity Manifest Report](media/permissions/unity-report.txt)
- [Notifications Manifest Report](media/permissions/notifications-report.txt)

### Haptic Feedback

- Native Android haptic feedback is implemented using JNI and Android's Vibrator and VibrationEffect APIs.
- Three haptic effects are supported: Tap, Click, and Win.
- Haptic feedback is integrated into gameplay and UI interactions.
- The service respects the player's vibration preference.
- An Editor fallback logs haptic events to the Unity Console.

#### Verification

Both vibration settings were tested in the Unity Editor:

- Vibration ON: haptic events appeared in the Console.
- Vibration OFF: no haptic events appeared.

Physical Android vibration was not verified during these tests.

**Vibration Enabled**

![Haptics ON](media/m8/haptics-on.png)

**Vibration Disabled**

![Haptics OFF](media/m8/haptics-off.png)

### Survives a Kill – Video Evidence

The following video demonstrates that player progress and purchases persist after fully closing and reopening the game on a physical iOS device, while offline.

[Watch the demonstration video](media/m8/survives-kill.mp4)

**Android Notification Evidence**

![Android Return Reminder](media/m8/notification-android.jpg)

## Milestone 9 – Rewarded Ads

### Level Completion Rewarded Ad

An optional rewarded ad was added to the level
completion screen.

- Players can watch a rewarded ad to earn 25 extra coins.
- The reward is independent of the original level reward.
- The button appears only on levels divisible by 3 (3, 6, 9...).
- The button is enabled only when a rewarded ad is available. Until then it is grey and shows "LOADING AD...".
- A failed ad load is retried automatically (after 2, 4, 8, 16, then every 32 seconds).
- Coins are granted only after a successful reward callback.
- The reward can be claimed only once per level completion.
- The reward text and player coin balance are updated.
- Players can continue or return home without watching an ad.

### Unity Editor Testing

The rewarded ad flow was tested using DummyAdsService.

- [x] Rewarded ad button appears on the win screen.
- [x] Successful reward callback grants 25 coins.
- [x] Reward text updates correctly.
- [x] Repeated clicks do not grant additional rewards.
- [x] Coin balance persists when returning to the home screen.
- [x] Button is disabled when an ad is unavailable.

### Android Rewarded Ad Demo

The following video demonstrates the rewarded ad flow on
a physical Android device, including watching a rewarded
ad and receiving the coin reward.

[Watch the Rewarded Ad Demo](media/m9/rewarded-ad-demo.mp4)