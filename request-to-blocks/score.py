"""Check and score the runs of a result folder.

Usage: python score.py results/<name>   (writes results/<name>/score.md)

Two kinds of test:
- checks: rules that code tests with no label (catalog IDs, line cover, calls, events, provider rule).
- gold: compare with samples/labels.json (systems, links, provider, features, steps).
"""
import itertools, json, sys, pathlib
from collections import defaultdict, Counter
import jsonschema, yaml

ROOT = pathlib.Path(__file__).parent
# One system catalog for each app (label field "app"). main() sets CAT for the app of each run.
CATS = {"notes": yaml.safe_load((ROOT / "catalog" / "systems.yaml").read_text())["systems"],
        "blockstore": yaml.safe_load((ROOT / "apps" / "blockstore" / "systems.yaml").read_text())["systems"]}
CAT = CATS["notes"]
SCHEMA = json.loads((ROOT / "stage2" / "blocks.schema.json").read_text())
SCHEMA_V0 = json.loads((ROOT / "prompts" / "blocks-v0.schema.json").read_text())  # runs with no clarify step


def providers(feature):
    return [s for s, d in CAT.items() if feature in d["features"]]


def rule_pick(provs):
    used = [p for p in provs if CAT[p].get("in_use")]
    if len(used) == 1:
        return used[0]
    return min(provs, key=lambda p: CAT[p].get("preference", 99))


def checks(spec, b, schema=SCHEMA):
    """Return the list of failed checks of one output."""
    fails = []
    try:
        jsonschema.validate(b, schema)
    except jsonschema.ValidationError as e:
        return ["schema: " + e.message[:80]]
    scope = {s["id"] for s in b["scope"]["systems"]}
    links = {(l["from"], l["to"], l["uses"]) for l in b["scope"]["links"]}
    for s in scope - set(CAT):
        fails.append(f"system not in catalog: {s}")
    feats = {f["id"]: f for f in b["features"]}
    work = {f["id"] for f in b["features"] if f["status"] in ("new", "changed")}
    covered = {ln for f in b["features"] if f["status"] != "reused" for ln in f["lines"]}
    for r in spec["requirements"]:
        if r["id"] not in covered:
            fails.append(f"line not covered: {r['id']}")
    for f in b["features"]:
        known = f["system"] in CAT and f["id"] in CAT[f["system"]]["features"]
        if f["status"] in ("changed", "reused") and not known:
            fails.append(f"{f['status']} feature not in catalog: {f['system']}.{f['id']}")
        if f["status"] == "new" and known:
            fails.append(f"new feature is in catalog: {f['id']}")
    # From v8: each behaviour has an EARS line, and each line names a behaviour of the spec.
    if "behaviors" in spec:
        bids = {x["id"] for x in spec["behaviors"]}
        for x in spec["behaviors"]:
            if not any(r.get("behavior") == x["id"] for r in spec["requirements"]):
                fails.append(f"behaviour with no line: {x['id']}")
        for r in spec["requirements"]:
            if r.get("behavior") not in bids:
                fails.append(f"line with no behaviour: {r['id']}")
    # From v7: a modified capability of the spec is a changed feature in the blocks (not a new feature).
    changed_ids = {(f["system"], f["id"]) for f in b["features"] if f["status"] == "changed"}
    for cap in spec.get("capabilities", []):
        if cap["status"] == "modified" and cap["system"] in CAT and cap["id"] in CAT[cap["system"]]["features"] \
                and (cap["system"], cap["id"]) not in changed_ids:
            fails.append(f"modified capability not changed: {cap['system']}.{cap['id']}")
    composed = {c["feature"] for c in b["compose"]}
    for w in work - composed:
        fails.append(f"no steps: {w}")
    for c in composed - work:
        fails.append(f"steps for a feature that is not new or changed: {c}")
    steps = [s for c in b["compose"] for s in c["steps"]]
    published = {s["arg"].strip() for s in steps if s["op"] == "publish"}
    catalog_events = {e for s in scope if s in CAT for e in CAT[s].get("events", [])}
    called = set()
    for s in steps:
        if s["op"] == "call":
            sysid, _, feat = s["arg"].strip().partition(".")
            called.add((sysid, feat))
            if sysid not in CAT or feat not in CAT[sysid]["features"]:
                fails.append(f"call not in catalog: {s['arg']}")
            elif sysid not in scope:
                fails.append(f"call to a system out of scope: {s['arg']}")
            elif not any(l[1] == sysid and l[2] == feat for l in links):
                fails.append(f"call with no link: {s['arg']}")
        if s["op"] == "on":
            ev = s["arg"].strip()
            if ev not in published and ev not in catalog_events:
                fails.append(f"on with no publisher: {ev}")
    for l in links:
        if (l[1], l[2]) not in called:
            fails.append(f"link with no call: {l[1]}.{l[2]}")
    chosen = {c["feature"]: c for c in b["choose"]}
    for sysid, feat in called:
        provs = providers(feat)
        if len(provs) > 1:
            c = chosen.get(feat)
            if not c:
                fails.append(f"no provider choice: {feat}")
            elif c["pick"] != sysid:
                fails.append(f"call does not use the pick: {feat}")
            elif c["rule"] != "forced_by" and c["pick"] != rule_pick(provs):
                fails.append(f"provider rule gives {rule_pick(provs)}: {feat}")
    if any(s["op"] == "draft" for s in steps):
        fails.append("draft primitive (side effect, not a fault)")
    return fails


def match_ops(gold, ops):
    """Number of gold steps (with alternatives a|b) that the output steps cover, one step each."""
    left = Counter(ops)
    n = 0
    for g in sorted(gold, key=lambda g: g.count("|")):
        for alt in g.split("|"):
            if left[alt] > 0:
                left[alt] -= 1
                n += 1
                break
    return n


def gold(lab, b):
    """Return a dict of gold tests -> bool, and the steps recall as (hit, total)."""
    sys_out = {s["id"]: s["change"] for s in b["scope"]["systems"]}
    ok_sys = all(s in sys_out and sys_out[s] in ch for s, ch in lab["systems"].items()) and \
        set(sys_out) <= set(lab["systems"]) | set(lab["optional_systems"])
    links = {f"{l['from']}>{l['to']}:{l['uses']}" for l in b["scope"]["links"]}
    ok_links = set(lab["links"]) <= links and all(
        l in lab.get("links_ok", []) or l.split(">")[1].split(":")[0] in lab["optional_systems"]
        for l in links - set(lab["links"]))
    picks = {c["feature"]: c["pick"] for c in b["choose"]}
    ok_choose = all(picks.get(f) == p for f, p in lab["choose"].items() if f in picks or
                    any(l.endswith(":" + f) for l in lab["links"]))
    changed = {f["id"] for f in b["features"] if f["status"] == "changed"}
    ok_changed = (not lab["changed_any"] or changed & set(lab["changed_any"])) and \
        changed <= set(lab["changed_any"]) | set(lab["changed_ok"])
    reused = {f"{f['system']}.{f['id']}" for f in b["features"] if f["status"] == "reused"}
    ok_reused = set(lab["reused"]) <= reused
    n_new = sum(1 for f in b["features"] if f["status"] == "new")
    ok_new = lab["new_count"][0] <= n_new <= lab["new_count"][1]
    ops = [s["op"] for c in b["compose"] for s in c["steps"]]
    hit = match_ops(lab["ops"], ops)
    return {"systems": ok_sys, "links": ok_links, "provider": ok_choose, "changed": bool(ok_changed),
            "reused": ok_reused, "new": ok_new}, (hit, len(lab["ops"])), len(ops)


def shape(b):
    """The levels 1 and 2 only: systems, changed and reused features, count of new features."""
    return signature(b)[:3]


def signature(b):
    return (tuple(sorted((s["id"], s["change"]) for s in b["scope"]["systems"])),
            tuple(sorted(f["id"] for f in b["features"] if f["status"] != "new")),
            sum(1 for f in b["features"] if f["status"] == "new"),
            tuple(sorted(s["op"] for c in b["compose"] for s in c["steps"])))


def merge(changes):
    """One change from many: the union of systems, links, provider choices, features and steps. For gold tests only."""
    if len(changes) == 1:
        return changes[0]
    rank = {"none": 0, "extend": 1, "change": 2, "new": 3}
    sys_, links, choose, feats, compose = {}, {}, {}, {}, []
    order = {"reused": 0, "changed": 1, "new": 2}
    for c in changes:
        b = c["blocks"]
        for s in b["scope"]["systems"]:
            if s["id"] not in sys_ or rank.get(s["change"], 0) > rank.get(sys_[s["id"]]["change"], 0):
                sys_[s["id"]] = s
        for l in b["scope"]["links"]:
            links[(l["from"], l["to"], l["uses"])] = l
        for x in b["choose"]:
            choose.setdefault(x["feature"], x)
        for f in b["features"]:
            k = (f["system"], f["id"])
            if k not in feats or order[f["status"]] > order[feats[k]["status"]]:
                feats[k] = f
        compose += b["compose"]
    blocks = {"scope": {"systems": list(sys_.values()), "links": list(links.values())}, "choose": list(choose.values()),
              "features": list(feats.values()), "compose": compose, "drafts": {"primitives": [], "systems": []}}
    return {**changes[0], "blocks": blocks, "merged": len(changes), "sources": changes}


# Tests that are shown but not in "All gold": the number of new features depends on how finely the model cuts them,
# like the number of changes (user decision, 2026-12-19).
INFO = {"new"}


def units(r, lab, labels):
    """The scored units of one run: (label, change) pairs. A v0 to v3 run is one unit. From v4, a sample without parts
    is one unit: the merged output of all its changes. A sample with parts (X) has one unit for each part. The split
    size is free there too: each change goes to one part, and a part merges its changes. The scorer tries each
    assignment of changes to parts and keeps the one with the most gold tests that pass. A part with no change is None."""
    if "changes" not in r:
        return [(lab, r if r.get("blocks") else None)]
    if "parts" not in lab:
        # The split size is free (user decision): score the merged output of all changes against the full label.
        if not r["changes"] or not all(c.get("blocks") for c in r["changes"]):
            return [(lab, None)]
        return [(lab, merge(r["changes"]))]
    parts = [labels[p] for p in lab["parts"]]
    left = [c for c in r["changes"] if c.get("blocks")]
    best, best_key = None, None
    for pick in itertools.product(range(len(parts)), repeat=len(left)):
        groups = [[c for c, i in zip(left, pick) if i == k] for k in range(len(parts))]
        key = [0, 0, 0]
        for pl, g in zip(parts, groups):
            if g:
                tests, (hit, _), _ = gold(pl, merge(g)["blocks"] if len(g) > 1 else g[0]["blocks"])
                key[0] += sum(v for k, v in tests.items() if k not in INFO)
                key[1] += 1
                key[2] += hit
        if best_key is None or key > best_key:
            best, best_key = groups, key
    return [(pl, (merge(g) if len(g) > 1 else g[0]) if g else None) for pl, g in zip(parts, best or [[] for _ in parts])]


def main(folder):
    folder = ROOT / folder
    labels = {l["id"]: l for l in json.loads((ROOT / "samples" / "labels.json").read_text())}
    order = list(labels)
    runs = defaultdict(list)
    for f in sorted(folder.glob("*.json")):
        r = json.loads(f.read_text())
        runs[(r["model"], r["id"])].append(r)
    out = ["# Score", ""]
    totals = defaultdict(lambda: defaultdict(float))
    rows = []
    for (model, sid), rs in sorted(runs.items(), key=lambda kv: (kv[0][0], order.index(kv[0][1]))):
        lab = labels[sid]
        global CAT
        CAT = CATS[lab.get("app", "notes")]
        sigs, shapes = set(), set()
        for r in rs:
            t = totals[model]
            t["runs"] += 1
            t["cost"] += r["cost_usd"] or 0
            v4 = "changes" in r
            if v4:
                n_parts = len(lab.get("parts", [sid]))
                # Split right: each part of an X sample gets at least one change (from v6; v4 and v5 asked one change for each part)
                t["split_ok"] += "parts" not in lab or all(c for _, c in units(r, lab, labels))
                t["changes"] += len(r["changes"])
                t["asks"] += sum(bool(c.get("asks") or c.get("answers")) for c in r["changes"])  # from v6 the test user answers
            run_ok = True
            for pl, c in units(r, lab, labels):
                t["units"] += 1
                pid = pl["id"] if pl["id"] != sid else sid
                if not c:
                    asked = v4 and any(x.get("asks") for x in r["changes"])
                    t["asked_units" if asked else "errors"] += 1
                    run_ok = False
                    rows.append(f"| {model} | {pid} | {'asks the user' if asked else 'error'} | | | | |")
                    continue
                srcs = c["sources"] if c.get("merged") else [c]
                fails = [f for s in srcs for f in checks(s["spec"], s["blocks"], SCHEMA if "clarify" in s else SCHEMA_V0)]
                real = [f for f in fails if not f.startswith("draft")]
                t["checks_ok"] += not real
                g, (hit, tot), n_ops = gold(pl, c["blocks"])
                for k, v in g.items():
                    t[k] += v
                passed = all(v for k, v in g.items() if k not in INFO)
                t["all_gold"] += passed
                run_ok = run_ok and passed
                t["hit"] += hit
                t["tot"] += tot
                t["ops"] += n_ops
                if pl["id"] == sid:
                    sigs.add(signature(c["blocks"]))
                    shapes.add(shape(c["blocks"]))
                miss = ", ".join(k + (" (info)" if k in INFO else "") for k, v in g.items() if not v) or "-"
                nq = len((c.get("clarify") or {}).get("questions", []))
                t["questions"] += nq
                rows.append(f"| {model} | {pid} | {c['spec']['change_type']} | {nq} | {miss} | {hit}/{tot} ({n_ops}) | "
                            f"{'; '.join(fails) or '-'} |")
            t["run_ok"] += run_ok
        totals[model]["samples"] += 1
        totals[model]["stable"] += len(sigs) == 1 and len(rs) > 1
        totals[model]["shape_stable"] += len(shapes) == 1 and len(rs) > 1
        totals[model]["multi"] += len(rs) > 1
    out += ["A unit is one labelled change. A v0 to v3 run is one unit. From v4, a run of an X sample has one unit for each part, and a run of another sample is one unit: the merged output of all its changes. The split size is free: in an X sample, each change goes to the part where it fits best, and a part merges its changes. Split right counts X samples only: each part gets at least one change.", "",
            "| Model | Runs | Units | Units scored | Checks pass | All gold | Systems | Links | Provider | Changed | Reused | New count | Step recall | Steps per unit | Same levels 1-2 | Same steps | Questions/unit | Split right | Changes asking | Runs all pass | Cost/run |",
            "|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
    for m, t in totals.items():
        n = t["units"] - t["errors"] - t["asked_units"]
        pct = lambda k, d=None: f"{100 * t[k] / (d if d is not None else n):.0f}%" if (d if d is not None else n) else "-"
        stable = f"{int(t['shape_stable'])}/{int(t['multi'])} | {int(t['stable'])}/{int(t['multi'])}" if t["multi"] else "- | -"
        split = pct("split_ok", t["runs"]) if t["changes"] else "-"
        asks = f"{int(t['asks'])}/{int(t['changes'])}" if t["changes"] else "-"
        out.append(f"| {m} | {int(t['runs'])} | {int(t['units'])} | {int(n)} | {pct('checks_ok')} | {pct('all_gold')} | {pct('systems')} | {pct('links')} | "
                   f"{pct('provider')} | {pct('changed')} | {pct('reused')} | {pct('new')} | "
                   f"{100 * t['hit'] / max(t['tot'], 1):.0f}% | {t['ops'] / max(n, 1):.1f} | {stable} | {t['questions'] / max(n, 1):.1f} | "
                   f"{split} | {asks} | {pct('run_ok', t['runs'])} | {t['cost'] / max(t['runs'], 1):.3f} |")
    out += ["", "## Units", "", "| Model | Sample or part | Change type | Questions | Gold misses | Steps hit/gold (out) | Checks failed |",
            "|---|---|---|---|---|---|---|"] + rows
    (folder / "score.md").write_text("\n".join(out) + "\n")
    print("\n".join(out))


if __name__ == "__main__":
    main(sys.argv[1])
