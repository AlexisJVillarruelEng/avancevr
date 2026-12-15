#!/usr/bin/env bash
# Builds TalentAR for iOS and installs it on the connected iPhone.
# Needs: Unity 6000.7.0f1 + iOS Build Support, Xcode, iPhone connected by cable with Developer Mode on.
# Usage: Tools/build_ios.sh            (build + install)
#        Tools/build_ios.sh --no-install
set -euo pipefail
cd "$(dirname "$0")/.."

UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}"
TEAM="$(cat Assets/TalentAR/Editor/AppleTeamId.txt 2>/dev/null || true)"
[ -x "$UNITY" ] || { echo "Unity not found at $UNITY (set UNITY=...)"; exit 1; }
xcodebuild -version >/dev/null 2>&1 || { echo "Xcode is required: install it and run 'sudo xcode-select -s /Applications/Xcode.app'"; exit 1; }
[ -n "$TEAM" ] || { echo "Put your Apple Team ID in Assets/TalentAR/Editor/AppleTeamId.txt"; exit 1; }

mkdir -p Builds
echo "1/3 Unity -> Xcode project"
"$UNITY" -batchmode -quit -projectPath . -buildTarget iOS \
  -executeMethod TalentAR.EditorTools.TalentARBuild.BuildIOS -logFile Builds/unity_ios.log
echo "    log: Builds/unity_ios.log"

echo "2/3 Xcode build (automatic signing, team $TEAM)"
xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release \
  -destination 'generic/platform=iOS' -derivedDataPath Builds/iOS-dd \
  -allowProvisioningUpdates DEVELOPMENT_TEAM="$TEAM" CODE_SIGN_STYLE=Automatic \
  build | tail -5

APP="$(find Builds/iOS-dd/Build/Products/Release-iphoneos -maxdepth 1 -name '*.app' | head -1)"
echo "    app: $APP"
[ "${1:-}" = "--no-install" ] && exit 0

echo "3/3 Install on the connected iPhone"
xcrun devicectl list devices --json-output Builds/devices.json >/dev/null 2>&1 || true
DEVICE="$(python3 -c "import json;d=json.load(open('Builds/devices.json'))['result']['devices'];c=[x['identifier'] for x in d if x.get('hardwareProperties',{}).get('reality')=='physical' and (x.get('connectionProperties',{}).get('tunnelState')=='connected' or x.get('connectionProperties',{}).get('transportType')=='wired')];print(c[0] if c else '')" 2>/dev/null || true)"
[ -n "$DEVICE" ] || { echo "No iPhone connected (cable + trust + Developer Mode)."; exit 1; }
xcrun devicectl device install app --device "$DEVICE" "$APP"
echo "Installed. First launch: Settings > General > VPN & Device Management > trust your developer certificate."
