# default: lint build test

LOCAL_GAME_PATH := "stardew_install_symlink"

build *projects="AlternativeTextures AlternativeTexturesPaintTools": _install-folder-exists
    #!/usr/bin/env bash
    set -e
    echo Building…
    for project in {{ projects }}; do
      (cd "$project" && dotnet build)
    done

run: build
    "{{ LOCAL_GAME_PATH }}"/StardewModdingAPI --mods-path {{ absolute_path("./Mods") }}

[doc('Run the unit tests (no game needed): geometry, sprites, the Prisms generator, signals, layout, extensions and what things look like')]
test:
    #!/usr/bin/env bash
    set -uo pipefail
    FAILED=()
    for project in Packages/DralGeometry.Tests Packages/Dral.Sprites.Tests Packages/Prisms/Tests Packages/Dral.Signals.Tests Packages/Dral.Layout.Tests Packages/Dral.Extensions.Tests Packages/Dral.Stardew.Sprites.Tests; do
      echo "── $project ──"
      # Each from its own folder: some pick their test runner through a global.json there
      OUTPUT=$(cd "$project" && dotnet test -v quiet 2>&1)
      CODE=$?
      grep -E "^failed|error|total:|failed:|succeeded:|Passed!|Failed!" <<< "$OUTPUT"
      (( CODE == 0 )) || FAILED+=("$project")
    done
    if (( ${#FAILED[@]} )); then
      echo "Failed: ${FAILED[*]}" >&2
      exit 1
    fi
    echo "All unit tests passed"

[doc('
Linux only: compare how we draw things with how the game draws them, pixel by pixel, in a container.
Pictures of what differs end up in ./.test-results/drawing. Arguments go to xunit, for example
`just test-drawing -class Dral.Stardew.Tests.TreeTests`.
')]
test-drawing *args: _install-folder-exists
    Packages/Dral.Stardew.Tests/run.sh {{ args }}

[doc('
Run the in-game tests: builds the mod with the test runner compiled in (into ./.test-mods, so
./Mods is untouched), starts SMAPI, loads `save` (a folder name from your Saves folder, e.g.
`Farm_123456789`), runs the tests, and quits. The save is never written to.
`filter` only runs tests whose name contains it, e.g. `just test-ingame Farm_123 GridMenu`.
Results end up in ./.test-results (results.json + the SMAPI log).
')]
test-ingame save filter="": _install-folder-exists
    #!/usr/bin/env bash
    set -uo pipefail

    SAVES="$HOME/.config/StardewValley/Saves"
    if [[ ! -d "$SAVES/{{ save }}" ]]; then
      echo "Error: no save '{{ save }}' in $SAVES. Pick one of:" >&2
      ls "$SAVES" >&2
      exit 2
    fi
    if [[ ! -d "Mods/Local/ContentPatcher" ]]; then
      echo "Error: Mods/Local/ContentPatcher is missing (needed by the [CP] Alternative Textures pack)." >&2
      exit 2
    fi

    echo "Building with the in-game test runner…"
    for mod in AlternativeTextures AlternativeTexturesPaintTools; do
      (cd "$mod" && dotnet build -c InGameTests -v quiet -nologo) || exit 2
    done

    # Only our mod, its CP pack, Content Patcher and the example packs: a predictable setup
    TEST_MODS="{{ absolute_path('.test-mods') }}"
    rm -rf "$TEST_MODS/AlternativeTexturesRandom"
    for mod in "Mods/AlternativeTexturesContentPatcher" "Mods/Local/ContentPatcher" Mods/Examples/*/; do
      rsync -a --delete "${mod%/}/" "$TEST_MODS/$(basename "$mod")/"
    done

    RESULTS="{{ absolute_path('.test-results') }}"
    rm -rf "$RESULTS" && mkdir -p "$RESULTS"

    echo "Starting the game; it loads '{{ save }}', runs the tests and quits by itself…"
    AT_TEST_SAVE="{{ save }}" \
    AT_TEST_FILTER="{{ filter }}" \
    AT_TEST_RESULTS="$RESULTS/results.json" \
      "{{ LOCAL_GAME_PATH }}"/StardewModdingAPI --mods-path "$TEST_MODS"
    CODE=$?

    LOG="$HOME/.config/StardewValley/ErrorLogs/SMAPI-latest.txt"
    [[ -f "$LOG" ]] && cp "$LOG" "$RESULTS/smapi.log"

    echo
    echo "── Test results ──"
    grep -E "Alternative Textures[^]]*\] (PASSED|FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)|^    " "$RESULTS/smapi.log" 2>/dev/null | sed -E 's/^\[[^]]*\] //'
    echo
    echo "── Other errors/warnings in the SMAPI log (worth a look) ──"
    grep -E "^\[[0-9:]+ (ERROR|WARN )" "$RESULTS/smapi.log" 2>/dev/null \
      | grep -vE "Alternative Textures[^]]*\] (FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)" | head -40
    echo
    # The game sometimes aborts while shutting down audio (OpenAL "device not closed", exit 134),
    # after the results were written, so trust the exit code the test runner recorded
    if [[ -f "$RESULTS/results.json" ]]; then
      CODE=$(python3 -c 'import json, sys; print(json.load(open(sys.argv[1]))["exitCode"])' "$RESULTS/results.json")
    else
      echo "No results.json: the game exited (code $CODE) before the tests finished" >&2
      CODE=2
    fi
    echo "Full results: $RESULTS/results.json (exit code $CODE)"
    exit $CODE

[doc('
Linux only: `test-ingame`, but with the game in a container on a virtual screen, so it never takes
over your window or mouse, and recorded to ./.test-results/test.mp4. `save` is a folder in
./.ingame/saves; make one with `just make-test-save`. See InGameContainer/README.md.
')]
test-ingame-container save filter="":
    InGameContainer/ingame.sh test "{{ save }}" "{{ filter }}"

[doc('
Linux only: create a save for the in-game tests (a new farm with a Coop, Barn, Shed, Stable, Silo,
Well and Cabin) in ./.ingame/saves, by playing the game in a container. Prints the save name.
')]
make-test-save farmer="Tester":
    InGameContainer/ingame.sh make-save "{{ farmer }}"

[doc('
Linux only: let a Claude model play the game in a container with a controller, towards a goal.
Prints the cost and the model''s report; the recording is in .ingame/play-*. See InGameContainer/README.md.
')]
play save goal model="haiku":
    InGameContainer/ingame.sh play "{{ save }}" "{{ goal }}" "{{ model }}"

# Decompile Stardew Valley.dll into ./Decompiled
# and generate a .pdb from it which we put next to  Stardew Valley.dll.
# This will make it so debugger stacktraces will point to the correct file+line
# relative to ./Decompiled. Use `./netcoredbg` to then map those to the actual
# ./Decompiled folder for better inspection.
decompile: _install-folder-exists
    #!/usr/bin/env bash
    echo Decompiling Stardew Valley.dll…
    ilspycmd -p -o ./Decompiled "{{ LOCAL_GAME_PATH }}/Stardew\ Valley.dll"
    ilspycmd -genpdb "{{ LOCAL_GAME_PATH }}/Stardew\ Valley.dll"

[doc('
Symlink the Stardew Valley game installation folder
to ./stardew_install_symlink in this project directory,
Most other commands do expect that to be present.
')]
symlink-stardew-installation path=(env('HOME') / "Library/Application Support/Steam/steamapps/common/Stardew Valley/Contents/MacOS"):
    #!/usr/bin/env bash
    set -euo pipefail

    if [[ ! -d "{{ path }}" ]]; then
      echo "Error: Stardew Valley installation directory not found." >&2
      exit 1
    fi
    if [[ -e "{{ LOCAL_GAME_PATH }}" ]]; then
      if [[ -L "{{ LOCAL_GAME_PATH }}" && "$(realpath "{{ LOCAL_GAME_PATH }}")" == "$(realpath "{{ path }}")" ]]; then
        echo "Path already symlinked correctly." >&2
        exit 0
      else
        echo "Error: '{{ LOCAL_GAME_PATH }}' already exists." >&2
        exit 1
      fi
    fi

    ln -sfn "{{ path }}" "{{ LOCAL_GAME_PATH }}"
    echo "Linked {{ path }} to {{ LOCAL_GAME_PATH }}." >&2
    exit 0

_install-folder-exists:
    #!/usr/bin/env bash
    if [ ! -d "{{ LOCAL_GAME_PATH }}" ]; then
      echo "Error: Directory '{{ LOCAL_GAME_PATH }}' does not exist." >&2
      just --usage symlink-stardew-installation
      exit 1
    fi
