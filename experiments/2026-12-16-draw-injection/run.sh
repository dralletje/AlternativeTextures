#!/usr/bin/env bash
# Runs the experiment in the game (needs a save, see InGameContainer/README.md), and compares what was drawn.
# The code is only in the test build while this runs.
set -euo pipefail
cd "$(dirname "$0")/../.."
here=experiments/2026-12-16-draw-injection
tests=AlternativeTextures/InGameTests
cp "$tests/AllTests.cs" "$here/AllTests.cs.bak"
trap 'rm -f "$tests/Tests/DrawComparison.cs" "$tests/Tests/Injection.cs"; mv "$here/AllTests.cs.bak" "$tests/AllTests.cs"' EXIT
cp "$here/DrawComparison.cs" "$here/Injection.cs" "$tests/Tests/"
sed -i 's/^\( *\)AnimationTests.Get(),/\1DrawComparison.Get(),\n&/' "$tests/AllTests.cs"
bash InGameContainer/ingame.sh test "$1" 'Compare:'
python3 -I "$here/compare.py" .test-results/draws.json
