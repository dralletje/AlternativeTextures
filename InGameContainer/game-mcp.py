#!/usr/bin/env python3
"""MCP server (stdio) that lets an agent play Stardew Valley with a controller, through the GameControl mod.

Usage: game-mcp.py <control dir>   (the GAMECONTROL_DIR the game runs with)

Tools: look (screenshot + state), state, press, stick, wait, finish. Every call is logged to <dir>/actions.jsonl.
Standard library only.
"""
import base64
import json
import os
import sys
import time

CONTROL_DIR = sys.argv[1]
LOG = os.path.join(CONTROL_DIR, "actions.jsonl")
next_id = int(time.time() * 1000) % 1_000_000_000

BUTTONS = ["a", "b", "x", "y", "lb", "rb", "lt", "rt", "start", "back", "up", "down", "left", "right"]
DIRECTIONS = ["up", "down", "left", "right", "up-left", "up-right", "down-left", "down-right"]

TOOLS = [
    {
        "name": "look",
        "description": "Take a screenshot of the game and get the game state (location, your tile, what's in front of you, toolbar, open menu, buildings, exits).",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "state",
        "description": "Get the game state as JSON, without a screenshot (cheaper than look).",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "press",
        "description": (
            "Press a controller button and release it. a: interact / confirm in menus. b: cancel / close menu. "
            "x: use the held tool or item on the tile in front of you. y: open inventory menu. "
            "lt / rt: select the previous / next toolbar slot. lb / rb: shift the whole toolbar row. "
            "up / down / left / right: the d-pad, moves the focus in menus. start: game menu. "
            "Returns the game state afterwards."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "button": {"type": "string", "enum": BUTTONS},
                "times": {"type": "integer", "minimum": 1, "maximum": 30, "description": "How many times to press it (default 1)"},
            },
            "required": ["button"],
        },
    },
    {
        "name": "stick",
        "description": (
            "Hold the left stick in a direction for a while, to walk. Up is north on the map (y decreases). "
            "Walking speed is about 5 tiles per second. Returns the game state afterwards."
        ),
        "inputSchema": {
            "type": "object",
            "properties": {
                "direction": {"type": "string", "enum": DIRECTIONS},
                "ms": {"type": "integer", "minimum": 16, "maximum": 5000, "description": "How long to hold it, in milliseconds (default 300)"},
            },
            "required": ["direction"],
        },
    },
    {
        "name": "wait",
        "description": "Let the game run without input for a while (the clock is stopped otherwise). Returns the state afterwards.",
        "inputSchema": {"type": "object", "properties": {"ms": {"type": "integer", "minimum": 16, "maximum": 10000}}},
    },
    {
        "name": "finish",
        "description": "Call this when you're done, or stuck for good. Give a short report: what you did, whether it worked, anything that looked wrong.",
        "inputSchema": {"type": "object", "properties": {"report": {"type": "string"}}, "required": ["report"]},
    },
]


def log(entry):
    with open(LOG, "a") as file:
        file.write(json.dumps({"time": time.time(), **entry}) + "\n")


def request(kind, **fields):
    """Send one request to the game and wait for its response"""
    global next_id
    next_id += 1
    payload = {"id": next_id, "kind": kind, **fields}
    path = os.path.join(CONTROL_DIR, "request.json")
    with open(path + ".tmp", "w") as file:
        json.dump(payload, file)
    os.replace(path + ".tmp", path)
    response_path = os.path.join(CONTROL_DIR, f"response-{next_id}.json")
    deadline = time.time() + 90
    while not os.path.exists(response_path):
        if time.time() > deadline:
            raise RuntimeError("The game didn't answer within 90 seconds (is it running?)")
        time.sleep(0.03)
    with open(response_path) as file:
        response = json.load(file)
    os.remove(response_path)
    return response


def text(value):
    return {"type": "text", "text": value if isinstance(value, str) else json.dumps(value, separators=(",", ":"))}


def call_tool(name, args):
    if name == "look":
        response = request("screenshot")
        content = [text(response["state"])]
        if response.get("screenshot") and os.path.exists(response["screenshot"]):
            with open(response["screenshot"], "rb") as file:
                content.insert(0, {"type": "image", "data": base64.b64encode(file.read()).decode(), "mimeType": "image/png"})
        return content, response.get("error")
    if name == "state":
        response = request("state")
    elif name == "press":
        response = request("press", button=args["button"], times=args.get("times", 1))
    elif name == "stick":
        response = request("stick", direction=args["direction"], ms=args.get("ms", 300))
    elif name == "wait":
        response = request("wait", ms=args.get("ms", 500))
    elif name == "finish":
        final = request("state")
        with open(os.path.join(CONTROL_DIR, "final-state.json"), "w") as file:
            json.dump(final["state"], file, indent=2)
        with open(os.path.join(CONTROL_DIR, "report.txt"), "w") as file:
            file.write(args.get("report", ""))
        try:
            request("quit")
        except Exception:
            pass
        return [text("Thanks, the game is closed. You're done.")], None
    else:
        return [text(f"Unknown tool {name}")], "unknown tool"
    return [text(response["state"])], response.get("error")


def main():
    for line in sys.stdin:
        if not line.strip():
            continue
        message = json.loads(line)
        method, id_ = message.get("method"), message.get("id")
        if id_ is None:
            continue  # a notification
        if method == "initialize":
            result = {
                "protocolVersion": message["params"].get("protocolVersion", "2025-06-18"),
                "capabilities": {"tools": {}},
                "serverInfo": {"name": "stardew-game", "version": "1.0.0"},
            }
        elif method == "tools/list":
            result = {"tools": TOOLS}
        elif method == "tools/call":
            name, args = message["params"]["name"], message["params"].get("arguments") or {}
            started = time.time()
            try:
                content, error = call_tool(name, args)
            except Exception as exception:
                content, error = [text(f"Error: {exception}")], str(exception)
            if error:
                content.append(text(f"Error: {error}"))
            log({"tool": name, "args": args, "error": error, "seconds": round(time.time() - started, 2)})
            result = {"content": content, "isError": bool(error)}
        elif method == "ping":
            result = {}
        else:
            sys.stdout.write(json.dumps({"jsonrpc": "2.0", "id": id_, "error": {"code": -32601, "message": f"No method {method}"}}) + "\n")
            sys.stdout.flush()
            continue
        sys.stdout.write(json.dumps({"jsonrpc": "2.0", "id": id_, "result": result}) + "\n")
        sys.stdout.flush()


def wait_ready(timeout=300):
    """Until the save is loaded and the player can move (for scripts, not the agent)"""
    deadline = time.time() + timeout
    while time.time() < deadline:
        try:
            state = request("state")["state"]
            if state.get("player", {}).get("canMove"):
                return
        except RuntimeError:
            pass
        time.sleep(1)
    sys.exit("The game didn't get ready in time")


if "--wait-ready" in sys.argv:
    wait_ready()
elif "--quit" in sys.argv:
    request("quit")
else:
    main()
