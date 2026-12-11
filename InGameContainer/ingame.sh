#!/usr/bin/env bash
# Runs the game headless in a container (see README.md in this folder).
#
#   ingame.sh make-save [farmer]       create a test save in .ingame/saves (prints its folder name)
#   ingame.sh test <save> [filter]     run the in-game tests against .ingame/saves/<save>
#
# Both record the screen: .ingame/savemaker-run/savemaker.mp4 and .test-results/test.mp4.
# Needs container-run-docker, and dotnet (or set DOTNET, e.g. DOTNET=stardew-dotnet).
set -euo pipefail
cd "$(dirname "$0")/.."
ROOT="$PWD"

if [[ ! -d stardew_install_symlink ]]; then
  echo "Error: stardew_install_symlink is missing (the Linux game folder, with SMAPI installed)" >&2
  exit 2
fi
GAME="$(realpath stardew_install_symlink)"
IMAGE="InGameContainer/stardew-game.Containerfile/"
DOTNET="${DOTNET:-dotnet}"

# The game folder is mounted read-only at its own path; the repo is the working directory
run_game() {
  container-run-docker --fresh-home -v "$GAME:$GAME:ro" -e GAME_DIR="$GAME" "$@" "$IMAGE"
}

# Build the mod with the in-game test runner into .test-mods, with the same mod set as `just test-ingame`
prepare_test_mods() {
  if [[ ! -d "Mods/Local/ContentPatcher" ]]; then
    echo "Error: Mods/Local/ContentPatcher is missing (needed by the [CP] Alternative Textures pack)." >&2
    exit 2
  fi
  echo "Building with the in-game test runner…" >&2
  # From the repo root: a containerized dotnet only sees the folder it runs in
  "$DOTNET" build AlternativeTextures/AlternativeTextures.csproj -c InGameTests -v quiet -nologo >&2 || exit 2

  local test_mods="$ROOT/.test-mods"
  mkdir -p "$test_mods"
  for mod in "Mods/AlternativeTexturesContentPatcher" "Mods/Local/ContentPatcher" Mods/Examples/*/; do
    rsync -a --delete "${mod%/}/" "$test_mods/$(basename "$mod")/"
  done
}

make_save() {
  local farmer="${1:-Tester}"
  local out="$ROOT/.ingame/savemaker-run"
  # The save is made with the same mods as the tests, so it can hold their items (the paint bucket)
  prepare_test_mods
  "$DOTNET" build InGameContainer/SaveMaker/SaveMaker.csproj -nologo -v quiet >&2
  local mods="$ROOT/.ingame/savemaker-mods"
  for mod in .test-mods/*/ Mods/Local/SkipIntro/; do
    rsync -a --delete "${mod%/}/" "$mods/$(basename "$mod")/"
  done
  rm -rf "$out" && mkdir -p "$out"
  run_game \
    -e MODS_DIR="$mods" \
    -e SAVES_DIR=.ingame/saves \
    -e OUT_DIR="$out" \
    -e RECORD=savemaker.mp4 \
    -e MAX_SECONDS=300 \
    -e SAVEMAKER_FARMER="$farmer" \
    -e "SAVEMAKER_ITEMS=(T)PeacefulEnd.AlternativeTextures_PaintBucket" \
    -e SAVEMAKER_RESULT="$out/save-name.txt" >&2
  cat "$out/save-name.txt"
  echo
}

run_tests() {
  local save="$1" filter="${2:-}"
  if [[ ! -d ".ingame/saves/$save" ]]; then
    echo "Error: no save '$save' in .ingame/saves. Make one with: InGameContainer/ingame.sh make-save" >&2
    ls .ingame/saves >&2 2>/dev/null
    exit 2
  fi
  prepare_test_mods

  # A copy of the save: the tests never save, but this keeps the original safe regardless
  rm -rf .ingame/test-saves && mkdir -p .ingame/test-saves
  rsync -a ".ingame/saves/$save/" ".ingame/test-saves/$save/"

  local results="$ROOT/.test-results"
  rm -rf "$results" && mkdir -p "$results"

  echo "Starting the game; it loads '$save', runs the tests and quits by itself…" >&2
  set +e
  run_game \
    -e MODS_DIR=.test-mods \
    -e SAVES_DIR=.ingame/test-saves \
    -e OUT_DIR="$results" \
    -e RECORD=test.mp4 \
    -e MAX_SECONDS=600 \
    -e AT_TEST_SAVE="$save" \
    -e AT_TEST_FILTER="$filter" \
    -e AT_TEST_RESULTS="$results/results.json" >"$results/console.log" 2>&1
  local code=$?
  set -e

  echo
  echo "── Test results ──"
  grep -E "Alternative Textures\] (PASSED|FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)|^    " "$results/smapi.log" 2>/dev/null | sed -E 's/^\[[^]]*\] //'
  echo
  echo "── Other errors/warnings in the SMAPI log (worth a look) ──"
  grep -E "^\[[0-9:]+ (ERROR|WARN )" "$results/smapi.log" 2>/dev/null \
    | grep -vE "Alternative Textures\] (FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)" | head -40
  echo
  if [[ -f "$results/results.json" ]]; then
    code=$(python3 -c 'import json, sys; print(json.load(open(sys.argv[1]))["exitCode"])' "$results/results.json")
  else
    echo "No results.json: the game exited (code $code) before the tests finished" >&2
    code=2
  fi
  echo "Full results: $results/results.json (exit code $code), recording: $results/test.mp4"
  exit "$code"
}

case "${1:-}" in
  make-save) shift; make_save "$@" ;;
  test) shift; [[ $# -ge 1 ]] || { echo "Usage: $0 test <save> [filter]" >&2; exit 2; }; run_tests "$@" ;;
  *) echo "Usage: $0 make-save [farmer] | test <save> [filter]" >&2; exit 2 ;;
esac
