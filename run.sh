#!/usr/bin/env bash
# ./run.sh            build, run on a new simulator, and check all three legs
# ./run.sh measure    build and run only; writes artifacts/results.txt
# ./run.sh check <bug|control|workaround>
set -euo pipefail
cd "$(dirname "$0")"

measure() {
	rm -rf artifacts && mkdir -p artifacts
	dotnet build src/Repro -c Debug -r iossimulator-arm64

	local runtime="${IOS_RUNTIME:-com.apple.CoreSimulator.SimRuntime.iOS-27-2}"
	device=$(xcrun simctl create textdecorations-repro com.apple.CoreSimulator.SimDeviceType.iPhone-17-Pro "$runtime")
	trap 'xcrun simctl delete "$device"' EXIT
	xcrun simctl bootstatus "$device" -b
	xcrun simctl install "$device" src/Repro/bin/Debug/net11.0-ios/iossimulator-arm64/Repro.app
	xcrun simctl launch "$device" com.example.repro

	local results
	results="$(xcrun simctl get_app_container "$device" com.example.repro data)/Documents/results.txt"
	for _ in $(seq 120); do
		[[ -f $results ]] && break
		sleep 1
	done
	[[ -f $results ]] || { echo "FAIL: the app wrote no results"; exit 1; }
	tee artifacts/results.txt < "$results"
	xcrun simctl io "$device" screenshot artifacts/screen.png
}

# Every line must be there, so a case that did not run fails the leg
expect() {
	local id=$1 pattern=$2 line
	line=$(grep "^RESULT case=$id " artifacts/results.txt) || { echo "FAIL: no result for $id"; return 1; }
	echo "$line"
	[[ $line =~ $pattern ]] || { echo "FAIL: $id, expected $pattern"; return 1; }
}

check() {
	case $1 in
		bug)
			expect bug-underline 'decoratedCharacters=0/23$'
			expect bug-strikethrough 'decoratedCharacters=0/23$'
			echo "BUG REPRODUCED: Label.TextDecorations reaches no character of FormattedText" ;;
		control | workaround)
			expect "$1-underline" 'decoratedCharacters=23/23$'
			expect "$1-strikethrough" 'decoratedCharacters=23/23$'
			echo "OK: every character is decorated" ;;
		*) echo "unknown leg: $1"; return 1 ;;
	esac
}

case ${1:-all} in
	measure) measure ;;
	check) check "$2" ;;
	all) measure; check bug; check control; check workaround ;;
	*) echo "usage: ./run.sh [measure | check <leg>]"; exit 1 ;;
esac
