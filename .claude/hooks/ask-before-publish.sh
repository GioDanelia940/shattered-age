#!/usr/bin/env bash
# PreToolUse hook (Bash|PowerShell): anything that publishes to GitHub (git push, gh pr create/merge,
# gh release create) needs the user's explicit OK, so force a permission prompt even in auto mode.
input=$(cat)

# A command segment starts at the beginning of the command, after ; & | ( { or an escaped newline.
start='("command" *: *"|[;&|({]|\\n)'
git_push='git([[:space:]]+-[^[:space:]]+([[:space:]]+[^-[:space:]][^[:space:]]*)?)*[[:space:]]+push'
gh_publish='gh[[:space:]]+(pr[[:space:]]+(create|merge)|release[[:space:]]+create)'
printf '%s' "$input" | grep -Eq "${start}[[:space:]]*(${git_push}|${gh_publish})([^[:alnum:]_-]|$)" || exit 0

printf '%s\n' '{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"ask","permissionDecisionReason":"Publishing to GitHub (push, PR or release) needs your explicit OK in this project."}}'
exit 0
