"""Run the full flow on each sample: request -> split -> for each change: clarify -> spec (stage 1) -> blocks (stage 2).

The split step makes one change for each intent. The clarify step asks only about material gaps (OpenSpec rule), and
records assumptions for minor gaps. Each sample gives its facts (samples/facts.json). If a change has questions, the
test user (answer step, a fixed model for all runs) answers them from the sample answer sheet (samples/answers.json).
With --no-answers, a change with a question stops before the spec, and the run records it as "asks" (v4, v5).

Usage: python run.py --model sonnet --repeats 3 --out results/<name> [--only N1 P1] [--answer-model sonnet]
       python run.py --model sonnet --out results/<name> --stage2-from results/v6   (stage 2 only, on the v6 specs)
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


SEEN = set()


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
    SEEN.update((data.get("modelUsage") or {}).keys())  # the model IDs that really answered
    err = data.get("error") or (data.get("result") if data.get("is_error") else None)
    return data.get("structured_output"), data.get("total_cost_usd") or 0, err


# The app of a sample (label field "app"): its context pack and its system catalog.
APPS = {"notes": ("stage1/notes-app.md", "catalog/systems.yaml"),
        "blockstore": ("apps/blockstore/context.md", "apps/blockstore/systems.yaml")}
APP_OF = {l["id"]: l.get("app", "notes") for l in json.loads((ROOT / "samples" / "labels.json").read_text())}


def catalog_text(app):
    return (ROOT / APPS[app][1]).read_text()


def context_text(app):
    """The app context pack and the system catalog: the CONTEXT of the split, clarify and spec steps."""
    return (ROOT / APPS[app][0]).read_text() + "\n## System catalog\n\n" + catalog_text(app)


ANSWER_MODEL = "claude-sonnet-5-6"  # the test user: one fixed model, so that each model under test gets the same answers
ANSWER_SHEET = {}  # sample id -> answer sheet; empty = no test user (v4, v5 behaviour)


def answer(sid, questions):
    """The test user: answers each question from the sample answer sheet, or gives the recommended option."""
    out, cost, err = claude(ANSWER_MODEL, ROOT / "answer" / "prompt.md", ROOT / "answer" / "answer.schema.json",
                            f"QUESTIONS:\n{json.dumps(questions, indent=2)}\nANSWER SHEET:\n{ANSWER_SHEET[sid]}")
    return (out or {}).get("answers"), cost, err


def run_change(model, ch, facts, context, others, sid):
    """One change: clarify, then spec and blocks. A change with questions stops: the user must answer first."""
    clar, cost, err = claude(model, ROOT / "clarify" / "prompt.md", ROOT / "clarify" / "clarify.schema.json",
                             f"CONTEXT:\n{context}\nREQUEST:\n{ch['request']}\nFACTS:\n{facts or 'None.'}\nOTHER CHANGES:\n{others}")
    ch.update({"clarify": clar, "spec": None, "stage1": {}, "blocks": None, "asks": False, "error": err})
    if not clar:
        return cost
    clar["facts"] = facts
    lines = [f"Assumption: {a}" for a in clar["assumptions"]]
    if clar["questions"]:
        # OpenSpec rule: a material gap goes to the user before the spec.
        if sid not in ANSWER_SHEET:
            ch["asks"] = True
            return cost
        got, ca, ea = answer(sid, clar["questions"])
        cost += ca
        ch["answers"] = got
        if not got:
            ch["error"] = ea or "no answers"
            return cost
        q = {x["id"]: x["question"] for x in clar["questions"]}
        lines = [f"{a['id']}: {q.get(a['id'], '')} Answer: {a['answer']}" for a in got] + lines
    answers = "\n".join(lines) or "No questions."
    out1, c1, e1 = claude(model, ROOT / "stage1" / "prompt.md", stage1_schema(),
                          f"CONTEXT:\n{context}\nREQUEST:\n{ch['request']}\nFACTS:\n{facts or 'None.'}\nOTHER CHANGES:\n{others}\nANSWERS:\n{answers}")
    cost += c1
    ch["error"] = e1
    if not out1:
        return cost
    ch["spec"], ch["stage1"] = out1["spec"], {"confidence": out1["confidence"]}
    return cost + stage2(model, ch)


def stage2(model, ch):
    """Stage 2 only: spec to blocks."""
    text = (f"REQUEST:\n{ch['request']}\nSPEC:\n{json.dumps(ch['spec'], indent=2)}\n"
            f"SYSTEM CATALOG:\n{catalog_text(ch.get('app', 'notes'))}\n"
            f"PRIMITIVE CATALOG:\n{(ROOT / 'catalog' / 'primitives.yaml').read_text()}")
    ch["blocks"], c2, ch["error"] = claude(model, ROOT / "stage2" / "prompt.md", ROOT / "stage2" / "blocks.schema.json", text)
    return c2


def rerun_stage2(model, src, out_file):
    """Keep the split, the answers and the spec of an earlier run (src), and run stage 2 again. Isolates a stage 2 change."""
    if out_file.exists():
        return
    r = json.loads(src.read_text())
    for ch in r["changes"]:
        ch["app"] = APP_OF[r["id"]]
    r["cost_usd"] = sum(stage2(model, ch) for ch in r["changes"] if ch.get("spec"))
    r["stage2_from"] = str(src.relative_to(ROOT))
    out_file.write_text(json.dumps(r, indent=2))


def run_one(model, sid, out_file):
    """Split the request into changes, then run each change. The v3 runner (one change, open questions) is in git history."""
    if out_file.exists():
        return
    request = (ROOT / "samples" / "requests" / f"{sid}.md").read_text()
    context = context_text(APP_OF[sid])
    facts = json.loads((ROOT / "samples" / "facts.json").read_text()).get(sid, "")
    split, cost, err = claude(model, ROOT / "split" / "prompt.md", ROOT / "split" / "split.schema.json",
                              f"CONTEXT:\n{context}\nREQUEST:\n{request}\nFACTS:\n{facts or 'None.'}")
    changes = split["changes"] if split else []
    for ch in changes:
        ch["app"] = APP_OF[sid]
    with ThreadPoolExecutor(3) as pool:
        cost += sum(pool.map(lambda ch: run_change(model, ch, ch.get("facts", ""), context, "\n".join(
            f"- {o['title']}: {o['request']}" for o in changes if o is not ch) or "None.", sid), changes))
    out_file.write_text(json.dumps({"id": sid, "model": model, "cost_usd": cost, "split": bool(split),
                                    "changes": changes, "error": err, "models_seen": sorted(SEEN)}, indent=2))


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--model", default="sonnet")
    p.add_argument("--repeats", type=int, default=1)
    p.add_argument("--out", required=True)
    p.add_argument("--only", nargs="*")
    p.add_argument("--answer-model", default="claude-sonnet-5-6")
    p.add_argument("--no-answers", action="store_true")
    p.add_argument("--stage2-from", help="a results folder: keep its splits, answers and specs, and run stage 2 only")
    a = p.parse_args()
    global ANSWER_MODEL
    ANSWER_MODEL = a.answer_model
    if not a.no_answers:
        ANSWER_SHEET.update(json.loads((ROOT / "samples" / "answers.json").read_text()))
    out = ROOT / a.out
    out.mkdir(parents=True, exist_ok=True)
    ids = [l["id"] for l in json.loads((ROOT / "samples" / "labels.json").read_text())]
    if a.only:
        ids = [i for i in ids if i in a.only]
    if a.stage2_from:
        srcs = [f for f in sorted((ROOT / a.stage2_from).glob(f"*.{a.model}.*.json")) if f.name.split(".")[0] in ids]
        with ThreadPoolExecutor(6) as pool:
            list(pool.map(lambda f: rerun_stage2(a.model, f, out / f.name), srcs))
        return
    jobs = [(i, out / f"{i}.{a.model}.{n}.json") for i in ids for n in range(a.repeats)]
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(lambda j: run_one(a.model, *j), jobs))


if __name__ == "__main__":
    main()
