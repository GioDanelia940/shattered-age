#!/usr/bin/env bash
# Run Unity headless against this project. The editor must NOT have the project open.
#
#   tools/unity.sh check                         open, import, compile, quit; print compile errors
#   tools/unity.sh exec <Namespace.Class.Method>  run a static editor method, then quit
#   tools/unity.sh test [PlayMode|EditMode]      run tests and print a summary (default PlayMode)
#   tools/unity.sh shot [scene] [out.png] [-views "x,y;..."] [-hide "Front,..."]
#                                                render a scene overview + main camera view to PNG, plus 1280x720
#                                                close-ups at the game's scale centred on each -views spot
#
# Logs go to Logs/batch/. Set UNITY_EDITOR to override the editor path.
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="$(sed -n 's/^m_EditorVersion: //p' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
UNITY="${UNITY_EDITOR:-/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Unity.exe}"
WINROOT="$(cygpath -w "$ROOT")"
LOGDIR="$ROOT/Logs/batch"
mkdir -p "$LOGDIR"

die() { echo "error: $*" >&2; exit 1; }
[ -x "$UNITY" ] || die "Unity editor not found at $UNITY"

ensure_project_closed() {
  local open
  open=$(powershell.exe -NoProfile -Command "
    \$root = '$WINROOT'.ToLower().TrimEnd('\\')
    Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" |
      Where-Object { \$_.CommandLine -and (\$_.CommandLine -replace '/', '\\').ToLower().Contains(\$root) } |
      Select-Object -First 1 | ForEach-Object { 'open' }" | tr -d '\r')
  [ "$open" = "open" ] && die "Unity already has this project open. Close the editor first, or do this step in the editor."
  return 0
}

run_unity() { # run_unity <logfile> <args...>
  local log="$1"; shift
  "$UNITY" -batchmode -projectPath "$WINROOT" -logFile "$(cygpath -w "$log")" "$@"
}

report_log() { # print compiler errors and exceptions from a log
  grep -E "error CS[0-9]+|Scripts have compiler errors|Exception:|\[SandboxBuilder\]|\[BatchTools\]" "$1" \
    | grep -v "^UnityEngine\." | sort -u | head -40
}

cmd="${1:-}"; shift || true
case "$cmd" in
  check)
    ensure_project_closed
    log="$LOGDIR/check.log"
    run_unity "$log" -nographics -quit; code=$?
    report_log "$log"
    [ $code -eq 0 ] && echo "check: OK (compiled clean)" || echo "check: FAILED (exit $code) - see $log"
    exit $code ;;
  exec)
    [ $# -ge 1 ] || die "usage: tools/unity.sh exec <Namespace.Class.Method> [args]"
    ensure_project_closed
    method="$1"; shift
    log="$LOGDIR/exec-${method##*.}.log"
    run_unity "$log" -executeMethod "$method" -quit "$@"; code=$?
    report_log "$log"
    [ $code -eq 0 ] && echo "exec $method: OK" || echo "exec $method: FAILED (exit $code) - see $log"
    exit $code ;;
  test)
    ensure_project_closed
    platform="${1:-PlayMode}"
    log="$LOGDIR/test-$platform.log"; results="$LOGDIR/test-$platform.xml"
    rm -f "$results"
    run_unity "$log" -nographics -runTests -testPlatform "$platform" -testResults "$(cygpath -w "$results")"; code=$?
    if [ -f "$results" ]; then
      python - "$results" <<'EOF'
import sys, xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
print(f"tests: {root.get('passed')} passed, {root.get('failed')} failed, {root.get('skipped')} skipped (total {root.get('total')}, {float(root.get('duration', 0)):.1f}s)")
for case in root.iter('test-case'):
    mark = {'Passed': 'PASS', 'Failed': 'FAIL'}.get(case.get('result'), case.get('result'))
    print(f"  {mark}  {case.get('classname').split('.')[-1]}.{case.get('name')}")
    msg = case.find('./failure/message')
    if msg is not None and msg.text:
        print('        ' + msg.text.strip().replace('\n', '\n        '))
EOF
    else
      report_log "$log"; echo "no results file - see $log"
    fi
    exit $code ;;
  shot)
    ensure_project_closed
    scene="${1:-Assets/_Project/Scenes/Sandbox/MovementSandbox.unity}"
    out="${2:-$LOGDIR/scene.png}"
    log="$LOGDIR/shot.log"
    shift $(( $# < 2 ? $# : 2 ))
    run_unity "$log" -executeMethod ShatteredAge.EditorTools.BatchTools.CaptureScene -quit \
      -scene "$scene" -out "$(cygpath -w "$out")" "$@"; code=$?
    report_log "$log"
    [ $code -eq 0 ] && echo "shot: $out" || echo "shot: FAILED (exit $code) - see $log"
    exit $code ;;
  *)
    sed -n '2,10p' "$0"; exit 2 ;;
esac
