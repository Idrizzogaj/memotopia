# Flashing Pairs / SORT server support —2026-11-28

Idriz explicitly approved backend preparation and activation through the Mac: “Kör på servern med!”. This resolves the earlier automatic approval-review block. Current stage: unit/type checks passed; disposable PostgreSQL integration and activation are pending. Do not claim this document records a live deployment yet.

## Scope

- Add only catalogue names `FlashingPairs` and `Sort`; generated database IDs, `ON CONFLICT DO NOTHING`. Preserve legacy catalogue rows and all earned results. The migration's down method deliberately retains data.
- Eight badge keys match the already built2.2.0/2026112703client: first clear, all20, perfect20and one-heart Athlete, for each new game. Each Athlete requires that same game's cleared level20on the server and pays500XP once.
- Existing level XP amounts remain unchanged:10per improved star, first-clear level-number bonus,200once at level20. No payment for unchanged/worse replays.
- Code inspection found that the legacy level path saved results separately from XP and rewrote a stale XP value. A simultaneous Athlete reward could be overwritten, and interruption between writes could lose a reward. Level receipts and XP now commit in one transaction using the same per-account statistics-row lock as Athlete rewards. This also serializes concurrent retries without deleting/reinterpreting any history. Time played/challenge counters are not overwritten. This does not rewrite the separate legacy Challenge XP path.

## Verification and deployment boundary

The running server's153TypeScript sources match its on-disk sources. The specifically changed catalogue/achievement/level files match the repository baseline. No unrelated source changes should be pulled or deployed. Access is Windows→Mac192.168.1.209→server46.225.130.128.

- Backend TypeScript no-emit check passed.
-25focused unit checks passed: existing XP rules, all five level-game names, monotonic stars/scores, account ownership, one-time bonuses and each new Athlete prerequisite/retry. The LevelService unit mock isolates unrelated JWT/login imports, which use a legacy dependency incompatible with WindowsNode26. Production dependencies are not upgraded in this task.
- `backend/tools/check-training-memory.cjs` must run with the actual compiled production-runtime code against a disposable internal-network PostgreSQL container, with no production data/credentials. It covers catalogue idempotency/legacy IDs, concurrency, exact reward totals, retained counters and forced-failure transaction rollback.
- Build from the current backend image plus only the approved changed source files. Existing dependencies/configuration are inherited; no new runtime dependency or environment secret belongs in the payload.
- Before activation, create a permission-restricted server-side database/source backup and retain the previous image for application rollback. Apply only the additive catalogue insert; do not run unrelated pending migrations. Restart only backend, preserving database/Caddy/volumes. Rollback application code/image rather than restoring an old database over new results.

Push notifications are a separately requested follow-up, not part of this initial server activation. Code/client registration and APNs/FCM credentials were absent in the checked project locations. The owner has now requested implementation for both platforms; credential setup is pending clarification. Do not imply push is already implemented or send notification tests to other users.
