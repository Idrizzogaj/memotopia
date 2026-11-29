# Challenge server activation — 2026-11-29

Idriz explicitly approved the server work after reviewing the tested Live flow. Activated only the four-file clean candidate via Windows → owner Mac → server. No push activation, package/Node upgrade, schema migration, test account creation or store publication.

## Verified deployment

- Status: **DEPLOYED_AND_VERIFIED**.
- Clean source: `66f0f972f904fdb1caed26a1c6efe82813b468f0`, reachable through `codex/saga`.
- Running image: `sha256:061dc46551037f69cd1d2a8b3c2a32adce28bd3d3b15a94f453e75c523f29c19`. Standard production tag remains `memotopia-backend`; the tested content is also tagged `memotopia-challenge-test:47705461b030`.
- Prior image: `sha256:95d66828d4536db949895cf6ca4cfa63e43ae1e670ef435cad1676c9dd452e97`. Retained rollback tag: `memotopia-backend-rollback:challenge-47705461b030`.
- Only source files changed: sprint entity/state interface, SocialService, SprintController and SprintService. Running container source hashes matched the tested manifest. Previous Training/XP/badge functionality remains inherited from the verified base image.
- Public health returned 200 with uptime. Unauthenticated `/sprints` and `/sprints/social` returned 401. Existing version-2 clients remain supported; new version-3 clients use private preplayed rounds, explicit Live acceptance and both-ready common start.

## Backups and audit

Private server audit directory: `/opt/memotopia/backups/challenge-test-20261129-47705461b030`.
The full database dump `database-before-challenge.sql.gz` was generated successfully and verified with gzip; source archive `source-before-challenge.tgz` and prior image were retained before restart. Backups are private (0600) and must never be read into chat or copied into Git. No database content was printed or changed by this activation.

`state.json` records active/base/rollback images and four before/after source hashes; `activation.log` records the scoped rollout. Activation included an immediate application rollback path if verification failed; it was not needed. A later rollback after version-3 traffic requires review of private drafts and client compatibility: the earlier version-2-only application does not understand their visibility flag. Do not blindly restore that older image after new drafts have been created.

## Phone status

The owner reported deleting the previous app. A fresh install may require signing in again. The owner then signed 2.2.0/2026112704 locally; its verified signed ZIP and receipt exist on the Mac. The owner's Wi-Fi installation was observed running (`INSTALLING`, device tunnel/usage assertion acquired). Completion and a real two-phone Live match are still unverified. Do not restart the owner's in-flight command or infer success from an app icon/reload. Follow [current installation status](SAGA-INSTALL-20261129.md).

## Subsequent phone update

Server activation remains complete. The owner's transfer stalled; the fresh install retry also timed out at180seconds with the phone confirmed unlocked. The profile/signature are valid for the owner device. A phone restart was requested before another meaningful attempt. No successful installation or two-phone test is claimed. See the current banner in [SAGA-INSTALL-20261129.md](SAGA-INSTALL-20261129.md).

## Final phone result

After the owner restarted/unlocked the iPhone, the same signed2704 package installed in7.664seconds, device metadata verified2.2.0/2026112704, and launch succeeded. Final status `INSTALLED_VERIFIED_AND_LAUNCHED`. Server activation remains verified. No actual two-player Live match has yet been observed by the agent. See the latest installation banner for evidence paths.
