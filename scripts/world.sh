#!/usr/bin/env bash
# The world's pipeline, one step at a time. Every step is headless; the ones
# that need Unity start it in batch mode (scripts/unity-batch.sh), so this
# project must not be open in an editor while they run.
#
#   scripts/world.sh setup      install the VPM packages Packages/vpm-manifest.json locks (vrc-get)
#   scripts/world.sh compile    every C# assembly and every UdonSharp program compiles
#   scripts/world.sh rebuild    generate the program assets and Assets/Scenes/Wirenook.unity
#   scripts/world.sh check      rebuild, then fail if that changed any file: the generator is idempotent
#   scripts/world.sh validate   the conditions the SDK refuses to build without
#   scripts/world.sh test       scripts/test.sh (plain dotnet), then scripts/test-playmode.sh (ClientSim)
#   scripts/world.sh build      the SDK's own .vrcw export, with nobody signed in; leaves nothing behind
#   scripts/world.sh review     stills of the world from its review cameras, dist/world-review/*.png,
#                               and contact sheets of them in dist/world-review/sheets/ (needs Pillow)
#   scripts/world.sh bake       bake the light rooms' lightmaps, the light probes, the reflection probes
#                               and the light volumes into Assets/Scenes/Wirenook/; minutes, and not the
#                               same bytes twice
#   scripts/world.sh all        compile, check, validate, test, build
#
# Uploading is not here and cannot be: it needs the SDK's control panel and a
# person signed in to VRChat who confirms they hold the rights to the content.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

batch() {
    scripts/unity-batch.sh "Wirenook.World.Editor.$1"
}

step="${1:-}"
case "$step" in
    setup)
        if ! command -v vrc-get >/dev/null 2>&1; then
            echo "world: vrc-get is not on PATH (https://github.com/vrc-get/vrc-get)" >&2
            exit 2
        fi
        # Puts com.vrchat.base, com.vrchat.worlds, the resolver and VRC Light Volumes under Packages/,
        # where Packages/.gitignore keeps them out of git.
        vrc-get resolve --project .
        ;;
    compile) batch WorldBuild.Compile ;;
    rebuild) batch WorldBuild.Rebuild ;;
    check)
        # Every file git tracks or would track, hashed before and after. (A file
        # deleted but not yet staged is still listed and cannot be hashed; skip it.)
        snapshot() {
            git ls-files --cached --others --exclude-standard -z -- Assets Packages ProjectSettings \
                | { xargs -0 sha1sum 2>/dev/null || true; } | sort -k 2
        }
        mkdir -p Logs
        snapshot > Logs/check-before.txt
        batch WorldBuild.Rebuild
        snapshot > Logs/check-after.txt
        if ! changed=$(diff Logs/check-before.txt Logs/check-after.txt); then
            echo "world: the rebuild changed files (commit them if the generator changed; otherwise something is not deterministic):" >&2
            printf '%s\n' "$changed" | sed -n 's/^[<>] [0-9a-f]* [ *]/  /p' | sort -u >&2
            exit 1
        fi
        echo "world: the rebuild changed nothing; the generated files are the ones on disk"
        ;;
    validate) batch WorldChecks.Validate ;;
    test)
        scripts/test.sh
        scripts/test-playmode.sh
        ;;
    build) batch WorldChecks.Build ;;
    bake) scripts/unity-batch.sh --async --timeout 3600 Wirenook.World.Editor.WorldLight.Bake ;;
    review)
        batch WorldReview.Render
        scripts/review-sheet.py
        ;;
    all)
        for each in compile check validate test build; do
            echo "== $each"
            "$0" "$each"
        done
        ;;
    *)
        sed -n '2,/^set -euo/p' "$0" | sed '$d' | sed 's/^# \{0,1\}//' >&2
        exit 2
        ;;
esac
