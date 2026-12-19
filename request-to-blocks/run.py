"""Run the full flow on each sample: request -> clarify -> spec (stage 1) -> scope, features, compose (stage 2).

The clarify step asks the questions that change the spec, and gives options. The runner has no user: each sample gives
its facts (samples/facts.json), and each question that the facts do not close stays OPEN. Stage 1 and stage 2 then
support each option of an open question.

Usage: python run.py --model sonnet --repeats 3 --out results/<name> [--only N1 P1]
Each run writes results/<name>/<id>.<model>.<n>.json with the spec and the blocks.
"""
import argparse, json, subprocess, pathlib
from concurrent.futures import ThreadPoolExecutor

ROOT = pathlib.Path(__file__).parent


def stage1_schema():
    """The stage 1 call schema: stage1/output.schema.json with the spec schema put in place of its $ref."""
    out = json.loads((ROOT / "stage1" / "output.schema.json").read_text())
    out["properties"]["spec"] = json.loads((ROOT / "stage1" / "spec.schema.json").read_text())
    return json.dumps(out)


def claude(model, prompt_file, schema, text):
    """Call claude -p with a JSON schema (a file or a JSON string). Return (structured output, cost, error)."""
    proc = subprocess.run(
        ["claude", "-p", "--model", model,
         "--system-prompt-file", str(prompt_file),
         "--json-schema", schema if isinstance(schema, str) else schema.read_text(),
         "--tools", "", "--strict-mcp-config", "--setting-sources", "",
         "--no-session-persistence", "--output-format", "json"],
        input=text, capture_output=True, text=True, timeout=900, cwd="/tmp")
    try:
        data = json.loads(proc.stdout)
    except json.JSONDecodeError:
        return None, 0, proc.stderr[-2000:] or proc.stdout[-2000:]
    err = data.get("error") or (data.get("result") if data.get("is_error") else None)
    return data.get("structured_output"), data.get("total_cost_usd") or 0, err


def answers_text(clar):
    """The questions with their answers, and the assumptions, as plain lines."""
    def ans(q):
        a = clar["answers"][q["id"]]
        return a["answer"] if a["by"] == "you" else "OPEN: support each option: " + " | ".join(q["options"])
    lines = [f"{q['id']} {q['question']} -> {ans(q)}" for q in clar["questions"]]
    lines += [f"Assumption: {a}" for a in clar["assumptions"]]
    return "\n".join(lines) or "No questions."


def run_one(model, sid, out_file):
    if out_file.exists():
        return
    request = (ROOT / "samples" / "requests" / f"{sid}.md").read_text()
    # The clarify step and stage 1 see the app catalog and the system catalog, so default answers use existing systems.
    context = (ROOT / "stage1" / "notes-app.md").read_text() + "\n## System catalog\n\n" + (ROOT / "catalog" / "systems.yaml").read_text()
    facts = json.loads((ROOT / "samples" / "facts.json").read_text()).get(sid, "")
    clar, c0, e0 = claude(model, ROOT / "clarify" / "prompt.md", ROOT / "clarify" / "clarify.schema.json",
                          f"CONTEXT:\n{context}\nREQUEST:\n{request}\nFACTS:\n{facts or 'None.'}")
    spec, c1, e1, meta = None, 0, None, {}
    if clar:
        clar["facts"] = facts
        clar["answers"] = {q["id"]: {"by": "open"} for q in clar["questions"]}
        out1, c1, e1 = claude(model, ROOT / "stage1" / "prompt.md", stage1_schema(),
                              f"CONTEXT:\n{context}\nREQUEST:\n{request}\nFACTS:\n{facts or 'None.'}\nANSWERS:\n{answers_text(clar)}")
        # Only the spec goes to stage 2. The confidence is data about the call: it stays in the run record.
        spec, meta["confidence"] = (out1["spec"], out1["confidence"]) if out1 else (None, None)
    blocks, c2, e2 = None, 0, None
    if spec:
        text = (f"REQUEST:\n{request}\nSPEC:\n{json.dumps(spec, indent=2)}\n"
                f"SYSTEM CATALOG:\n{(ROOT / 'catalog' / 'systems.yaml').read_text()}\n"
                f"PRIMITIVE CATALOG:\n{(ROOT / 'catalog' / 'primitives.yaml').read_text()}")
        blocks, c2, e2 = claude(model, ROOT / "stage2" / "prompt.md", ROOT / "stage2" / "blocks.schema.json", text)
    out_file.write_text(json.dumps({
        "id": sid, "model": model, "cost_usd": c0 + c1 + c2,
        "clarify": clar, "spec": spec, "stage1": meta, "blocks": blocks, "error": e0 or e1 or e2}, indent=2))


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
