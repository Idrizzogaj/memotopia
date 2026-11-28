# Training: Flashing Pairs and SORT —2026-11-28

## Approved behavior

- Flashing Pairs is a Memory game in Training, outside Saga. Level1shows2identical pairs for3seconds. Each level adds1pair and1study second: level20has21pairs/42cards and22study seconds. Then every card is hidden in its original position;60seconds recall. Ordinary rounds have the existing Training default of5hearts, with one lost for a mismatched pair.
- SORT is also in Training, reusing the exact Saga grid, image swaps and DONE grading. Level1:5pictures/10study seconds. Level20:25pictures/35study seconds. The owner chose adapting the intermediate curve to these endpoints; rounded linear interpolation increases images/time at every level. Recall is always60seconds; ordinary rounds have3hearts. Wrong DONE costs one heart and shakes the unchanged attempted order. Swaps themselves cost nothing; only DONE ends a correct round.
- Both have20ordinary levels and the native Memory Athlete tile. As in existing Training, level20is directly selectable and clearing it unlocks the Athlete trial. That extra trial uses the hardest picture/study settings,60seconds recall and the usual single heart. Clearing it earns its own one-off500XP receipt, after server prerequisite sync.
- The owner's later requests supersede the initial local-only/no-statistics approval: include badges, Memory Athlete, statistics and XP for both.
- Saga's existing route/rules remain unchanged. Its decorative boss star was already removed in ecf4466; the new build carries that change. Saga victories additionally ignore result-button input for two seconds, then wait indefinitely for MAP/REPLAY. No automatic result timeout.

## Persistence and rewards

The shared TrainingMemoryGame controller reuses native level/result prefabs, card faces, hearts, Athlete tile and the existing SagaPairsBoard/SagaSortBoard adapters. The latter names describe their origin; they are also reused by these Training games. Picture-only sessions do not overwrite the player's saved content choice.

Ordinary wins use account-scoped LevelProgress entries named `FlashingPairs` and `Sort`, not invented numeric game IDs. Best stars/scores remain monotonic and pending results survive offline play. MemoryStatisticsPanel reads those actual awarded levels/stars; it does not invent past attempts, accuracy, play time or wins. The existing server level endpoint awards XP for improvements only:10per improved star, a first-clear level-number bonus and200once for level20. Replays of an unchanged result pay0.

Four new badges per game: first completed level, all20levels, all20with3stars, and the one-heart Athlete trial. Existing Memotopia badge art is reused. The server must register the two game catalogue names and eight achievement keys; no original progress or game IDs are replaced.

A successful server GET for each new catalogue name enables its uploads for that account/session. Until then, new results/badges remain in the durable local outboxes and legacy games can still upload. The Athlete reward waits for level20to sync before its request. No speculative local XP is credited. The server activation proposal is prepared separately and awaits explicit owner approval after automatic approval review stopped a combined frontend/backend preparation script. No rejected action executed.

## Validation

Isolated project: C:/Users/IdrZog_MEM/SagaReview-20261123, product MemotopiaSagaValidation. All fixtures use fictional19999998xxaccounts and disable new-game networking.

- TrainingMemoryValidation.Validate: all20curves; normal hearts; phone/tablet and first/last boards; identical faces and stationary hidden recall; SORT swaps/DONE; separate timers; pause; timeout; account isolation; correct native results; stale/double result callbacks; local level/statistics/badge evidence; Athlete prerequisites and outboxes; unchanged legacy records/Saga route.
- TrainingMemoryPlayDriver.Begin: actual runtime countdown and pointer input, native drag/drop, mismatch hearts, DONE, manual result navigation, stale callback protection and owner cancellation.
- SagaPlayDriver.BeginMap: two-second read protection, manual MAP/REPLAY, scroll/unlock, motion-off and boss synaptic discharge.
- Legacy C# compiler uses old Unity symbols with2022reference assemblies; it is not a substitute for the actual Mac Unity2019export.

Passed: validate-training-memory-rewards-final-20261128.log, play-training-memory-v2-20261128.log (observed first study3.01seconds), validate-saga-with-training-20261128.log, compile-training-memory-legacy-20261128.log and play-result-read-time-20261128.log. Final first/last phone/tablet study/result screens were rendered and inspected; long result headings and the SORT phase/HUD overlap were corrected. The final reward test also checks saved untimed preferences: new games remain timed, keep that preference unchanged and can still earn their Athlete receipt. Native Mac Unity2019export/phone build is still pending. Backend activation remains awaiting explicit approval; do not claim new-game XP has already been credited on the live server.

No store submission. New phone counter must be the minimal next counter2026112703, with semantic version2.2.0. Retain signed2702rollback ZIP. The Mac cleanup retained it and removed only the approved generated2702export/DerivedData/PlayerDataCache; free space then6.55GiB. Do not remove original-project caches or unrelated projects.
