#!/usr/bin/env bash
# Runs the demo calls against a running host and writes each response to docs/demo/.
# Start the host first: dotnet run --project src/BlockStore.Web
set -euo pipefail
base="${BLOCKSTORE_URL:-http://127.0.0.1:7790}/api"
out="$(dirname "$0")/../docs/demo"
mkdir -p "$out"

call() { # name method path [body]
  local name=$1 method=$2 path=$3 body=${4:-}
  if [ -n "$body" ]; then
    curl -s -X "$method" "$base$path" -H 'content-type: application/json' -d "$body" > "$out/$name.json"
  else
    curl -s -X "$method" "$base$path" > "$out/$name.json"
  fi
  echo "$name: $method $path"
}

call 01-types GET /types
call 02-spec-before GET /docs/SPEC-1
call 03-task3 GET /docs/TASK-3
version=$(grep -o '"version": [0-9]*' "$out/03-task3.json" | tail -1 | grep -o '[0-9]*')
call 04-set-task3-done PATCH /docs/TASK-3/properties "{\"expectedVersion\": $version, \"title\": \"Instantiate templates with inputs\", \"properties\": {\"Status\": \"Done\"}}"
call 05-stale-write PATCH /docs/TASK-3/properties "{\"expectedVersion\": $version, \"properties\": {\"Points\": 9}}"
call 06-spec-after GET /docs/SPEC-1
call 07-query POST /collections/tasks/query '{"filter": [{"prop": "Points", "op": "gt", "value": 1}], "sort": [{"prop": "Points", "descending": true}], "columns": ["Status", "Points", "Spec"]}'
call 08-instantiate POST /templates/spec/instantiate '{"title": "Second spec", "inputs": {"owner": "Ana"}}'
call 09-new-task POST /docs '{"title": "Only for the second spec", "collection": "tasks", "properties": {"Status": "Todo", "Points": 8, "Spec": ["SPEC-2"]}}'
call 10-spec2 GET /docs/SPEC-2
call 11-invalid POST /docs '{"title": "Bad", "collection": "tasks", "properties": {"Status": "Maybe"}}'
call 12-changes GET /changes
