#!/usr/bin/env bash
# The world's pipeline, one step at a time. Every step is headless; the ones
# that need Unity start it in batch mode (scripts/unity-batch.sh), so this
# project must not be open in an editor while they run.
#
#   scripts/world.sh setup      install the VPM packages Packages/vpm-manifest.json locks (vrc-get)
#   scripts/world.sh compile    every C# assembly and every UdonSharp program compiles
#   scripts/world.sh features   copy the avatars' features, menus and pictures from cass-avatar
#                               (CASS_AVATAR, default ../..) and draw the hall's feature table and
#                               menu boards from them (scripts/hall-pictures.py; needs Pillow)
#   scripts/world.sh rebuild    generate the program assets and Assets/Scenes/Wirenook.unity
#   scripts/world.sh check      rebuild, then fail if that changed any file: the generator is idempotent;
#                               then fail if any two faces flicker against each other (WorldFlicker)
#   scripts/world.sh validate   the conditions the SDK refuses to build without
#   scripts/world.sh test       scripts/test.sh (plain dotnet), then scripts/test-playmode.sh (ClientSim)
#   scripts/world.sh build      the SDK's own .vrcw export, with nobody signed in; leaves nothing behind
#   scripts/world.sh review     stills of the world from its review cameras, dist/world-review/*.png,
#                               and contact sheets of them in dist/world-review/sheets/ (needs Pillow)
#   scripts/world.sh bake       bake the light rooms' lightmaps, the light probes, the reflection probes
#                               and the light volumes into Assets/Scenes/Wirenook/; minutes, and not the
#                               same bytes twice
#   scripts/world.sh all        compile, check, validate, test, build
#   scripts/world.sh upload [pc|android|ios|all]
#                               build for that platform (pc by default) into dist/upload/<platform>/
#                               and send it to VRChat as the world Spec/world.json names
#   scripts/world.sh live       what VRChat holds for that world
#   scripts/world.sh publish    put the world in Community Labs (VRChat allows it about once a week)
#   scripts/world.sh unlist     take the world out of the public lists; it stays up
#
# Nobody is signed in to VRChat in this project: it only ever runs in batch
# mode. upload, live, publish and unlist therefore hand over to an editor that is
# signed in, the avatar project's (cass-avatar, where this repository is
# mounted as modules/wirenook-world), through its bridge and
# Assets/DevTools/WorldUpload there. WIRENOOK_BRIDGE names another bridge
# script. That editor refuses a world id nobody has confirmed the rights for
# in its session; whoever uploads confirms it once per session with
#   python scripts/unity-bridge.py invoke VRC.SDKBase.VRCCopyrightAgreement.Agree <world id>
# which is the SDK's own "I certify that I have the necessary rights" dialog,
# answered. Without that editor, open this project, open the SDK's control
# panel and press Build and Publish: the scene already holds the world's id.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

batch() {
    scripts/unity-batch.sh "Wirenook.World.Editor.$1"
}

# The generator leaves behind what it made on the way and what it no longer asks for.
# Without those, the files on disk are always the ones the scene uses.
rebuild() {
    batch WorldBuild.Rebuild
    python scripts/prune-generated.py --delete
}

# One call to the signed-in editor. Its bridge works from its own repository.
bridge() {
    local script="${WIRENOOK_BRIDGE:-../../scripts/unity-bridge.py}"
    if [ ! -f "$script" ]; then
        echo "world: no bridge to a signed-in editor at $script (see the header of this script)" >&2
        exit 2
    fi
    python "$script" --quiet-logs --timeout 1800 invoke "Wirenook.DevTools.WorldUpload.$1" "${@:2}"
}

world_id() {
    python -c 'import json; print(json.load(open("Packages/net.wirenook.world/Spec/world.json", encoding="utf-8"))["id"])'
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
    rebuild) rebuild ;;
    check)
        # Every file git tracks or would track, hashed before and after. (A file
        # deleted but not yet staged is still listed and cannot be hashed; skip it.)
        snapshot() {
            git ls-files --cached --others --exclude-standard -z -- Assets Packages ProjectSettings \
                | { xargs -0 sha1sum 2>/dev/null || true; } | sort -k 2
        }
        mkdir -p Logs
        snapshot > Logs/check-before.txt
        rebuild
        snapshot > Logs/check-after.txt
        if ! changed=$(diff Logs/check-before.txt Logs/check-after.txt); then
            echo "world: the rebuild changed files (commit them if the generator changed; otherwise something is not deterministic):" >&2
            printf '%s\n' "$changed" | sed -n 's/^[<>] [0-9a-f]* [ *]/  /p' | sort -u >&2
            exit 1
        fi
        echo "world: the rebuild changed nothing; the generated files are the ones on disk"
        # What is drawn, not the geometry: two faces that trade pixels as the depth buffer rounds
        # (WorldFlicker) fail the check.
        batch WorldFlicker.Find
        ;;
    features)
        # What the avatar hall shows, taken from the cass-avatar checkout that mounts this
        # repository (its Wirenook.Cass.Editor.CassFeatures.Write leaves docs/features.json,
        # docs/menus.json and dist/features/icons), so the world builds without it afterwards.
        scripts/hall-pictures.py --take "${CASS_AVATAR:-../..}"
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
    upload)
        case "${2:-pc}" in
            pc) targets="StandaloneWindows64" ;;
            android) targets="Android" ;;
            ios) targets="iOS" ;;
            all) targets="StandaloneWindows64 Android iOS" ;;
            *) echo "world: upload takes pc, android, ios or all" >&2; exit 2 ;;
        esac
        for target in $targets; do
            echo "== $target"
            WIRENOOK_TARGET="$target" scripts/unity-batch.sh Wirenook.World.Editor.WorldChecks.BuildForUpload
            case "$target" in
                Android) platform=android ;;
                iOS) platform=ios ;;
                *) platform=standalonewindows ;;
            esac
            bridge Send "$(cygpath -m "$PWD/dist/upload/$platform/upload.json" 2>/dev/null || echo "$PWD/dist/upload/$platform/upload.json")"
        done
        ;;
    live) bridge Live "$(world_id)" ;;
    publish) bridge Publish "$(world_id)" ;;
    unlist) bridge Unlist "$(world_id)" ;;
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
