"""Write lab/data.json from the repository files: config, schemas, samples, labels and the baseline runs (v0 to v11).

Usage: python lab/build_data.py   (then publish lab/index.html, lab/app.js and lab/data.json)
"""
import json, glob, pathlib

ROOT = pathlib.Path(__file__).parent.parent
rd = lambda p: (ROOT / p).read_text()
data = {
    "config": {"split_prompt": rd("split/prompt.md"), "clarify_prompt": rd("clarify/prompt.md"), "answer_prompt": rd("answer/prompt.md"), "stage1_prompt": rd("stage1/prompt.md"), "stage1_context": rd("stage1/notes-app.md"),
               "stage2_prompt": rd("stage2/prompt.md"), "systems": rd("catalog/systems.yaml"),
               "primitives": rd("catalog/primitives.yaml")},
    "schemas": {"split": json.loads(rd("split/split.schema.json")), "clarify": json.loads(rd("clarify/clarify.schema.json")), "spec": json.loads(rd("stage1/spec.schema.json")),
                "blocks": json.loads(rd("stage2/blocks.schema.json")), "blocks_v0": json.loads(rd("prompts/blocks-v0.schema.json")),
                "spec_v0": json.loads(rd("prompts/spec-v0.schema.json")),
                "stage1_out": json.loads(rd("stage1/output.schema.json")), "system": json.loads(rd("catalog/system.schema.json"))},
    "apps": {"blockstore": {"context": rd("apps/blockstore/context.md"), "systems": rd("apps/blockstore/systems.yaml")}},
    "facts": json.loads(rd("samples/facts.json")),
    "answer_sheets": json.loads(rd("samples/answers.json")),
    "samples": [{**l, "request": rd(f"samples/requests/{l['id']}.md").strip()} for l in json.loads(rd("samples/labels.json"))],
    "baseline": [{**json.loads(pathlib.Path(f).read_text()), "n": int(f.split(".")[-2]), "batch": v}
                 for v in ("v0", "v1", "v2", "v3", "v4", "v5", "v6", "v7", "v8", "v9", "v10", "v11") for f in sorted(glob.glob(str(ROOT / f"results/{v}/*.json")))],
}
(ROOT / "lab" / "data.json").write_text(json.dumps(data, separators=(",", ":")))
