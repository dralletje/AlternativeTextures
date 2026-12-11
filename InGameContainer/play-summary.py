#!/usr/bin/env python3
"""Summary of a play session (InGameContainer/ingame.sh play): cost, turns, tool use, the agent's report and
what the buildings look like at the end. Usage: play-summary.py <session dir>"""
import collections
import json
import os
import sys

out = sys.argv[1]
result, tools, models = None, collections.Counter(), set()
with open(os.path.join(out, "agent.jsonl")) as file:
    for line in file:
        try:
            event = json.loads(line)
        except json.JSONDecodeError:
            continue
        if event.get("type") == "result":
            result = event
        if event.get("type") == "system" and event.get("subtype") == "init":
            models.add(event.get("model"))
        if event.get("type") == "assistant":
            for block in event.get("message", {}).get("content", []):
                if block.get("type") == "tool_use":
                    tools[block["name"].removeprefix("mcp__game__")] += 1

print(f"── Play session {out} ──")
print(f"Model: {', '.join(m for m in models if m)}")
if result:
    usage = result.get("usage", {})
    print(f"Outcome: {result.get('subtype')}, {result.get('num_turns')} turns, {result.get('duration_ms', 0) / 1000:.0f} s")
    print(f"Cost: ${result.get('total_cost_usd', 0):.4f}")
    print(
        "Tokens: "
        f"{usage.get('input_tokens', 0)} input, {usage.get('cache_creation_input_tokens', 0)} cache write, "
        f"{usage.get('cache_read_input_tokens', 0)} cache read, {usage.get('output_tokens', 0)} output"
    )
else:
    print("No result event: the agent didn't finish (see agent.stderr)")
print("Tool calls: " + ", ".join(f"{name} {count}" for name, count in tools.most_common()))

report = os.path.join(out, "control", "report.txt")
print("\nReport:\n" + (open(report).read() if os.path.exists(report) else "(the agent didn't call finish)"))

final = os.path.join(out, "control", "final-state.json")
if os.path.exists(final):
    state = json.load(open(final))
    print("\nTextures at the end:")
    for building in state.get("buildings", []):
        if building.get("texture"):
            print(f"  {building['type']}: {building['texture']}")
print(f"\nRecording: {os.path.join(out, 'play.mp4')}")
