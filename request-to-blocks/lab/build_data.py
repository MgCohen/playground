"""Write lab/data.json from the repository files: config, schemas, samples, labels and the v0 runs.

Usage: python lab/build_data.py   (then publish lab/index.html, lab/app.js and lab/data.json)
"""
import json, glob, pathlib

ROOT = pathlib.Path(__file__).parent.parent
rd = lambda p: (ROOT / p).read_text()
data = {
    "config": {"stage1_prompt": rd("stage1/prompt.md"), "stage1_context": rd("stage1/notes-app.md"),
               "stage2_prompt": rd("stage2/prompt.md"), "systems": rd("catalog/systems.yaml"),
               "primitives": rd("catalog/primitives.yaml")},
    "schemas": {"spec": json.loads(rd("stage1/spec.schema.json")), "blocks": json.loads(rd("stage2/blocks.schema.json"))},
    "samples": [{**l, "request": rd(f"samples/requests/{l['id']}.md").strip()} for l in json.loads(rd("samples/labels.json"))],
    "baseline": [{**json.loads(pathlib.Path(f).read_text()), "n": int(f.split(".")[-2])}
                 for f in sorted(glob.glob(str(ROOT / "results/v0/*.json")))],
}
(ROOT / "lab" / "data.json").write_text(json.dumps(data, separators=(",", ":")))
