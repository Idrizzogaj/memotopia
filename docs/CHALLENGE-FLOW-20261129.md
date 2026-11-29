> Current phone status: signed 2.2.0/2704 and verified signed backup are ready. The owner deleted the old app and reported no new icon. The stalled owner transfer was interrupted after verifying its exact process/device/app; a fresh unlocked-phone retry timed out after180seconds. Installation is not confirmed. A phone restart was requested; only the owner's idle CoreDevice connection process was refreshed, with no pairing or device-data changes. The Challenge server is active and verified.

# Challenge / Live review — 2026-11-29

## Approved behavior

- Ordinary Single and Match: the sender plays the first 90-second round before publishing an invitation. Only the first leg of Match is played; after that leg is settled, the recipient chooses game two. Invitations rejected by the recipient show `Rejected` and do not settle a win/loss/draw. Actual played time is still recorded once.
- `Online` offers an explicit `Live challenge` action. Its selection buttons say `LIVE · Single` / `LIVE · Match!`. Ordinary profile/search/favourite actions use recorded challenges, independently of whether the opponent happens to be online.
- Live: explicit Accept/Reject; Accept loads the original game directly. The inviter joins automatically after acceptance only while that explicitly selected Live match remains open. Both original game scenes must report ready. The server then fixes one common start four seconds ahead; the UI shows readiness, 3/2/1 and `LET'S GO!`. The 90-second clock starts at that common deadline. No automatic downgrade to a recorded round.
- Play/Waiting are real buttons in ongoing-match cards; actionable Live matches appear first. The home shortcut opens the only actionable match directly, or the inbox when several need a choice. History keeps its separate list and inline details.
- During the final ten seconds, known live/recorded opponent progress controls a light green/red background pulse: one second rising, one second falling. Drawn behind original content, never over card faces or input. Disabled while connecting, quitting, finished, tied or setting the first pace. Existing motion preference is respected.

## Contract and privacy

`SprintCreate.version=3` introduces a private `preparing` state for recorded first rounds. `invitationPublished=false` keeps an unfinished draft private even after withdrawal, expiry or blocking. The result receipt and transition to published/pending share the existing locked transaction. Repeated creates, starts and identical receipts are idempotent. Recipient read/start/respond cannot access a private draft. Existing version-2 clients retain their former invitation-first behavior.

Ready flags are added to the existing leg response. No schema migration, Unity/package upgrade or gameplay difficulty change. Existing per-pair locking, replay, outbox, forfeit and settlement logic remain in use.

Account changes and leaving the selected match clear automatic Live continuation. Invitations cannot interrupt native game scenes, Saga, Chain, Says, Focus or the new Training games. Push setup is deferred and excluded from the clean phone/server candidate.

## Verification

- Backend TypeScript compilation with existing dependencies.
- Disposable PostgreSQL using the exact running production Node-12 image, isolated internal Docker network and synthetic players. Tests cover private draft visibility/access, concurrent create retries, fixed clock, atomic publication, duplicate receipts, rejection counters, withdrawal/expiry/block privacy, Match chooser, explicit Live consent, no fallback, both-ready shared start, progress, timeout, version-2 compatibility and rematches. No production application/database changes.
- C# compilation with legacy iOS symbols; Unity 2022 editor compilation. Logic checks cover consent/action state, zero-score receipts, account/Live-continuation boundaries and pulse timing.
- Real Unity Play-mode test invokes the actual Accept button and verifies immediate loading, visible Syncing, delayed opponent readiness, full 3/2/1, LET'S GO, 90 seconds at start, connection freeze/recovery and timeout. Separate original Pairs/Boxes/Flash/Chain runs verify original controls, stage transitions, final-seconds background layer ordering, quit/input blocking and receipt retry. Phone/tablet captures reviewed. The pulse layer must remain first sibling after native controls resume their Start coroutine.

## Delivery status

Clean candidate is developed on local `codex/challenge-flow`, based on `f95bd52`, excluding deferred push. Push only `codex/saga`; merge the clean commit into it after validation so the clean candidate remains reachable without publishing another branch.

Server activation still requires Idriz's specific approval. Prepared image changes only four Challenge/entity source files, retains existing Node/dependencies, requires verified source/database backups, health checks and automatic rollback. No migration is needed. Do not deploy the broader Saga/push branch by accident.

Phone target is the already approved 2.2.0 / 2026112704. At this writing, unsigned native compilation/signing/installation are still pending. The owner enters the signing password locally. Confirm actual installed version after Wi-Fi installation; a reload is not proof. Latest signed 2703 backup is the verified `ios-build/Installed-2026112703.zip`; the old app directory/export/caches have been cleaned. Previous Wi-Fi attempts left the phone on 2701. No phone app or user data has been removed by the agent.

Only known generated Saga artifacts are eligible for ongoing cleanup; preserve imported caches when possible. A previous fresh Unity import reached shader compilation and was safely stopped by the low-space guard. Its imported artifacts were retained, so the scoped resume can start with 3.5 GiB and retains the 0.9 GiB stop guard. After export, clear isolated Temp before imported artifacts. Lossless LZ4HC player-data compression is enabled without changing texture formats or picture assets; measure the exported/built app before claiming a reduction.

## Verified candidate and merge

Clean phone/server source: `66f0f972f904fdb1caed26a1c6efe82813b468f0` (reachable through the Saga merge). Clean server test image: `memotopia-challenge-test:47705461b030`; its four source hashes are the activation manifest. This image contains no push integration. Specific owner approval for activation was requested while native compilation continued; do not activate until that answer arrives.

The broader Saga merge preserves deferred push work separately. Version-3 private drafts do not enqueue an invitation; publication enqueues exactly once in the same transaction as the result. A new real-PostgreSQL test forces queue failure, verifies that receipt/statistics/publication roll back together, then retries and verifies one invitation. Full existing push integration checks also passed on the production Node image, with fake provider and isolated database only. No push provider credentials or production registrations were used. Optional notification prompts are delayed until return from a recorded round and cannot cover Live loading/countdown.

The clean native 2704 build was started on the Mac after all original-game and Live tests passed. It uses Unity 2019, the clean candidate, marketing version 2.2.0 and imported cache retained from the interrupted build. It is unsigned until the owner runs the finish command locally. Check `ios-build/status-2026112704.txt` and `verified-build-2026112704.json` before claiming that it compiled, shrank or installed. Both phones need the new app to display the same new Live screens; old clients retain their old UI.

## Native build result

Unity2019 export and native Xcode compilation passed for clean candidate66f0f97. Verified 2.2.0/2026112704 app is 113.7 MiB, player data 61.9 MiB. Owner signing/installation and server activation remain pending. See [current installation instructions](SAGA-INSTALL-20261129.md). No phone installation or two-device match has been claimed.
