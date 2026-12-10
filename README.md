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
