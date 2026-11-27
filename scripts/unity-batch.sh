#!/usr/bin/env bash
# Runs one static editor method on this project in Unity batch mode, with no
# editor window and nobody at the keyboard.
#
#   scripts/unity-batch.sh [options] <Namespace.Type.Method> [args...]
#
# The method is not handed to Unity directly. Unity always runs
# Wirenook.World.Editor.Batch.Invoke (-executeMethod), which finds the method
# named here and calls it. That is what makes arguments, a result and an exit
# code possible:
#
#   - Arguments are strings. They travel in a file, one per line after a count
#     line (so they cannot contain a newline, and need no quoting past the
#     shell). The method must be static and take exactly that many `string`
#     parameters, or a single `string[]`.
#   - A `string` the method returns is its result and is printed last, after a
#     "result:" line. `void` is fine. A `Task` or `Task<string>` is awaited,
#     which needs --async (the editor has to keep running its update loop, so
#     -quit is left off and Batch exits the editor itself).
#   - Errors and warnings logged while the method runs are collected and
#     printed. A logged error fails the run unless --allow-logged-errors.
#
# The run directory is Logs/batch/<time>-<method>/ and holds unity.log (the
# whole editor log), args.txt, result.txt, messages.txt and status.txt.
# Logs/batch/last.txt names the newest one.
#
# Options:
#   --async                 await a Task-returning method (no -quit)
#   --allow-logged-errors   logged errors are printed but do not fail the run
#   --timeout <seconds>     kill Unity after this long (default 1800)
#   --raw                   pass the method straight to -executeMethod, without
#                           Batch.Invoke: static, no parameters, no result. For
#                           when the world package itself does not compile.
#   --                      end of options
#
# Environment:
#   UNITY   path to Unity.exe; default is the Hub install of the version in
#           ProjectSettings/ProjectVersion.txt
#   WIRENOOK_TARGET   the platform Unity builds for: StandaloneWindows64 (the
#           default), Android or iOS. The first run for a platform imports
#           every asset again for it, which takes minutes.
#
# Exit status: 0 success; 1 Unity failed before the method ran (compile
# errors, licence, crash; the log tail is printed); 2 usage, or the project is
# open in another Unity; 3 the method threw; 4 an error was logged while it
# ran; 5 the method was not found; 124 timeout.
#
# Never run two of these at once: Unity allows one instance per project.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

async=0
allow_errors=0
raw=0
limit=1800
while [ $# -gt 0 ]; do
    case "$1" in
        --async) async=1; shift ;;
        --allow-logged-errors) allow_errors=1; shift ;;
        --raw) raw=1; shift ;;
        --timeout) limit="$2"; shift 2 ;;
        --) shift; break ;;
        -*) echo "unity-batch: unknown option $1" >&2; exit 2 ;;
        *) break ;;
    esac
done
if [ $# -lt 1 ]; then
    sed -n '2,/^set -euo/p' "$0" | sed '$d' | sed 's/^# \{0,1\}//' >&2
    exit 2
fi
method="$1"
shift

version=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt | tr -d '\r')
unity="${UNITY:-C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe}"
if [ ! -f "$unity" ]; then
    echo "unity-batch: no Unity at '$unity'; set UNITY to the $version editor" >&2
    exit 2
fi

# Unity keeps Temp/UnityLockfile open for as long as it has the project. A
# stale one from a killed editor can be removed; a held one cannot.
if [ -e Temp/UnityLockfile ] && ! rm -f Temp/UnityLockfile 2>/dev/null; then
    echo "unity-batch: this project is open in another Unity; batch mode needs it closed" >&2
    exit 2
fi

native() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi
}

run="Logs/batch/$(date +%Y%m%d-%H%M%S)-$(printf '%s' "$method" | tr -c 'A-Za-z0-9._-' '_')"
mkdir -p "$run"
printf '%s\n' "$run" > Logs/batch/last.txt

{
    printf '%s\n' "$#"
    for argument in "$@"; do printf '%s\n' "$argument"; done
} > "$run/args.txt"

export WIRENOOK_BATCH_METHOD="$method"
export WIRENOOK_BATCH_DIR="$(native "$PWD/$run")"
export WIRENOOK_BATCH_ALLOW_ERRORS="$allow_errors"

# The target is named on every run: Unity remembers the last one in Library/, so a run without it
# would build for whatever the run before switched to.
arguments=(-batchmode -projectPath "$(native "$PWD")" -logFile "$(native "$PWD/$run/unity.log")" -buildTarget "${WIRENOOK_TARGET:-StandaloneWindows64}")
if [ "$raw" -eq 1 ]; then
    arguments+=(-quit -executeMethod "$method")
else
    [ "$async" -eq 1 ] || arguments+=(-quit)
    arguments+=(-executeMethod Wirenook.World.Editor.Batch.Invoke)
fi

started=$(date +%s)
status=0
timeout "$limit" "$unity" "${arguments[@]}" || status=$?
elapsed=$(( $(date +%s) - started ))

log="$run/unity.log"
scripts/unity-log.sh "$log" || true

if [ -s "$run/messages.txt" ]; then
    echo "logged while the method ran:"
    sed 's/^/  /' "$run/messages.txt"
fi

outcome=$(cat "$run/status.txt" 2>/dev/null || true)
if [ "$status" -eq 124 ]; then
    echo "unity-batch: timed out after ${limit}s; log: $log" >&2
elif [ "$raw" -eq 0 ] && [ -z "$outcome" ]; then
    # Batch.Invoke never reported: Unity gave up before reaching it.
    echo "unity-batch: Unity exited with $status before the method ran. Last lines of $log:" >&2
    tail -n 25 "$log" 2>/dev/null | sed 's/^/  /' >&2 || true
    [ "$status" -ne 0 ] || status=1
elif [ "$raw" -eq 0 ] && [ "$outcome" != "ok" ]; then
    echo "unity-batch: $outcome" >&2
    [ "$status" -ne 0 ] || status=1
fi

if [ -s "$run/result.txt" ]; then
    echo "result:"
    cat "$run/result.txt"
    echo
fi

echo "unity-batch: $method exited $status after ${elapsed}s (log: $log)" >&2
exit "$status"
