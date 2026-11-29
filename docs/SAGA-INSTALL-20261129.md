> Update 2026-11-29: the owner signed 2704 and its verified signed ZIP/receipt exist. Wi-Fi installation is currently running; completion remains unverified. The owner reported deleting the old phone app. The Challenge server is now active and verified; see [CHALLENGE-SERVER-20261129.md](CHALLENGE-SERVER-20261129.md). Native compile figures below remain valid.

# Saga phone installation — current 2026-11-29

## Verified 2704 native build

The isolated Mac project has successfully exported with Unity 2019.3.12f1 and compiled with Xcode. Status: **COMPILED_AWAITING_OWNER_SIGNING**. Marketing version **2.2.0**, build **2026112704**, bundle `com.retention.memotopia`. No store upload.

Clean source: `66f0f972f904fdb1caed26a1c6efe82813b468f0`, reachable through `codex/saga`. It includes the finished Flashing Pairs/SORT Training games, Athlete/statistics/XP integration, Saga result protection and the reviewed Challenge/Live flow. Deferred push integration is excluded. See [CHALLENGE-FLOW-20261129.md](CHALLENGE-FLOW-20261129.md).

Actual unsigned app: **113.7 MiB**, with **61.9 MiB** losslessly compressed Unity player data. Previous raw signed app was about 1.5 GB. Texture formats and original picture assets were not changed. Free Mac space after compile: **3.98 GiB**. Evidence: `ios-build/verified-build-2026112704.json`; full source hashes: `ios-build/source-verified-2026112704.json`.

## Owner signing and installation

Idriz approved the four-file Challenge activation on 2026-11-29. It is deployed and verified; see [CHALLENGE-SERVER-20261129.md](CHALLENGE-SERVER-20261129.md). Version-3 Challenge/Live can now use the server. Existing Training rewards are already active on the server. Push remains deferred.

The owner signs locally and enters the Mac keychain password directly in Terminal; the agent must not read, print or store it. The existing export and compiled products are reused:

```bash
bash ~/Projects/memotopia-saga-test-20261123/ios-build/finish-saga-2026112704.sh
```

Only the owner iPhone is authorized: CoreDevice ID `2CB1A144-09A8-5249-908B-1CDDB7054B5B`, hardware UDID `00008140-001439920E41801C`. Keep it unlocked on the Mac's Wi-Fi. Verify installed **2.2.0 / 2026112704** after transfer, then launch; a reload is not proof. Installation and a real two-phone Live match are not yet verified. Both phones need the new app for identical new Live screens. No phone app or user data has been removed by the agent. Saga resets once on first open in this new approved test build.

## Cleanup and retained backup

Latest prior signed app is retained as CRC-verified `ios-build/Installed-2026112703.zip` (75,547,905 bytes), with `Installed-2026112703-verified.json`. The old 2703 app directory/export were subsequently removed with owner approval; the old install-only/finish-2703 commands must not be treated as current instructions. The incomplete Windows TAR has no valid receipt and is not a backup.

Completed cleanup was limited to generated Memotopia/Saga artifacts: prior Saga exports/builds/older ZIPs; isolated Library/Temp/Obj; original Memotopia Library/Artifacts; later isolated PlayerDataCache/Artifacts after export. Source, signing, user data, other projects and the Windows production-release archive backup were preserved. Always verify the latest signed ZIP before further cleanup and check for active processes.

The first clean import was stopped safely at low disk space. Its imported cache was reused for this export. The exact PBX file-path check confirmed that `CustomTemplate` is a project name, not a reference to the frontend Temp directory; no referenced files were removed. Unity's old resolver attempted a redundant CocoaPods install because `/opt/homebrew/bin` was absent from the noninteractive PATH. The existing `/opt/homebrew/bin/pod` was found afterward; this export has no Podfile and native compilation passed. Future exports should use the existing tool's PATH rather than installing another Ruby/CocoaPods. Do not rebuild the already verified 2704 export unnecessarily.
