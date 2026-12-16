#!/usr/bin/env bash
# Runs the game headless in a container (see README.md in this folder).
#
#   ingame.sh make-save [farmer]       create a test save in .ingame/saves (prints its folder name)
#   ingame.sh test <save> [filter]     run the in-game tests against .ingame/saves/<save>
#   ingame.sh serve <save> <out dir>   the game with GameControl, for a program to play it (see game-mcp.py)
#   ingame.sh play <save> <goal> [model]   let a Claude model play it towards <goal> (default model: haiku)
#
# <save> is a name in .ingame/saves or a path to a save folder. serve and play use PLAY_MODS (folders separated
# by ':') instead of Alternative Textures and its test packs when it's set.
# test and make-save add the mods in EXTRA_MODS (folders in this repo or in Mods/Local, separated by spaces).
# test with PLAYERS=2 runs the multiplayer tests, with a second game that joins the first.
# Everything is recorded: .ingame/savemaker-run/savemaker.mp4, .test-results/test.mp4, .ingame/play-*/play.mp4.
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
  for mod in AlternativeTextures AlternativeTexturesPaintTools; do
    "$DOTNET" build "$mod/$mod.csproj" -c InGameTests -v quiet -nologo >&2 || exit 2
  done

  local test_mods="$ROOT/.test-mods"
  mkdir -p "$test_mods"
  for mod in "Mods/AlternativeTexturesContentPatcher" "Mods/Local/ContentPatcher" Mods/Examples/*/; do
    rsync -a --delete "${mod%/}/" "$test_mods/$(basename "$mod")/"
  done

  # Mods in this repo that would disturb the other tests: only there when asked for, and with a new config
  rm -rf "$test_mods/AlternativeTexturesRandom" "$test_mods/AlternativeTexturesOutfits" "$test_mods/TractorMod"
  for mod in ${EXTRA_MODS:-}; do
    if [[ -f "Mods/Local/$mod/manifest.json" ]]; then
      rsync -a --delete "Mods/Local/$mod/" "$test_mods/$mod/"
      continue
    fi
    "$DOTNET" build "$mod/$mod.csproj" -c InGameTests -v quiet -nologo >&2 || exit 2
  done
}

make_save() {
  local farmer="${1:-Tester}"
  local out="$ROOT/.ingame/savemaker-run"
  # The save is made with the same mods as the tests, so it can hold their items (the paint bucket)
  prepare_test_mods
  "$DOTNET" build InGameContainer/SaveMaker/SaveMaker.csproj -nologo -v quiet >&2
  local mods="$ROOT/.ingame/savemaker-mods"
  mkdir -p "$mods"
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
  local save_dir filter="${2:-}"
  save_dir="$(save_folder "$1")" || { echo "Make one with: InGameContainer/ingame.sh make-save" >&2; exit 2; }
  local save
  save="$(basename "$save_dir")"
  prepare_test_mods

  # A copy of the save: the tests never save, but this keeps the original safe regardless
  rm -rf .ingame/test-saves && mkdir -p .ingame/test-saves
  rsync -a "$save_dir/" ".ingame/test-saves/$save/"

  local results="$ROOT/.test-results"
  rm -rf "$results" && mkdir -p "$results"

  echo "Starting the game; it loads '$save', runs the tests and quits by itself…" >&2
  local players=()
  if [[ "${PLAYERS:-1}" == 2 ]]; then players=(-e GUEST=1 -e AT_TEST_PLAYERS=2); fi
  set +e
  run_game "${players[@]}" \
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
  grep -E "Alternative Textures[^]]*\] (PASSED|FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)|^    " "$results/smapi.log" 2>/dev/null | sed -E 's/^\[[^]]*\] //'
  echo
  echo "── Other errors/warnings in the SMAPI log (worth a look) ──"
  grep -E "^\[[0-9:]+ (ERROR|WARN )" "$results/smapi.log" 2>/dev/null \
    | grep -vE "Alternative Textures[^]]*\] (FAILED|ERROR|SKIPPED|NOT-RUN|In-game tests finished)" | head -40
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

# A save given by name (in .ingame/saves) or as a path to a save folder; prints the folder
save_folder() {
  local save="$1"
  if [[ "$save" != */* ]]; then save=".ingame/saves/$save"; fi
  if [[ ! -f "$save/SaveGameInfo" ]]; then
    echo "Error: '$1' is not a save folder (a name in .ingame/saves, or a path to a folder with SaveGameInfo)" >&2
    exit 2
  fi
  realpath "$save"
}

# The game with the GameControl mod, loading <save> and waiting for requests in <out>/control (foreground).
# Recorded to <out>/play.mp4; the game log goes to <out>/game.log.
# Mods: Alternative Textures with its test packs, or PLAY_MODS: folders separated by ':', each a mod or a folder of mods.
serve() {
  local save_dir out="$2"
  save_dir="$(save_folder "$1")"
  local save
  save="$(basename "$save_dir")"

  local mods="$ROOT/.ingame/play-mods"
  rm -rf "$mods" && mkdir -p "$mods"
  if [[ -n "${PLAY_MODS:-}" ]]; then
    local folder
    IFS=: read -ra folders <<<"$PLAY_MODS"
    for folder in "${folders[@]}"; do
      if [[ -f "$folder/manifest.json" ]]; then
        rsync -a "${folder%/}/" "$mods/$(basename "$folder")/"
      elif [[ -d "$folder" ]]; then
        rsync -a "${folder%/}/" "$mods/"
      else
        echo "Error: PLAY_MODS has '$folder', which is not a folder" >&2
        exit 2
      fi
    done
  else
    prepare_test_mods
    rsync -a .test-mods/ "$mods/"
  fi
  "$DOTNET" build InGameContainer/GameControl/GameControl.csproj -nologo -v quiet >&2
  rsync -a .ingame/gamecontrol-mods/GameControl/ "$mods/GameControl/"

  # A copy of the save, so whatever happens while playing never reaches the original
  rm -rf .ingame/play-saves && mkdir -p .ingame/play-saves
  rsync -a "$save_dir/" ".ingame/play-saves/$save/"

  mkdir -p "$out/control"
  run_game \
    -e MODS_DIR="$mods" \
    -e SAVES_DIR=.ingame/play-saves \
    -e OUT_DIR="$out" \
    -e RECORD=play.mp4 \
    -e MAX_SECONDS=3600 \
    -e GAMECONTROL_DIR="$out/control" \
    -e GAMECONTROL_SAVE="$save" >"$out/game.log" 2>&1
}

# Let a Claude model play: the game with the GameControl mod, and `claude -p` with only the game's tools
play() {
  local save="$1" goal="$2" model="${3:-haiku}"
  save_folder "$save" >/dev/null # fail before starting anything
  local out="$ROOT/.ingame/play-$(date +%Y%m%d-%H%M%S)"
  local control="$out/control"
  mkdir -p "$control"
  echo "Session in $out" >&2

  serve "$save" "$out" &
  local game_pid=$!

  python3 -I InGameContainer/game-mcp.py "$control" --wait-ready
  echo "Game is ready; starting the agent ($model)…" >&2

  # The agent runs in an empty folder, with no built-in tools: only the game's tools
  local agent_dir
  agent_dir="$(mktemp -d)"
  cat >"$agent_dir/mcp.json" <<EOF
{"mcpServers": {"game": {"command": "python3", "args": ["-I", "$ROOT/InGameContainer/game-mcp.py", "$control"]}}}
EOF
  (
    cd "$agent_dir" &&
      claude -p "$goal" \
        --model "$model" \
        --system-prompt "$(cat "$ROOT/InGameContainer/agent-prompt.md")" \
        --tools "" \
        --strict-mcp-config --mcp-config "$agent_dir/mcp.json" \
        --allowedTools "mcp__game" \
        --max-turns "${MAX_TURNS:-150}" \
        --max-budget-usd "${MAX_BUDGET_USD:-3}" \
        --output-format stream-json --verbose
  ) >"$out/agent.jsonl" 2>"$out/agent.stderr"
  rm -rf "$agent_dir"

  # If the agent didn't call finish, close the game ourselves
  if kill -0 "$game_pid" 2>/dev/null; then
    python3 -I InGameContainer/game-mcp.py "$control" --quit 2>/dev/null || true
  fi
  wait "$game_pid" 2>/dev/null || true

  python3 -I InGameContainer/play-summary.py "$out"
}

case "${1:-}" in
  make-save) shift; make_save "$@" ;;
  serve) shift; [[ $# -ge 2 ]] || { echo "Usage: $0 serve <save> <out dir>" >&2; exit 2; }; serve "$@" ;;
  play) shift; [[ $# -ge 2 ]] || { echo "Usage: $0 play <save> <goal> [model]" >&2; exit 2; }; play "$@" ;;
  test) shift; [[ $# -ge 1 ]] || { echo "Usage: $0 test <save> [filter]" >&2; exit 2; }; run_tests "$@" ;;
  *) echo "Usage: $0 make-save [farmer] | test <save> [filter] | serve <save> <out dir> | play <save> <goal> [model]" >&2; exit 2 ;;
esac
