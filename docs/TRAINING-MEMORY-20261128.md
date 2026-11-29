> Current phone status: signed 2.2.0/2704 and verified signed backup are ready. The owner deleted the old app and reported no new icon. The stalled owner transfer was interrupted after verifying its exact process/device/app; a fresh unlocked-phone retry timed out after180seconds. Installation is not confirmed. A phone restart was requested; only the owner's idle CoreDevice connection process was refreshed, with no pairing or device-data changes. The Challenge server is active and verified.

> Latest server status: explicitly approved, activated and verified. See [TRAINING-SERVER-20261128.md](TRAINING-SERVER-20261128.md). Earlier pending-approval entries below are historical. Push notifications are a separate follow-up.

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


## Native build2703handoff

Frontend runtime commit399f6d6104a55673c36e6a4a829f682bc0389a54is pushed to codex/saga. Backend files were not changed or deployed; explicit approval remains pending after automatic approval review rejected the initial combined preparation script. The subsequently approved frontend-only preparation explicitly skipped all backend files. The user's latest request authorizes statistics/XP/badges as features, but do not infer the separately requested server-activation answer.

The isolated Mac test source has been updated from runtimeecf4466to399f6d6using23changed source/meta files,37,050compressed bytes, SHA256a3102708eda2dd541d27c8d9d0d1d84629e862864431a3a2da920251c98a7761. Every prior file was checked against its known base; all raw hash differences were verified as CRLF-only, then compared using normalized line endings. No substantive Mac edits were overwritten. Native local-only build overrides remain2.2.0/2026112703and Saga test-progress reset remains enabled. Source transfer did not rewrite unchanged textures, saving disk space.

The Mac confirmed source ready and6.52GiBfree; Unity2019export was launched. The running Windows command then intends to compile Xcode unsigned only after successful export. Before any later restart or cleanup, inspect actual Unity/xcodebuild processes and `ios-build/status-2026112703.txt`. Windows exec session30533was still active when fresh SSH/ping checks to192.168.1.209both timed out. This is an unknown build outcome, not a verified export/compile failure or success. A user network/wake question is pending. Do not start a parallel build or modify the source in flight.

Prepared generated scripts in `/Users/idrizzogaj/Projects/memotopia-saga-test-20261123/ios-build/`: export-saga-2026112703.sh, compile-saga-2026112703-unsigned.sh, finish-saga-2026112703.sh, install-saga-2026112703.sh and sign-install-saga-2026112703.sh. Do not tell the owner the app is ready to sign/install until export and actual native app version/privacy checks succeed. Signing password must be entered locally by the owner; never read Terminal/password input. Retained rollback archive: Installed-2026112702.zip, CRC and2.2.0/2702bundle metadata verified before cleanup.

After reconnect, read status/log phase and actual plist values first. Resume the already prepared build, preserving semantic version2.2.0and minimal counter2026112703. Export Info.plist can contain the normal PRODUCT_BUNDLE_IDENTIFIERplaceholder; the compiled app must identify ascom.retention.memotopia. No app has been installed or verified on the phone in this work yet.


## Update: native build2703compiled and verified

The owner woke the Mac and connectivity returned. Existing Unity process25134continued; no parallel build or source change was started. Unity2019.3.12f1export succeeded and Xcode unsigned arm64Release compilation returned0with BUILD SUCCEEDED. Status is now COMPILED_AWAITING_OWNER_SIGNING, overriding the earlier unknown network/build outcome. Windows exec session30533has completed0.

Actual compiled app metadata and source were checked: bundlecom.retention.memotopia, semantic version2.2.0, counter2026112703; both app and UnityFramework privacy manifests exist and parse; all changed C# source hashes match runtime commit399f6d6. No signing or phone installation has occurred yet. Native app path: ios-build/DeviceBuild-2026112703/Build/Products/Release-iphoneos/memotopia.app.

Between export and Xcode, the standing Saga cleanup approval was used only when no Unity/xcodebuild/devicectl process was active. Signed2702rollback ZIP was CRC/metadata-verified again, cache paths were resolved within the isolated test project and checked against project references. Removing only its regenerated PlayerDataCache/Artifacts raised available space2.52to4.05GiB; native compilation left2.62GiB. Original projects, source, signing and production archive backup were preserved.

The owner can now run `bash ~/Projects/memotopia-saga-test-20261123/ios-build/finish-saga-2026112703.sh` locally on the Mac, enter the keychain password themselves and keep the iPhone unlocked. The prepared installer checks actual installed2.2.0/2703through a bundle-filtered device query, reports verification pending if transport prevents that check, and launches the installed app with terminate-existing. Never claim it is on the phone before that succeeds. Preserve/back up the signed2703app before any subsequent cleanup.

Additional native UI previews were rendered on Windows from the unchanged game code using a temporary screenshot utility in the isolated validation project only. Files in the external review output: preview-FlashingPairs-study.png, preview-FlashingPairs-recall.png, preview-Sort-study.png, preview-Sort-recall.png and their instruction screens. No preview game result or server request was generated. The temporary utility is not committed or included in the phone build.

Backend activation remains unapproved/unchanged. New-game statistics and earned badges are saved locally; XP and server sync depend on the separately proposed catalogue/achievement support. The automatic approval review block and explicit pending approval from the previous handoff still apply.
