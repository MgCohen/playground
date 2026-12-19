"""Score the specs of a result folder against samples/labels.json.

Usage: python score.py results/<name>   (writes results/<name>/score.md)
"""
import json, re, sys, pathlib
from collections import defaultdict
import jsonschema

ROOT = pathlib.Path(__file__).parent
EARS = {
    "event": r"^When .+, the .+ shall .+",
    "state": r"^While .+, the .+ shall .+",
    "unwanted": r"^If .+, then the .+ shall .+",
    "optional": r"^Where .+, the .+ shall .+",
    "ubiquitous": r"^The .+ shall .+",
    "complex": r"^(While|When|Where|If) .+ shall .+",
}


def lint_line(req):
    """Return a list of faults of one EARS line."""
    faults = []
    text = req["text"].strip()
    if not re.match(EARS[req["pattern"]], text):
        faults.append("form")
    subject = req["subject"].strip()
    if subject.lower() in ("system", "the system"):
        faults.append("system-subject")
    elif subject.lower() not in text.lower().split(" shall ")[0]:
        # The subject must name the part before "shall" ("list-notes" fits "the list-notes slice shall").
        faults.append("subject-mismatch")
    if text.lower().count(" shall ") != 1:
        faults.append("shall-count")
    return faults


def main(folder):
    folder = ROOT / folder
    schema = json.loads((ROOT / "spec.schema.json").read_text())
    labels = {l["id"]: l for l in json.loads((ROOT / "samples" / "labels.json").read_text())}
    runs = defaultdict(list)
    for f in sorted(folder.glob("*.json")):
        r = json.loads(f.read_text())
        runs[(r["model"], r["id"])].append(r)

    rows, totals = [], defaultdict(lambda: defaultdict(float))
    for (model, sid), rs in sorted(runs.items(), key=lambda kv: (kv[0][0], list(labels).index(kv[0][1]))):
        lab = labels[sid]
        for r in rs:
            t = totals[model]
            t["runs"] += 1
            t["cost"] += r["cost_usd"] or 0
            spec = r["spec"]
            if not spec:
                t["errors"] += 1
                rows.append((model, sid, "error", "", "", "", ""))
                continue
            try:
                jsonschema.validate(spec, schema)
                valid = True
            except jsonschema.ValidationError:
                valid = False
            ct_ok = spec["change_type"] in lab["change_type"]
            tg_ok = spec["target"] in lab["target"]
            faults = [f for q in spec["requirements"] for f in lint_line(q)]
            bad_lines = sum(1 for q in spec["requirements"] if lint_line(q))
            t["valid"] += valid
            t["ct"] += ct_ok
            t["tg"] += tg_ok
            t["both"] += ct_ok and tg_ok
            t["lines"] += len(spec["requirements"])
            t["bad_lines"] += bad_lines
            if "status" in lab:
                t["status_n"] += 1
                t["status_ok"] += spec["status"] == lab["status"]
            rows.append((model, sid, "ok" if valid else "invalid",
                         f"{spec['change_type']}{'' if ct_ok else ' ✗'}",
                         f"{spec['target']}{'' if tg_ok else ' ✗'}",
                         f"{len(spec['requirements'])} / {bad_lines}",
                         ", ".join(sorted(set(faults)))))
        # Stability: same change_type and target in all repeats.
        pairs = {(r["spec"]["change_type"], r["spec"]["target"]) for r in rs if r["spec"]}
        totals[model]["samples"] += 1
        totals[model]["stable"] += len(pairs) == 1

    out = ["# Score", "", "| Model | Runs | Schema | Change type | Target | Both | Stable | EARS faults | Cost (USD) |",
           "|---|---|---|---|---|---|---|---|---|"]
    for m, t in totals.items():
        n = t["runs"]
        out.append(f"| {m} | {int(n)} | {t['valid']/n:.0%} | {t['ct']/n:.0%} | {t['tg']/n:.0%} | {t['both']/n:.0%} | "
                   f"{int(t['stable'])}/{int(t['samples'])} | {int(t['bad_lines'])}/{int(t['lines'])} lines | {t['cost']:.2f} |")
    out += ["", "## Runs", "", "| Model | ID | Schema | Change type | Target | Lines / bad | Faults |", "|---|---|---|---|---|---|---|"]
    out += [f"| {' | '.join(r)} |" for r in rows]
    (folder / "score.md").write_text("\n".join(out) + "\n")
    print("\n".join(out[:4 + len(totals)]))


if __name__ == "__main__":
    main(sys.argv[1])
