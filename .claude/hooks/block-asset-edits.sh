#!/usr/bin/env bash
# PreToolUse hook (Edit|Write): while the Unity editor has this project open, refuse hand edits
# to Unity-serialized files. The editor doesn't see them and may overwrite them from memory.
# Exit 2 blocks the tool call and shows stderr to Claude.
cd "$(dirname "$0")/../.." || exit 0
input=$(cat)

path=$(printf '%s' "$input" | grep -o '"file_path" *: *"[^"]*"' | head -n 1 | sed 's/^.*: *"//; s/"$//')
[ -n "$path" ] || exit 0
printf '%s' "$path" | grep -Eiq '\.(unity|prefab|asset|mat|anim|controller|overrideController|physicsMaterial2D|spriteatlas|spriteatlasv2|meta)$' || exit 0

# Unity holds Temp/UnityLockfile locked while the project is open. A file we can open is stale.
lock=Temp/UnityLockfile
[ -f "$lock" ] || exit 0
( exec 3>>"$lock" ) 2>/dev/null && exit 0

cat >&2 <<EOF
Blocked: the Unity editor has this project open, so don't hand-edit Unity-serialized files ($path).
The editor won't see the change and may overwrite it. Make the change through the editor instead:
an editor script or builder method run with \`unity command script eval\`, or other \`unity command\` groups
(prefab, gameobject, scene). If a hand edit is really needed, ask the user to close the editor first.
EOF
exit 2
