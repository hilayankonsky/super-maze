# Decision log

```
## 2026-12-30 — Rewarded Ad Placement
Options: Show rewarded ads during gameplay / After losing a level / After successfully completing a level.
Chose: Offer an optional rewarded ad on the level completion screen.
Why: This placement avoids interrupting gameplay and allows players to voluntarily watch an ad after completing a level.
AI: AI was used to discuss the placement and assist with implementation.
Who: Hila

## 2026-12-30 — Rewarded Ad Reward
Options: Double the level reward / Grant a fixed coin reward / Grant an extra life.
Chose: Grant a fixed reward of 25 coins after successfully completing a rewarded ad.
Why: A fixed reward is predictable, easy to balance, and independent of the player's original level reward. The reward can only be claimed once per level completion.
AI: AI was used to evaluate reward options and assist with implementation.
Who: Hila

## 2026-12-25 — Notification Permission Timing
Options: Request notification permission when the app first launches / Request permission after completing the first level / Never request permission.
Chose: Display an in-game reminder prompt after completing the first level, and request Android notification permission only if the player accepts.
Why: Players should experience the game before being asked for notification permission. This makes the request more relevant, avoids interrupting the initial experience, and respects the player's choice. If the player declines, the prompt is not shown again.
AI: AI was used to review the implementation and document the decision.
Who: Lior and Hila

## 2026-12-25 — Local Notification Reminder Policy
Options: Send recurring reminders / Send reminders immediately when the app enters the background / Schedule a single reminder based on life regeneration and awake hours.
Chose: Schedule one reminder when all lives are restored, or after 24 hours if lives are already full. In release builds, reminders are scheduled only between 09:00 and 22:00, excluding 22:00. Existing notifications are cancelled before scheduling a new reminder and when the player returns to the app.
Why: This approach encourages players to return when they can continue playing, while avoiding duplicate notifications, unnecessary interruptions, and notifications during nighttime hours.
AI: AI was used to review the notification logic and document the decision.
Who: Lior and Hila

## 2026-12-15 — Level Duration Game Override
Options: Keep 120s for everyone / Give everyone 150s / Split 50/50 with a Game Override.
Chose: Game Override on Remote Config key levelDuration: 50% of all players get 150s, the rest keep 120s as control.
Why: running out of time may make players quit. more time could raise completion without a new build.
AI: AI suggested logging the group with config_assigned. We verified it in the Event Browser.
Who: Lior

## 2026-12-10 — Cloud Save Conflict Resolution
Options: Always prefer local data / Always prefer cloud data / Resolve conflicts using a local dirty flag.
Chose: Resolve conflicts using a local dirty flag - for the same player, unsynced local progress takes priority over cloud data. If there are no pending local changes, existing cloud data takes priority. If no cloud save exists, local progress is uploaded. This approach preserves offline progress while supporting account recovery and synchronization without complex data merging.
AI: AI suggested a local-first synchronization approach using a persistent dirty flag. We implemented this approach and verified local persistence, cloud uploads, and automatic synchronization after reconnecting.
Who: Hila

### 2026-12-01 Frame Rate Target
Options: 30 FPS / 60 FPS.
Chose: 30 FPS.
Why: We chose to limit the frame rate to 30 FPS to maintain a balance between smooth gameplay, performance, and energy efficiency. This reduces unnecessary CPU and GPU usage, minimizes battery consumption, and supports a more consistent gameplay experience across mobile devices.
AI: AI was used to refine the wording and document the decision.
who: hila

## 2026-11-23 — Star-Based Reward System
Options: Full reward on every replay / Full reward only when improving / Reward only the difference when improving
Chose: Reward only the difference - Players earn 40, 80, or 120 coins for 1–3 stars. Additional coins are awarded only when improving the previous best rating. This encourages replaying levels while preventing unlimited coin farming.
AI: AI suggested awarding only the difference between the previous and new rewards. We adopted this approach to keep the economy balanced.
Who: Hila

## 2026-11-11 – Level-specific Play button
Options: One general Play button / A separate Play button after selecting a level.
Chose: A Play button for each selected level.
Why: Players can choose power-ups before starting a level and return to previous levels to improve their scores. This makes level-specific navigation clearer and gives players more control over which level they want to play.
AI: Not used in making this decision.
Who: Hila


## 2026-11-11 — Minimum Android API level
Options: Keep the existing minimum of API 26 (Android 8.0) / Raise it to API 29 (Android 10).
Chose: API 29 (Android 10).
Why: The course requires API 29 as the minimum. This makes Android 10 the oldest Android version on which players can install Super Maze.
AI: helped explain me phrase this decision clearly.
Who: Lior


## 2026-11-04 — Time based gameplay
Options: Complete the level within a time limit / Fail when colliding with an obstacle
Chose: A time limit. Collisions cause a three-second delay instead of ending the attempt.
Why: A ticking clock encourages players to act faster and more efficiently, and motivates them to replay levels to beat their own time. It also gives us more options to expand the game.
AI: Not used in making this decision.
Who: Lior
```

