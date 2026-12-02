#!/bin/bash
# Memotopia: sign the last prepared export (see testflight-build.sh prepare) and install it straight on the iPhone. No TestFlight.
# Keep the iPhone unlocked and plugged in with the cable (a wireless install of 1.5 GB hangs).
set -euo pipefail
REPO="$HOME/Projects/memotopia"
OUT="$REPO/ios-build"
BUILD="$(cat "$OUT/last-build.txt")"
EXPORT="$OUT/TF-$BUILD"
APP="$OUT/DeviceBuild/Build/Products/Release-iphoneos/memotopia.app"
PHONE="2CB1A144-09A8-5249-908B-1CDDB7054B5B"
LOG="$OUT/phone-$BUILD.log"
fail() { printf '\nSTOPPED: %s\n' "$1"; exit 1; }
[ -d "$EXPORT" ] || fail "No prepared export. Run: bash ~/testflight-build.sh prepare"

printf '\n== 1/3 Unlock the keychain (type the Mac password)\n'
security unlock-keychain "$HOME/Library/Keychains/login.keychain-db" || fail "Keychain not unlocked"

printf '\n== 2/3 Build and sign build %s (5-10 minutes)\n' "$BUILD"
rm -rf "$OUT/DeviceBuild"
xcodebuild -project "$EXPORT/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS \
  -derivedDataPath "$OUT/DeviceBuild" -jobs 2 -allowProvisioningUpdates -allowProvisioningDeviceRegistration \
  DEVELOPMENT_TEAM=E838WX6KF8 CODE_SIGN_STYLE=Automatic ARCHS=arm64 ONLY_ACTIVE_ARCH=YES ENABLE_BITCODE=NO \
  GCC_STRICT_ALIASING=NO GCC_GENERATE_DEBUGGING_SYMBOLS=NO DEBUG_INFORMATION_FORMAT=dwarf IPHONEOS_DEPLOYMENT_TARGET=15.0 \
  > "$LOG" 2>&1 || { tail -n 25 "$LOG" | cut -c1-200; fail "Build or signing failed. Log: $LOG"; }
/usr/libexec/PlistBuddy -c 'Print :CFBundleVersion' "$APP/Info.plist" | grep -qx "$BUILD" || fail "Wrong build number in the app"
codesign --verify --deep --strict "$APP" || fail "Signature check failed"
echo "Built and signed"

printf '\n== 3/3 Install on the iPhone (cable, phone unlocked)\n'
xcrun devicectl device install app --device "$PHONE" "$APP" || fail "Install failed. Unlock the phone, check the cable and run this again."
xcrun devicectl device process launch --device "$PHONE" com.retention.memotopia || echo "Installed. Open Memotopia on the phone."
printf '\nDONE: Memotopia build %s is on the iPhone.\n' "$BUILD"
