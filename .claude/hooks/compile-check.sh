#!/usr/bin/env bash
# Stop hook: when C# (or asmdefs, or the package manifest) changed since the last clean compile and the
# Unity editor has the project open, recompile through the Unity CLI. On errors, exit 2 so Claude keeps
# working and sees them. Skipped when the editor is closed or in play mode; the verify skill still applies.
cd "$(dirname "$0")/../.." || exit 0
input=$(cat)
again=false
printf '%s' "$input" | grep -Eq '"stop_hook_active" *: *true' && again=true

state=Logs/claude-hooks
mkdir -p "$state" 2>/dev/null || exit 0
ok_file=$state/compile-ok
reported_file=$state/compile-reported

# Fingerprint of the current content of every tracked or new, non-ignored compile input.
fp=$(git ls-files -co --exclude-standard -- '*.cs' '*.asmdef' '*.asmref' 'Packages/manifest.json' 2>/dev/null \
  | sort -u | while IFS= read -r f; do [ -f "$f" ] && printf '%s\n' "$f"; done \
  | { files=$(cat); printf '%s\n' "$files"; printf '%s\n' "$files" | git hash-object --stdin-paths 2>/dev/null; } \
  | sha1sum | cut -d' ' -f1)
[ -n "$fp" ] || exit 0
[ "$fp" = "$(cat "$ok_file" 2>/dev/null)" ] && exit 0
[ "$fp" = "$(cat "$reported_file" 2>/dev/null)" ] && exit 0  # these errors were already reported

# Editor open? Unity holds Temp/UnityLockfile locked while the project is open.
lock=Temp/UnityLockfile
[ -f "$lock" ] || exit 0
( exec 3>>"$lock" ) 2>/dev/null && exit 0
command -v unity >/dev/null 2>&1 || exit 0

export UNITY_NO_CONSENT_PROMPT=1
editor=$(unity command editor status --caller plugin --skill verify --no-banner --format json 2>/dev/null) || exit 0
printf '%s' "$editor" | grep -q '"playMode" *: *"stopped"' || exit 0  # never disturb a play session

out=$(unity recompile --no-banner --format json 2>&1)
if printf '%s' "$out" | grep -Eq '"failed" *: *true|"errors" *: *[1-9]'; then
  printf '%s\n' "$fp" > "$reported_file"
  if $again; then
    printf '%s\n' '{"systemMessage":"Unity still reports compile errors. See: unity recompile"}'
    exit 0
  fi
  {
    echo "Unity reports compile errors after this turn. Fix them, then finish."
    echo "If they are in code you did not touch this session (the user's work in progress), don't fix them; tell the user."
    printf '%s\n' "$out" | head -c 6000
  } >&2
  exit 2
fi
if printf '%s' "$out" | grep -Eq '"success" *: *true'; then
  printf '%s\n' "$fp" > "$ok_file"
  rm -f "$reported_file"
  exit 0
fi
printf '%s\n' '{"systemMessage":"Compile check skipped: unity recompile gave no result."}'
exit 0
