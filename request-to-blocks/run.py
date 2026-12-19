"""Run the full flow on each sample: request -> spec (stage 1) -> scope, features, compose (stage 2).

Usage: python run.py --model sonnet --repeats 3 --out results/<name> [--only N1 P1]
Each run writes results/<name>/<id>.<model>.<n>.json with the spec and the blocks.
"""
import argparse, json, subprocess, pathlib
from concurrent.futures import ThreadPoolExecutor

ROOT = pathlib.Path(__file__).parent


def claude(model, prompt_file, schema_file, text):
    """Call claude -p with a JSON schema. Return (structured output, cost, error)."""
    proc = subprocess.run(
        ["claude", "-p", "--model", model,
         "--system-prompt-file", str(prompt_file),
         "--json-schema", schema_file.read_text(),
         "--tools", "", "--strict-mcp-config", "--setting-sources", "",
         "--no-session-persistence", "--output-format", "json"],
        input=text, capture_output=True, text=True, timeout=900, cwd="/tmp")
    try:
        data = json.loads(proc.stdout)
    except json.JSONDecodeError:
        return None, 0, proc.stderr[-2000:] or proc.stdout[-2000:]
    err = data.get("error") or (data.get("result") if data.get("is_error") else None)
    return data.get("structured_output"), data.get("total_cost_usd") or 0, err


def run_one(model, sid, out_file):
    if out_file.exists():
        return
    request = (ROOT / "samples" / "requests" / f"{sid}.md").read_text()
    context = (ROOT / "stage1" / "notes-app.md").read_text()
    spec, c1, e1 = claude(model, ROOT / "stage1" / "prompt.md", ROOT / "stage1" / "spec.schema.json",
                          f"CONTEXT:\n{context}\nREQUEST:\n{request}")
    blocks, c2, e2 = None, 0, None
    if spec:
        text = (f"REQUEST:\n{request}\nSPEC:\n{json.dumps(spec, indent=2)}\n"
                f"SYSTEM CATALOG:\n{(ROOT / 'catalog' / 'systems.yaml').read_text()}\n"
                f"PRIMITIVE CATALOG:\n{(ROOT / 'catalog' / 'primitives.yaml').read_text()}")
        blocks, c2, e2 = claude(model, ROOT / "stage2" / "prompt.md", ROOT / "stage2" / "blocks.schema.json", text)
    out_file.write_text(json.dumps({
        "id": sid, "model": model, "cost_usd": c1 + c2,
        "spec": spec, "blocks": blocks, "error": e1 or e2}, indent=2))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--model", default="sonnet")
    p.add_argument("--repeats", type=int, default=1)
    p.add_argument("--out", required=True)
    p.add_argument("--only", nargs="*")
    a = p.parse_args()
    out = ROOT / a.out
    out.mkdir(parents=True, exist_ok=True)
    ids = [l["id"] for l in json.loads((ROOT / "samples" / "labels.json").read_text())]
    if a.only:
        ids = [i for i in ids if i in a.only]
    jobs = [(i, out / f"{i}.{a.model}.{n}.json") for i in ids for n in range(a.repeats)]
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(lambda j: run_one(a.model, *j), jobs))


if __name__ == "__main__":
    main()
