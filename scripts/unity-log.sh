#!/usr/bin/env bash
# Prints what matters from a Unity editor log: C# compiler errors, compiler
# warnings in our own code, UdonSharp errors, uncaught exceptions and the
# lines Unity writes when it aborts batch mode. Everything else in the log
# (thousands of lines of import chatter) is left in the file.
#
#   scripts/unity-log.sh <unity.log>
#
# Exit status: 1 if the log holds a compiler error or an abort, else 0.
set -euo pipefail

log="${1:?usage: unity-log.sh <unity.log>}"
if [ ! -f "$log" ]; then
    echo "unity-log: no log at $log" >&2
    exit 1
fi

# Unity repeats each diagnostic (once from the compiler, once in the summary).
errors=$(grep -aE 'error CS[0-9]+|error US[0-9]+|\): error ' "$log" | tr -d '\r' | sort -u || true)
warnings=$(grep -aE 'warning CS[0-9]+' "$log" | grep -aE '^(Assets|Packages/net\.wirenook\.)' | tr -d '\r' | sort -u || true)
foreign=$(grep -aE 'warning CS[0-9]+' "$log" | grep -avE '^(Assets|Packages/net\.wirenook\.)' | tr -d '\r' | sort -u | wc -l | tr -d ' ' || true)
udon=$(grep -aE '\[<color=#FF00FF>UdonSharp</color>\].*([Ee]rror|[Ee]xception)|\[UdonSharp\].*([Ee]rror|[Ee]xception)' "$log" | tr -d '\r' | sort -u || true)
exceptions=$(grep -aE '^[A-Za-z.]*Exception: ' "$log" | tr -d '\r' | sort | uniq -c || true)
aborts=$(grep -aE 'Scripts have compiler errors|Aborting batchmode due to failure|executeMethod (class|method) .* could not be found|another Unity instance is running|No valid Unity Editor license|Multiple Unity instances cannot open the same project' "$log" | tr -d '\r' | sort -u || true)

[ -z "$errors" ] || { echo "compiler errors:"; printf '%s\n' "$errors" | sed 's/^/  /'; }
[ -z "$warnings" ] || { echo "compiler warnings in our code:"; printf '%s\n' "$warnings" | sed 's/^/  /'; }
[ "${foreign:-0}" = "0" ] || echo "compiler warnings in other packages: $foreign (not shown)"
[ -z "$udon" ] || { echo "UdonSharp:"; printf '%s\n' "$udon" | sed 's/^/  /'; }
[ -z "$exceptions" ] || { echo "exceptions in the log:"; printf '%s\n' "$exceptions" | sed 's/^/  /'; }
[ -z "$aborts" ] || { echo "Unity gave up:"; printf '%s\n' "$aborts" | sed 's/^/  /'; }

if [ -n "$errors" ] || [ -n "$aborts" ]; then
    exit 1
fi
