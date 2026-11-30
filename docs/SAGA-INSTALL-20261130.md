# Saga test build 2705 — 2026-11-30

Unity 2019.3.12f1 export and Xcode Release arm64 compilation passed. Current phase: **COMPILED_AWAITING_OWNER_SIGNING**. Marketing version **2.2.0**; build **2026112705**, a minimal increment from 2704. Signing and installation are not yet verified, and the last verified installed owner-phone build remains 2704. No store upload.

## Source and included changes

Clean source commit: `84412a6687f0f4368d34dfb2452873130c360020`, reachable through `codex/saga`. It is the previously delivered clean `66f0f97` candidate plus the scoped Flashing Pairs picture/match patch (`350d3e1`, clean cherry-pick `f49f7f6`) and minimal start-screen patch (`40cfcbb`, clean cherry-pick `84412a6`). The broader Saga HEAD contains deferred push work and must not be used accidentally for this delivery. No new server change was needed.

- Flashing Pairs pictures are capped at the original Pairs prefab's native size; dense boards still shrink to fit. Found pairs stay face-up and non-interactable. Ordinary Saga Pairs retains its existing policy.
- SORT and Flashing Pairs show short instructions only on level 1. Later levels and Athlete have START and the existing top back arrow. The introductory LEVELS button, repeated specifications and added phase labels are removed; the numeric timer, hearts, SORT position numbers and DONE remain.
- Gameplay curves, timers, hearts, rewards, statistics and account isolation retain their tested behavior. Prior Windows validation is documented in [FLASHING-PAIRS-20261129.md](FLASHING-PAIRS-20261129.md) and [TRAINING-START-20261130.md](TRAINING-START-20261130.md).

## Native verification

The built bundle identifier is `com.retention.memotopia`; both version plist fields were checked. Root and UnityFramework privacy manifests parse successfully. The losslessly compressed UnityFS player-data archive was verified. Unsigned app size: **113.7 MiB**; compressed player data: **61.9 MiB**. Free Mac space after compilation: **10.86 GiB**.

Evidence in the isolated Mac project's `ios-build`: `verified-build-2026112705.json`, `source-verified-2026112705.json`, `unity-2026112705.log`, `xcode-2026112705-unsigned.log`, `status-2026112705.txt`. The source manifest was rechecked before the retry. These generated files and the app remain outside Git.

The first import stalled inside the old assembly updater: nine exited children remained unreaped and the main thread waited without log progress. Only the exact agent-started Unity process for this project/build was stopped. Its logs/helper were preserved as `.before-import-retry`. A scoped retry used Unity's documented `-disable-assembly-updater` only for those nine existing assemblies: five resolver DLLs matched the clean source hashes, and the Unity Analytics 3.3.5 / Ads 3.4.4 package versions were checked. No Unity/package upgrade or source-library replacement was performed. See [Unity 2019.3 command-line documentation](https://docs.unity3d.com/2019.3/Documentation/Manual/CommandLineArguments.html). The compiler and native build then passed; this does not establish a general cause or fix for every updater hang.

The retry retained all caches: automatic cache removal was disabled following the owner's request for a read-only cleanup review. The earlier approved cleanup removed only the generated 2704 export/DeviceBuild directories after full ZIP CRC, exact version and source-signature receipt checks. The verified signed 2704 ZIP/receipt and prior 2703 backup remain. Source, signing and phone data were not removed.

## Owner signing and installation

Run locally on the Mac; the owner enters their keychain password directly, never through chat:

```bash
bash ~/Projects/memotopia-saga-test-20261123/ios-build/finish-saga-2026112705.sh
```

The script reuses the compiled export, signs it, verifies deep/strict codesigning and a complete signed ZIP backup, and installs only on the authorized owner iPhone. Keep the phone unlocked and on the Mac's network. Installation uses a 180-second bound, then queries the actual installed version and launches it. A reload is not proof of installation. Preserve the signed app and logs if Wi-Fi stalls; do not rebuild or unpair blindly. Previous 2704 delivery succeeded after an owner phone restart and needs no source/signing repair.

The new test build resets only the current owner's Saga progress once on first Saga entry, as already requested. Training progress, statistics, badges, other accounts and settings remain separate; never use PlayerPrefs.DeleteAll. Real two-phone Live testing and push setup remain separate outstanding checks.
