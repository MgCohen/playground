#!/bin/sh
# Stall watch for a wave. The root runs it in the background. It exits (and so wakes the root) when the wave
# shows no progress, or when the wave is done.
# Progress = a change in pr-ledger.jsonl, runs.jsonl, decisions.md or final-state.md.
# Usage: stall-watch.sh <wave dir or wave name> [stall minutes]
# - The stall minutes come from the second argument, else from WAVE_STALL_MINUTES, else 8.
#   wave-watch.ps1 uses the same variable and the same default. Decimal values are correct (0.5 = 30 s).
# - A wave name without a slash means C:/Dev/cleanup-review/waves/<name>.
# - STALL_POLL_SECONDS sets the poll time (default 60). Use it for tests only.
dir="$1"
case "$dir" in
  "") echo "usage: stall-watch.sh <wave dir or wave name> [stall minutes]" >&2; exit 4 ;;
  */*|*\\*) ;;
  *) dir="C:/Dev/cleanup-review/waves/$dir" ;;
esac
[ -d "$dir" ] || { echo "ERROR: no wave folder $dir" >&2; exit 4; }
minutes="${2:-${WAVE_STALL_MINUTES:-8}}"
limit=$(awk -v m="$minutes" 'BEGIN { if (m + 0 <= 0) exit 1; printf "%d", m * 60 }') \
  || { echo "ERROR: stall minutes must be a number above 0, not '$minutes'" >&2; exit 4; }
poll="${STALL_POLL_SECONDS:-60}"
while true; do
  newest=0
  for f in pr-ledger.jsonl runs.jsonl decisions.md final-state.md; do
    [ -f "$dir/$f" ] || continue
    m=$(stat -c %Y "$dir/$f"); [ "$m" -gt "$newest" ] && newest=$m
  done
  if [ -f "$dir/final-state.md" ]; then echo "DONE: final-state.md exists"; exit 0; fi
  # A wave folder with no log file yet counts from the start of this watch.
  [ "$newest" -eq 0 ] && newest=${start:=$(date +%s)}
  age=$(( $(date +%s) - newest ))
  if [ "$age" -ge "$limit" ]; then echo "STALL: no wave progress for $((age/60)) min $((age%60)) s (limit $minutes min)"; exit 0; fi
  sleep "$poll"
done
