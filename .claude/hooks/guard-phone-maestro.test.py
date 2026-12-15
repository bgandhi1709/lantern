import json
import os
import subprocess
import tempfile

HOOK = "/home/bga3pg/Work/lantern/.claude/hooks/guard-phone-maestro.sh"
folder = tempfile.mkdtemp()
flows = {
    "safe.yaml": "# no clearState here\nappId: x\n---\n- tapOn: 'Continue'\n",
    "wipes.yaml": "appId: x\n---\n- launchApp:\n    clearState: true\n",
    "nested.yaml": "appId: x\n---\n- runFlow: wipes.yaml\n",
    "deletes.yaml": "appId: x\n---\n- tapOn: 'Delete Family'\n",
}
for name, text in flows.items():
    with open(os.path.join(folder, name), "w", encoding="utf-8") as file:
        file.write(text)

cases = [
    ("maestro --device 00e0ddc60007 test wipes.yaml", 2),
    ("maestro --device 00e0ddc60007 test nested.yaml", 2),
    ("maestro --device 00e0ddc60007 test deletes.yaml", 2),
    ("maestro --device 00e0ddc60007 test .", 2),
    ("maestro --device 00e0ddc60007 test safe.yaml", 0),
    ("maestro --device emulator-5554 test wipes.yaml", 0),
    ("~/.maestro/bin/maestro --device 00e0ddc60007 test safe.yaml && echo done", 0),
    ("echo maestro test wipes.yaml is refused on a phone", 0),
    ("ls", 0),
]

failed = 0
for command, expected in cases:
    payload = json.dumps({"tool_input": {"command": command}, "cwd": folder})
    result = subprocess.run([HOOK], input=payload, text=True, capture_output=True)
    ok = result.returncode == expected
    failed += not ok
    print("ok  " if ok else "FAIL", repr(command)[:70], "->", result.returncode)
raise SystemExit(failed)
