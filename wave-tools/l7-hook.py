"""L7 action log hook. Appends one JSON line for each hook event and exits 0.

It never blocks a tool: every error is ignored, and the output is empty.
Input: the hook JSON on stdin. Output file: <wave>/actions/<session>.jsonl.
The wave folder comes from the first argument, else from WAVE_NAME (waves/<WAVE_NAME>). With neither, the hook writes nothing.
"""
import json
import os
import re
import sys
from datetime import datetime, timezone

SECRET = re.compile(r"(\bop\s+(run|read|item|inject)\b|token|passw|secret|api[_-]?key|bearer|credential)", re.I)


def main() -> None:
    wave = sys.argv[1] if len(sys.argv) > 1 else (os.path.join("C:/Dev/cleanup-review/waves", os.environ["WAVE_NAME"]) if os.environ.get("WAVE_NAME") else None)
    if wave is None:
        return
    data = json.loads(sys.stdin.read() or "{}")
    session = str(data.get("session_id") or "unknown")
    tool = data.get("tool_name")
    raw = data.get("tool_input")
    if raw is None:
        raw = data.get("prompt") or data.get("message") or data.get("reason") or data.get("trigger")
    text = raw if isinstance(raw, str) else json.dumps(raw, ensure_ascii=False) if raw is not None else None
    if text is not None and SECRET.search(text):
        text = "[secret-like input not logged]"
    success = None
    resp = data.get("tool_response")
    if data.get("hook_event_name") == "PostToolUse":
        success = not (isinstance(resp, dict) and (resp.get("is_error") or resp.get("error") or resp.get("interrupted")))
    line = {
        "time": datetime.now(timezone.utc).isoformat(timespec="milliseconds"),
        "session": session,
        "event": data.get("hook_event_name"),
        "tool": tool,
        "tool_use_id": data.get("tool_use_id"),
        "input": text[:200] if text is not None else None,
        "success": success,
        "cwd": data.get("cwd"),
    }
    folder = os.path.join(wave, "actions")
    os.makedirs(folder, exist_ok=True)
    with open(os.path.join(folder, session + ".jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps(line, ensure_ascii=False) + "\n")


try:
    main()
except Exception:
    pass
sys.exit(0)
