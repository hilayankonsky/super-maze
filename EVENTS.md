# Event plan: Super Maze

Every custom event the game sends to Unity Analytics, the question each one answers, and the funnel we track.
Event and parameter names are snake_case and must match Event Manager (`development`) letter by letter.

## Custom events

| Event | When it is sent | Parameters (type) | Question it answers |
| --- | --- | --- | --- |
| `level_started` | The Level screen opens (a new attempt or a retry) | `level_index` (int) | How many players try each level, and how many times? |
| `level_completed` | The win or lose screen appears | `level_index` (int), `result` (string: `won` / `lost`), `time_sec` (int), `stars` (int: 0–3) | Which level is too hard, and do players finish within the 2-minute target? |
| `boost_used` | A selected bonus is used up when an attempt starts | `boost_id` (string: `extra_time` / `defense_bubble` / `remove_item`), `level_index` (int) | Which bonuses do players rely on, and on which levels? |
| `upgrade_bought` | An upgrade purchase succeeds in the shop | `upgrade_id` (string: `shoes` / `flashlight`), `new_level` (int: 2–5), `price` (int) | Do players spend coins on permanent upgrades, and how far do they get? |
| `boost_bought` | A bonus purchase succeeds in the shop | `boost_id` (string), `price` (int) | Does anyone use the bonus shop, and which bonus sells best? |
| `daily_reward_claimed` | The player claims the daily gift on Home | `coins` (int) | Does the daily gift bring players back? |
| `config_assigned` | Right after the Remote Config fetch in Bootstrap | `assignment_id` (string), `level_duration` (int, seconds) | Which Game Override group is the player in? |

Standard events (`gameStarted`, `newPlayer`, `gameRunning`, …) are sent by Unity automatically and are not listed here.

## Funnel

From opening the game to finishing level 3 (each step counts players, not events):

`gameStarted` → `level_started` (`level_index` = 1) → `level_completed` (`level_index` = 1, `result` = won) → `level_completed` (`level_index` = 2, `result` = won) → `level_completed` (`level_index` = 3, `result` = won)

Question: at which level do most players stop?
