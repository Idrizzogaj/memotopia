#!/bin/bash
# Memotopia: one command on the Mac = fetch the branch, export from Unity, compile, sign, upload to TestFlight.
# Run:  git -C ~/Projects/memotopia fetch -q origin codex/ui-refresh && git -C ~/Projects/memotopia show origin/codex/ui-refresh:tools/ios-mac-scripts/testflight-build.sh > ~/testflight-build.sh && bash ~/testflight-build.sh
# It asks for the Mac password once (to unlock the keychain for signing). Nothing is printed or stored about it.
set -euo pipefail
# Modes: (none) = everything | prepare = steps 1-4 (no password needed) | finish = steps 5-7 on the last prepared export
MODE="${1:-all}"
REPO="$HOME/Projects/memotopia"
BRANCH="origin/codex/ui-refresh"
VERSION="2.2.2"   # 2.2.1 is approved by Apple: its train is closed, new builds need a higher version
BUILD="$(date +%Y%m%d%H)"          # e.g. 2026120209, one per hour
LASTF="$HOME/Projects/memotopia/ios-build/last-build.txt"
# Apple refuses a build number that was used before (a second build in the same hour): always go one above the last one.
[ "$MODE" != finish ] && [ -f "$LASTF" ] && [ "$BUILD" -le "$(cat "$LASTF")" ] && BUILD=$(( $(cat "$LASTF") + 1 ))
[ "$MODE" = finish ] && BUILD="$(cat "$LASTF")"
TEAM="E838WX6KF8"
KEY_ID="VY674DZA95"
ISSUER="69a6de78-3b39-47e3-e053-5b8c7c11a4d1"
KEY_FILE="$HOME/.private_keys/AuthKey_${KEY_ID}.p8"
UNITY="/Applications/Unity/Hub/Editor/2019.3.12f1/Unity.app/Contents/MacOS/Unity"
OUT="$REPO/ios-build"
EXPORT="$OUT/TF-$BUILD"
LOG="$OUT/testflight-$BUILD.log"

cd "$REPO"
say() { printf '\n== %s\n' "$1"; }
fail() { printf '\nSTOPPED: %s\n' "$1"; exit 1; }

# Free disk space (old exports, caches, trash, earlier upload folders). Never touches the current export or last-build/last-commit.
clean() {
  find "$HOME/Library/Developer/Xcode/DerivedData" "$HOME/Library/Developer/Xcode/Archives" "$HOME/Library/Developer/Xcode/iOS DeviceSupport" "$HOME/Library/Caches" "$HOME/.Trash" -mindepth 1 -maxdepth 1 -exec rm -rf {} + 2>/dev/null || true
  find "$OUT" -maxdepth 1 \( -name 'upload-*' -o -name 'Sprint-*' -o -name 'CompileCheck' -o -name '*.xcarchive' \) -exec rm -rf {} + 2>/dev/null || true
  find "$OUT" -maxdepth 1 -name 'TF-*' ! -name "TF-$BUILD" -exec rm -rf {} + 2>/dev/null || true
}
# need <GB>: stop with a clear message if the Mac has less free space than that.
need() {
  local free; free="$(df -g /System/Volumes/Data | awk 'NR==2{print $4}')"
  echo "Free disk space: ${free} GB (need ${1} GB)"
  [ "$free" -ge "$1" ] || fail "Only ${free} GB free, need ${1} GB. Free more space (Pictures, Mail, old projects) and run again."
}
if [ "$MODE" != finish ]; then
say "1/7 Free disk space (old exports and caches, nothing else)"
pgrep -f "Unity -batchmode" >/dev/null && fail "Another Unity export is running. Wait for it and run again."
rm -rf "$OUT"/Sprint-* "$OUT"/TF-* "$OUT"/CompileCheck "$HOME"/Library/Developer/Xcode/DerivedData/* 2>/dev/null || true
df -h / | tail -1

say "2/7 Fetch the code from the branch ($BRANCH)"
git fetch -q origin codex/ui-refresh || fail "git fetch failed (no GitHub access from this Mac?)"
echo "Commit $(git rev-parse --short "$BRANCH")"
# Assets only (not Assets/Editor: the Mac keeps its own build script there), without switching the Mac's own branch.
git archive "$BRANCH" frontend/Assets | tar -x --exclude='frontend/Assets/Editor' -C "$REPO"
rm -f frontend/Temp/UnityLockfile

say "3/7 Set version $VERSION and build $BUILD"
F=frontend/Assets/Editor/MemotopiaBuild.cs
sed -i '' -E \
  -e "s/bundleVersion = \"[0-9.]+\"/bundleVersion = \"$VERSION\"/" \
  -e "s/buildNumber = \"[0-9]+\"/buildNumber = \"$BUILD\"/" \
  -e "s#ios-build/[A-Za-z0-9_-]+\"#ios-build/TF-$BUILD\"#" "$F"
grep -n 'bundleVersion\|buildNumber\|ios-build/' "$F" | cut -c1-150
# The Mac keeps its own build script, so take the start scene (falling-drop logo film) into the build here.
sed -i '' -E -e 's# && !s\.path\.EndsWith\("/SplashScene\.unity"\)##' "$F"
if grep -q 'EndsWith("/SplashScene.unity")' "$F"; then fail "Could not put SplashScene into the build ($F)"; fi
echo "SplashScene is in the build"

say "4/7 Unity export (10-20 minutes)"
"$UNITY" -batchmode -nographics -quit -projectPath "$REPO/frontend" -executeMethod MemotopiaBuild.BuildIOS -logFile "$LOG" || true
ERR="$(grep -c 'error CS' "$LOG" || true)"
[ "$ERR" = "0" ] || { grep 'error CS' "$LOG" | sort -u | head -8 | cut -c1-220; fail "Unity compile errors ($ERR). Log: $LOG"; }
[ -d "$EXPORT" ] || fail "Unity export folder is missing. Log: $LOG"
echo "$BUILD" > "$OUT/last-build.txt"
git rev-parse --short "$BRANCH" > "$OUT/last-commit.txt"
fi
[ "$MODE" = prepare ] && { printf '\nPREPARED: build %s is exported. Now run the finish step.\n' "$BUILD"; exit 0; }
[ -d "$EXPORT" ] || fail "Nothing prepared yet."
COMMIT="$(cat "$OUT/last-commit.txt")"

say "5/7 Unlock the keychain (type the Mac password)"
security unlock-keychain "$HOME/Library/Keychains/login.keychain-db" || fail "Keychain not unlocked"

say "6/7 Build and sign the archive (5-10 minutes)"
clean; need 8
ARCHIVE="$OUT/Memotopia_${VERSION}_${BUILD}.xcarchive"
xcodebuild -project "$EXPORT/Unity-iPhone.xcodeproj" -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS \
  -archivePath "$ARCHIVE" -jobs 2 -allowProvisioningUpdates \
  -authenticationKeyPath "$KEY_FILE" -authenticationKeyID "$KEY_ID" -authenticationKeyIssuerID "$ISSUER" \
  DEVELOPMENT_TEAM="$TEAM" CODE_SIGN_STYLE=Automatic ARCHS=arm64 ONLY_ACTIVE_ARCH=YES ENABLE_BITCODE=NO \
  GCC_STRICT_ALIASING=NO GCC_GENERATE_DEBUGGING_SYMBOLS=NO DEBUG_INFORMATION_FORMAT=dwarf IPHONEOS_DEPLOYMENT_TARGET=15.0 \
  archive > "$OUT/archive-$BUILD.log" 2>&1 || { tail -n 25 "$OUT/archive-$BUILD.log" | cut -c1-200; fail "Archive failed. Log: $OUT/archive-$BUILD.log"; }
echo "Archive OK"

say "7/7 Upload to TestFlight"
rm -rf "$HOME/Library/Developer/Xcode/DerivedData"/* 2>/dev/null || true; find "$OUT" -maxdepth 1 -name 'upload-*' -exec rm -rf {} + 2>/dev/null || true
need 4
PLIST="$OUT/UploadOptions-$BUILD.plist"
cat > "$PLIST" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>method</key><string>app-store-connect</string>
<key>destination</key><string>upload</string>
<key>teamID</key><string>$TEAM</string>
<key>signingStyle</key><string>automatic</string>
<key>uploadSymbols</key><true/>
<key>manageAppVersionAndBuildNumber</key><false/>
</dict></plist>
EOF
xcodebuild -exportArchive -archivePath "$ARCHIVE" -exportOptionsPlist "$PLIST" -exportPath "$OUT/upload-$BUILD" -allowProvisioningUpdates \
  -authenticationKeyPath "$KEY_FILE" -authenticationKeyID "$KEY_ID" -authenticationKeyIssuerID "$ISSUER" \
  > "$OUT/upload-$BUILD.log" 2>&1 || { tail -n 25 "$OUT/upload-$BUILD.log" | cut -c1-200; fail "Upload failed. Log: $OUT/upload-$BUILD.log"; }
tail -n 4 "$OUT/upload-$BUILD.log" | cut -c1-200
printf '\nDONE: Memotopia %s (%s), commit %s, was uploaded. Apple processes it for 10-30 minutes, then it shows in TestFlight.\n' "$VERSION" "$BUILD" "$COMMIT"
