#!/usr/bin/env bash
# Start SMAPI on a virtual screen. Settings come from the environment:
#   GAME_DIR   the game folder, with SMAPI installed (required)
#   MODS_DIR   the mods folder to pass to SMAPI (required)
#   SAVES_DIR  used as the game's Saves folder (optional; the game writes here only when it saves)
#   OUT_DIR    where the SMAPI log, and the recording, end up (default: current directory)
#   RECORD     a file name in OUT_DIR to record the screen to, e.g. run.mp4 (optional)
#   SCREEN     screen size (default 1280x720)
#   MAX_SECONDS  stop the game after this many seconds (optional)
#   GUEST      1 to start a second game next to it, with its own screen and no saves: see OUT_DIR/guest. It gets AT_TEST_GUEST=1.
# Other variables (AT_TEST_* for the in-game tests) pass through to the game.
# Exits with the game's exit code.
set -uo pipefail

: "${GAME_DIR:?GAME_DIR is not set}"
: "${MODS_DIR:?MODS_DIR is not set}"
OUT_DIR="${OUT_DIR:-$PWD}"
SCREEN="${SCREEN:-1280x720}"
mkdir -p "$OUT_DIR"

GUEST_PID=""
if [[ -n "${GUEST:-}" ]]; then
  mkdir -p "$OUT_DIR/guest" "$HOME/guest"
  env -u GUEST -u SAVES_DIR HOME="$HOME/guest" XDG_CONFIG_HOME="$HOME/guest/.config" OUT_DIR="$OUT_DIR/guest" AT_TEST_GUEST=1 \
    "$0" >"$OUT_DIR/guest-console.log" 2>&1 &
  GUEST_PID=$!
fi

GAME_DATA="$HOME/.config/StardewValley"
mkdir -p "$GAME_DATA"
if [[ -n "${SAVES_DIR:-}" ]]; then
  mkdir -p "$SAVES_DIR"
  rm -rf "$GAME_DATA/Saves"
  ln -s "$(realpath "$SAVES_DIR")" "$GAME_DATA/Saves"
fi

# No sound card: SDL and OpenAL output to nothing
export SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null
# Software OpenGL
export LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe

# Xvfb picks a free display number itself (-displayfd): /tmp may be shared with other X servers
DISPLAY_FILE="$(mktemp)"
Xvfb -displayfd 3 -screen 0 "${SCREEN}x24" -nolisten tcp 3>"$DISPLAY_FILE" >"$OUT_DIR/xvfb.log" 2>&1 &
XVFB_PID=$!
for _ in $(seq 100); do
  [[ -s "$DISPLAY_FILE" ]] && break
  sleep 0.1
done
if [[ ! -s "$DISPLAY_FILE" ]]; then
  echo "Xvfb didn't start, see $OUT_DIR/xvfb.log" >&2
  exit 2
fi
export DISPLAY=":$(head -n1 "$DISPLAY_FILE")"

FFMPEG_PID=""
if [[ -n "${RECORD:-}" ]]; then
  ffmpeg -loglevel error -nostdin -y -f x11grab -video_size "$SCREEN" -framerate 30 -i "$DISPLAY" \
    -c:v libx264 -preset ultrafast -crf 28 -pix_fmt yuv420p "$OUT_DIR/$RECORD" &
  FFMPEG_PID=$!
fi

# There's no window manager to place the game window: move it to the top-left corner once it's there
(
  for _ in $(seq 600); do
    WINDOW="$(xdotool search --name 'Stardew Valley' 2>/dev/null | head -n1)"
    [[ -n "$WINDOW" ]] && xdotool windowmove "$WINDOW" 0 0 && break
    sleep 0.1
  done
) &

GAME=("$GAME_DIR/StardewModdingAPI" --mods-path "$(realpath "$MODS_DIR")")
if [[ -n "${MAX_SECONDS:-}" ]]; then
  # Stop the game after this long (exit code 124)
  GAME=(timeout --kill-after=10 "$MAX_SECONDS" "${GAME[@]}")
fi
"${GAME[@]}" </dev/null
CODE=$?

if [[ -n "$GUEST_PID" ]]; then
  # It leaves by itself when the connection is gone
  for _ in $(seq 60); do
    kill -0 "$GUEST_PID" 2>/dev/null || break
    sleep 1
  done
fi

if [[ -n "$FFMPEG_PID" ]]; then
  # SIGINT lets ffmpeg finish the file properly
  kill -INT "$FFMPEG_PID" 2>/dev/null
  wait "$FFMPEG_PID" 2>/dev/null
fi
kill "$XVFB_PID" 2>/dev/null

[[ -f "$GAME_DATA/ErrorLogs/SMAPI-latest.txt" ]] && cp "$GAME_DATA/ErrorLogs/SMAPI-latest.txt" "$OUT_DIR/smapi.log"
exit $CODE
