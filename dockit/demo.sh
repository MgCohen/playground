#!/usr/bin/env bash
# The two user flows on a copy of the sample store: fill a document from a dump, then adjust it.
set -euo pipefail
cd "$(dirname "$0")"
dotnet build DocKit.csproj -v q -nologo >/dev/null
work=$(mktemp -d)
cp -r store "$work/store"
rm -f "$work"/store/.index.db*
dockit() { artifacts/bin/DocKit/debug/dockit "$@" --store "$work/store"; }

echo "== 1. Fill: new document from examples/dump.md"
dockit new --template concept-brief --title "Export spike" --context examples/dump.md --changes '{"props.Project": "DocKit"}'
dockit sheet --doc export-spike > "$work/sheet.json"
echo "sheet: $work/sheet.json"

echo "== 2. The agent saves all slots. One slot fails the schema check (one pillar, minimum 2)"
dockit save --doc export-spike --changes examples/fill-export-spike.json || true

echo "== 3. The agent fixes only the failed slot"
dockit save --doc export-spike --changes examples/fix-export-spike.json

echo "== 4. Adjust: 'make the idea title shorter'"
dockit save --doc export-spike --changes '{"idea.title": "Export to other tools"}'

echo "== 5. A change in another document shows at the next render"
dockit save --doc dockit --changes '{"props.Lead": "Bea"}' >/dev/null
dockit render --doc export-spike --format md
dockit render --doc export-spike --format html --out "$work/export-spike.html"

echo "== 6. Relations: view with rollups, backlinks"
dockit view --template project
dockit view --template concept-brief --sort Effort --desc true
dockit backlinks --doc dockit | head -20
echo "work folder: $work"
