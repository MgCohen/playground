"""Run the request-to-spec prompt on each sample and save the spec of each run.

Usage: python run.py --model sonnet --repeats 3 --out results/<name>
"""
import argparse, json, subprocess, pathlib
from concurrent.futures import ThreadPoolExecutor

ROOT = pathlib.Path(__file__).parent


def build_input(label):
    context = (ROOT / "context" / f"{label['context']}.md").read_text()
    request = (ROOT / "samples" / "requests" / f"{label['id']}.md").read_text()
    return f"CONTEXT:\n{context}\nREQUEST:\n{request}"


def run_one(model, label, out_file):
    if out_file.exists():
        return
    proc = subprocess.run(
        ["claude", "-p", "--model", model,
         "--system-prompt-file", str(ROOT / "prompt.md"),
         "--json-schema", (ROOT / "spec.schema.json").read_text(),
         "--tools", "", "--strict-mcp-config", "--setting-sources", "",
         "--no-session-persistence", "--output-format", "json"],
        input=build_input(label), capture_output=True, text=True, timeout=600, cwd="/tmp")
    try:
        data = json.loads(proc.stdout)
    except json.JSONDecodeError:
        data = {"error": proc.stderr[-2000:] or proc.stdout[-2000:]}
    out_file.write_text(json.dumps({
        "id": label["id"], "model": model,
        "cost_usd": data.get("total_cost_usd"),
        "spec": data.get("structured_output"),
        "error": data.get("error") or (data.get("result") if data.get("is_error") else None),
    }, indent=2))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--model", default="sonnet")
    p.add_argument("--repeats", type=int, default=1)
    p.add_argument("--out", required=True)
    p.add_argument("--only", nargs="*")
    a = p.parse_args()
    out = ROOT / a.out
    out.mkdir(parents=True, exist_ok=True)
    labels = json.loads((ROOT / "samples" / "labels.json").read_text())
    if a.only:
        labels = [l for l in labels if l["id"] in a.only]
    jobs = [(l, out / f"{l['id']}.{a.model}.{n}.json") for l in labels for n in range(a.repeats)]
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(lambda j: run_one(a.model, *j), jobs))


if __name__ == "__main__":
    main()
