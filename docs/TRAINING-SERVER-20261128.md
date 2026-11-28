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


## Deployed and verified

Backend source commit254a2d1d1ba771fc4bf1d4613d103b5004a31125was built from the exact prior production image with only four approved TypeScript source additions/changes. Existing dependencies, configuration and unrelated source were inherited. No package/runtime upgrade or remote dependency download occurred.

The real compiled runtime passed the disposable PostgreSQL integration: migration twice plus non-destructive down, legacy catalogue IDs, eight keys, level improvement/replay XP, five concurrent retries, simultaneous ordinary/Athlete rewards, exactly one500XP receipt, unchanged time/challenge counters, legacy Pairs and an injected database failure rolling back both the result and XP. The isolated test database used RAM and a private internal Docker network; no real account/data or production credentials were used.

Activation completed through the Mac. Before changing code/image, a gzip-verified database backup and source archive were saved with restricted permissions outside Git. A rollback image was retained. Only backend was recreated; PostgreSQL, Caddy and their volumes were preserved. The new receiver became healthy before the additive catalogue insert enabled client uploads. Running source hashes match all four payload files. Public health returned200and both new level routes still return401without authentication.

Catalogue:1Flash,2Pairs,3Boxes unchanged; generated4FlashingPairs and5Sort. Active image sha256:95d66828d4536db949895cf6ca4cfa63e43ae1e670ef435cad1676c9dd452e97. Rollback image memotopia-backend-rollback:training-512d06109ad5. Protected server-side audit/backup directory /opt/memotopia/backups/training-server-20261128-512d06109ad5, state DEPLOYED_AND_VERIFIED. Backup contents/credentials must never be printed or committed.

The already compiled iPhone2.2.0/2026112703client can discover the new catalogue and flush saved results/badges; no additional client build is required just for this backend activation. This does not assert that the owner has installed273or that any particular real account has earned/synced XP yet. Server changes do not erase Saga or Training progress.

Push follow-up: Idriz explicitly requested implementation and said he needs help creating the APNs key/Firebase project. No existing push credentials were found in the known Memotopia server credential folders; only file/configuration presence was checked, never secret values. Push code is not deployed as part of this completed Training update. Next work is notification implementation plus owner-assisted provider setup, with no secrets in Git/chat and no unsolicited tests to other users.
