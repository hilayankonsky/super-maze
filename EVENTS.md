# Event plan: Super Maze

Every custom event the game sends to Unity Analytics, the question each one answers, and the funnel we track.
Names are snake_case, except the parameter `levelIndex`, which is camelCase to match the parameter already
defined in Event Manager (`development`). Each name must match Event Manager letter by letter, or the event is invalid.

## Custom events

| Event | When it is sent | Parameters (type) | Question it answers |
| --- | --- | --- | --- |
| `level_started` | The Level screen opens (a new attempt or a retry) | `levelIndex` (int) | How many players try each level, and how many times? |
| `level_completed` | The win or lose screen appears | `levelIndex` (int), `result` (string: `won` / `lost`), `time_sec` (int), `stars` (int: 0–3) | Which level is too hard, and do players finish within the 2-minute target? |
| `boost_used` | A selected bonus is used up when an attempt starts | `boost_id` (string: `extra_time` / `defense_bubble` / `remove_item`), `levelIndex` (int) | Which bonuses do players rely on, and on which levels? |
| `upgrade_bought` | An upgrade purchase succeeds in the shop | `upgrade_id` (string: `shoes` / `flashlight`), `new_level` (int: 2–5), `price` (int) | Do players spend coins on permanent upgrades, and how far do they get? |
| `boost_bought` | A bonus purchase succeeds in the shop | `boost_id` (string), `price` (int) | Does anyone use the bonus shop, and which bonus sells best? |
| `life_bought` | A life purchase succeeds in the shop | `price` (int), `purchases_today` (int: 1–3) | Do players buy lives when they run out, and do they hit the daily cap? |
| `daily_reward_claimed` | The player claims the daily gift on Home | `coins` (int) | Does the daily gift bring players back? |
| `config_assigned` | Right after the Remote Config fetch in Bootstrap | `assignment_id` (string), `level_duration` (int, seconds) | Which Game Override group is the player in? |

Standard events (`gameStarted`, `newPlayer`, `gameRunning`, …) are sent by Unity automatically and are not listed here.

## Funnel

From opening the game to finishing level 3 (each step counts players, not events):

`gameStarted` → `level_started` (`levelIndex` = 1) → `level_completed` (`levelIndex` = 1, `result` = won) → `level_completed` (`levelIndex` = 2, `result` = won) → `level_completed` (`levelIndex` = 3, `result` = won)

Question: at which level do most players stop?
