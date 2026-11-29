# Saga phone installation — 2026-11-29

Idriz deferred push notification setup and asked to clean the Mac, build the finished games,
and send them to his iPhone. No push provider activation, key creation, or push phone build occurred.

## Verified ready build

- The latest finished game source is frontend commit `399f6d6104a55673c36e6a4a829f682bc0389a54`.
  Frontend did not change again before documentation/backend commit `f95bd52`.
  The later `964a0c2` push integration is separate and is not included in this phone app.
- The isolated Mac project still matches all 17 changed game C# files from that source commit.
- The existing compiled app is **already signed** and passes `codesign --verify --deep --strict`:
  `ios-build/DeviceBuild-2026112703/Build/Products/Release-iphoneos/memotopia.app`.
  Actual metadata is `com.retention.memotopia`, marketing version **2.2.0**, build **2026112703**.
  It includes Flashing Pairs and SORT in Training, Athlete/statistics/XP integration,
  Saga result read protection and removal of the decorative boss star.
- Rebuilding identical game code or increasing the counter is unnecessary for installation.
  The earlier phase file says FAILED; that does not mean the completed signed binary is invalid.

## Completed cleanup

Mac test root: `/Users/idrizzogaj/Projects/memotopia-saga-test-20261123`.
No Unity, xcodebuild or devicectl process was active during cleanup. Source, signing,
other projects and account data were preserved.

Created `ios-build/Installed-2026112703.zip` (75,547,905 bytes), verified every ZIP member's CRC
and actual bundle/version metadata. Receipt: `ios-build/Installed-2026112703-verified.json`.
This signed backup and the current signed app are retained on the Mac.

Removed only generated Saga artifacts: completed `Saga-2026112703` Xcode export,
`DeviceBuild-2026112703/Build/Intermediates.noindex`, its ModuleCache, and older signed ZIPs
2501/2701/2702 after verifying the current signed backup. Reclaimed **2.66 GiB**;
free space at the final check was **3.03 GiB**. The export can be regenerated from source.
Do not run a full build simply because the export is absent. The old Unity2019 export headers
used for the earlier isolated push syntax test were inside that regenerable export.

An earlier streamed Windows TAR backup failed after 54,407,168 bytes. It has no verification
receipt and must not be treated as a backup. The CRC-verified Mac ZIP is the valid current backup.

## Phone remains unverified

Only the owner phone is authorized: CoreDevice ID `2CB1A144-09A8-5249-908B-1CDDB7054B5B`,
hardware UDID `00008140-001439920E41801C`. Device inventory still lists this paired phone,
but its tunnel is disconnected/unavailable. A successful cached details query is not proof
of an active transport.

One fresh install of the existing signed app was attempted using the verified owner UDID.
It failed immediately with CoreDeviceError **1011**, unable to locate the requested device.
No successful transfer, installed version query or launch was observed. Do not claim 2703
is installed. Do not repeat identical failed Wi-Fi attempts indefinitely or change pairing,
device data or other phones. Idriz has been asked to unlock the phone on the Mac's Wi-Fi,
or connect it with USB. Resume installation once the connection is available.

Scoped Mac status/logs: `ios-build/status-install-2703-20261129.json`,
`ios-build/install-2703-20261129.log` and the corresponding JSON.

Owner install-only command (no rebuild or signing password needed):

```bash
bash ~/Projects/memotopia-saga-test-20261123/ios-build/install-saga-2026112703.sh
```

The older `finish-saga-2026112703.sh` command now also detects the verified signed app when
the cleaned export is absent and forwards to install-only. This avoids a broken old command.
After a successful install, verify the exact bundle's installed **2.2.0 / 2026112703** metadata,
then launch that app. Keep the phone unlocked. No signing password should be read by the agent.
