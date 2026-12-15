#!/usr/bin/env bash
# Build and run these tests in the game's container, on a virtual screen. Arguments go to xunit, for example:
#   Packages/Dral.Stardew.Tests/run.sh -class Dral.Stardew.Tests.TreeTests
# When a picture differs, it ends up in .test-results/drawing with what it should be.
# Needs container-run-docker, and dotnet (or set DOTNET, e.g. DOTNET=stardew-dotnet).
set -euo pipefail
cd "$(dirname "$0")/../.."
[[ -d stardew_install_symlink ]] || { echo "Error: stardew_install_symlink is missing (the Linux game folder)" >&2; exit 2; }
GAME="$(realpath stardew_install_symlink)"
OUT="$PWD/Packages/Dral.Stardew.Tests/bin/drawing-tests"
RESULTS="$PWD/.test-results/drawing"
rm -rf "$RESULTS"

"${DOTNET:-dotnet}" publish Packages/Dral.Stardew.Tests/Dral.Stardew.Tests.csproj -c Debug -o "$OUT" -nologo -v quiet

exec container-run-docker --fresh-home -v "$GAME:$GAME:ro" \
  -e GAME_DIR="$GAME" -e DRAWING_RESULTS="$RESULTS" -e LD_LIBRARY_PATH="$OUT" \
  -e SDL_AUDIODRIVER=dummy -e ALSOFT_DRIVERS=null -e LIBGL_ALWAYS_SOFTWARE=1 -e GALLIUM_DRIVER=llvmpipe \
  --entrypoint xvfb-run InGameContainer/stardew-game.Containerfile/ \
  -a -s "-screen 0 1280x720x24" "$OUT/Dral.Stardew.Tests" "$@"
