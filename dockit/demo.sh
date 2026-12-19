#!/usr/bin/env bash
# The two user flows on a copy of the sample store: fill a document from a dump, then adjust it.
set -euo pipefail
cd "$(dirname "$0")"
dotnet build DocKit.csproj -v q -nologo >/dev/null
work=$(mktemp -d)
cp -r store "$work/store"
rm -f "$work"/store/.index.db*
dockit() { bin/Debug/net10.0/dockit --store "$work/store" "$@"; }

echo "== 1. Fill: new document from examples/dump.md"
dockit new concept-brief --title "Export spike" --context examples/dump.md --prop Project=DocKit
dockit sheet export-spike > "$work/sheet.json"
echo "sheet: $work/sheet.json"

echo "== 2. The agent saves all slots. One slot fails the schema check (one pillar, minimum 2)"
dockit save export-spike --data examples/fill-export-spike.json || true

echo "== 3. The agent fixes only the failed slot"
dockit save export-spike --data examples/fix-export-spike.json

echo "== 4. Adjust: 'make the idea title shorter'"
dockit set "export-spike#idea.title" "Export to other tools"

echo "== 5. A change in another document shows at the next render"
dockit set "dockit#props.Lead" "Bea" >/dev/null
dockit render export-spike --format md
dockit render export-spike --format html --out "$work/export-spike.html"

echo "== 6. Relations: view with rollups, backlinks"
dockit view project
dockit view concept-brief --sort Effort --desc
dockit backlinks dockit | head -20
echo "work folder: $work"
