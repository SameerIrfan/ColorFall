#!/usr/bin/env bash
# Rebuild the Windows capture player and take screenshots.
# Usage: Tools/capture.sh <outdir> "<script>" [extra args]
set -e
cd "$(dirname "$0")/.."
ROOT="$(pwd -W 2>/dev/null || pwd)"   # project folder, wherever it lives
OUT="$1"; SCRIPT="$2"; shift 2
UNITY="/d/Unity/6000.3.29f1/Editor/Unity.exe"
"$UNITY" -batchmode -projectPath "$ROOT" -executeMethod Colorfall.EditorTools.BuildTools.WindowsCapture -logFile "$ROOT/Builds/logs/win_build.log" || { grep -E "error CS|error" Builds/logs/win_build.log | head -20; exit 1; }
rm -rf "$OUT"
timeout 300 ./Builds/Win/Colorfall.exe -screen-width 540 -screen-height 1170 -screen-fullscreen 0 -logFile "$ROOT/Builds/logs/capture_run.log" -cfCapture "$OUT" -cfScript "$SCRIPT" "$@" || true
ls "$OUT"
grep -E "Exception" Builds/logs/capture_run.log | sort | uniq -c | head -10 || true
