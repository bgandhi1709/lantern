#!/usr/bin/env python3
import json
import os
import re
import shutil
import subprocess
import sys

DESTRUCTIVE = re.compile(r"clearState|clearKeychain|Delete|Start again|Sign out|Add a child|'Finish'|\"Finish\"|: Finish\b")
RUN_FLOW = re.compile(r"runFlow:\s*(?:\n\s*file:\s*)?['\"]?([\w./-]+\.ya?ml)")

event = json.load(sys.stdin)
command = event.get("tool_input", {}).get("command", "")
cwd = event.get("cwd") or os.getcwd()

segments = (segment.strip() for segment in re.split(r"[;&|\n]+", command))
calls = (re.match(r"(?:\S*/)?maestro\b(?P<args>.*?)\btest\b(?P<rest>.*)", segment) for segment in segments)
call = next((found for found in calls if found), None)
if not call:
    sys.exit(0)

options = call.group("args") + " " + call.group("rest")
device = re.search(r"--(?:device|udid)[= ]+(\S+)", options)


def connected_devices():
    adb = shutil.which("adb") or os.path.expanduser("~/Android/Sdk/platform-tools/adb")
    try:
        listing = subprocess.run([adb, "devices"], capture_output=True, text=True, timeout=10).stdout
    except (OSError, subprocess.SubprocessError):
        return None
    return [line.split()[0] for line in listing.splitlines()[1:] if line.strip().endswith("device")]


if device:
    targets = [device.group(1)]
else:
    targets = connected_devices()

if targets is not None and targets and all(target.startswith("emulator-") for target in targets):
    sys.exit(0)


def flow_files(token):
    path = token if os.path.isabs(token) else os.path.join(cwd, token)
    if os.path.isdir(path):
        return [os.path.join(root, name) for root, _, names in os.walk(path) for name in names if name.endswith((".yaml", ".yml"))]
    return [path] if os.path.isfile(path) else []


def destructive(path, seen):
    if path in seen or not os.path.isfile(path):
        return None
    seen.add(path)
    text = re.sub(r"(^|\s)#.*", "", open(path, encoding="utf-8").read())
    if DESTRUCTIVE.search(text):
        return path
    for child in RUN_FLOW.findall(text):
        found = destructive(os.path.normpath(os.path.join(os.path.dirname(path), child)), seen)
        if found:
            return found
    return None


tokens = [token for token in call.group("rest").split() if not token.startswith("-")]
seen = set()
for token in tokens:
    for path in flow_files(token):
        found = destructive(path, seen)
        if found:
            print(
                f"Refused: {os.path.relpath(found, cwd)} clears app state, signs out, registers, or adds or deletes a Child or Family, "
                "and the target is a real phone (the founder's own data, D152). Run it on an emulator (--device emulator-5554) when the "
                "founder asks, or write a read-only flow for the phone.",
                file=sys.stderr,
            )
            sys.exit(2)
