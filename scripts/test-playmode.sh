#!/usr/bin/env bash
# Runs the tests that need the engine, headless: Unity in batch mode with the
# Test Framework's -runTests, no editor window.
#
#   scripts/test-playmode.sh [filter]
#
# What runs is the test assemblies of our own packages, on the Test Runner's
# EditMode platform:
#   - Packages/*/UnityTests/  the world played in ClientSim. They are edit-mode
#     tests that open the generated scene and enter play mode themselves, which
#     is why the platform is EditMode and the script is named for what they do.
#   - Packages/*/Tests/       the engine-free tests scripts/test.sh runs with
#     plain dotnet, here under Unity's own NUnit.
#
# `filter` is passed to -testFilter: a test name, a class name or a
# semicolon-separated list (Wirenook.World.UnityTests.WorldPlayTests).
#
# Run scripts/unity-batch.sh Wirenook.World.Editor.WorldBuild.Rebuild first if
# the generator changed; the tests play the scene that is on disk.
#
# The run directory is Logs/tests/<time>/ with unity.log and results.xml
# (NUnit 3 format).
#
# Environment:
#   UNITY            as for scripts/unity-batch.sh
#   TEST_PLATFORM    EditMode (default) or PlayMode
#   TEST_ASSEMBLIES  semicolon-separated assembly names, instead of our own
#   TEST_TIMEOUT     seconds before Unity is killed (default 1800)
#
# Exit status: 0 all passed; 1 Unity failed before running tests (compile
# errors; the log's findings are printed); 2 a test failed, or the project is
# open in another Unity; 124 timeout (TEST_TIMEOUT seconds, default 1800).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')
unity="${UNITY:-C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe}"
if [ ! -f "$unity" ]; then
    echo "test-playmode: no Unity at '$unity'; set UNITY to the $version editor" >&2
    exit 2
fi
if [ -e Temp/UnityLockfile ] && ! rm -f Temp/UnityLockfile 2>/dev/null; then
    echo "test-playmode: this project is open in another Unity; batch mode needs it closed" >&2
    exit 2
fi

native() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi
}

run="Logs/tests/$(date +%Y%m%d-%H%M%S)"
mkdir -p "$run"
printf '%s\n' "$run" > Logs/tests/last.txt

# No -quit: the test run ends the editor itself, and -quit would end it first.
arguments=(-batchmode -projectPath "$(native "$PWD")" -logFile "$(native "$PWD/$run/unity.log")"
    -runTests -testPlatform "${TEST_PLATFORM:-EditMode}" -testResults "$(native "$PWD/$run/results.xml")")
[ $# -lt 1 ] || arguments+=(-testFilter "$1")

# Only our own test assemblies. Left to itself the Test Runner also runs the
# tests the VRChat SDK ships inside its packages, which take a minute and
# include one that fetches documentation pages from the internet.
# "Our own" is what git would track: the Packages/.gitignore allowlist decides.
assemblies="${TEST_ASSEMBLIES:-}"
[ -n "$assemblies" ] || assemblies=$(git ls-files --cached --others --exclude-standard -- \
        'Packages/*/Tests/*.asmdef' 'Packages/*/UnityTests/*.asmdef' \
    | grep -v '^Packages/com\.vrchat\.' \
    | while read -r definition; do
        sed -n 's/^ *"name": *"\([^"]*\)".*/\1/p' "$definition"
    done \
    | paste -sd';' -)
# And those of our packages that live in a neighbouring repository and are
# referenced in place (Packages/manifest.json, "file:../../<repo>/Packages/<id>").
neighbours=$(sed -n 's/^ *"net\.wirenook\.[^"]*": *"file:\(.*\)",\{0,1\}$/\1/p' Packages/manifest.json \
    | while read -r package; do
        find "Packages/$package/Tests" "Packages/$package/UnityTests" -name '*.asmdef' 2>/dev/null || true
    done \
    | while read -r definition; do
        sed -n 's/^ *"name": *"\([^"]*\)".*/\1/p' "$definition"
    done \
    | paste -sd';' -)
[ -z "${TEST_ASSEMBLIES:-}" ] && [ -n "$neighbours" ] && assemblies="$assemblies;$neighbours"
if [ -z "$assemblies" ]; then
    echo "test-playmode: no test assemblies under Packages/*/Tests or Packages/*/UnityTests" >&2
    exit 2
fi
arguments+=(-assemblyNames "$assemblies")

started=$(date +%s)
status=0
timeout "${TEST_TIMEOUT:-1800}" "$unity" "${arguments[@]}" || status=$?
elapsed=$(( $(date +%s) - started ))

if [ -f "$run/results.xml" ]; then
    scripts/test-results.py "$run/results.xml" || [ "$status" -ne 0 ] || status=2
else
    scripts/unity-log.sh "$run/unity.log" || true
    echo "test-playmode: Unity exited with $status and wrote no results. Last lines of $run/unity.log:" >&2
    tail -n 25 "$run/unity.log" 2>/dev/null | sed 's/^/  /' >&2 || true
    [ "$status" -ne 0 ] || status=1
fi

echo "test-playmode: exited $status after ${elapsed}s (log: $run/unity.log)" >&2
exit "$status"
