#!/usr/bin/env bash
# Rebuild the Windows capture player and take screenshots.
# Usage: Tools/capture.sh <outdir> "<script>" [extra args]
set -e
cd "$(dirname "$0")/.."
OUT="$1"; SCRIPT="$2"; shift 2
UNITY="/d/Unity/6000.3.29f1/Editor/Unity.exe"
"$UNITY" -batchmode -projectPath "D:/Colorfall" -executeMethod Colorfall.EditorTools.BuildTools.WindowsCapture -logFile "D:/Colorfall/Builds/logs/win_build.log" || { grep -E "error CS|error" Builds/logs/win_build.log | head -20; exit 1; }
rm -rf "$OUT"
timeout 300 ./Builds/Win/Colorfall.exe -screen-width 540 -screen-height 1170 -screen-fullscreen 0 -logFile "D:/Colorfall/Builds/logs/capture_run.log" -cfCapture "$OUT" -cfScript "$SCRIPT" "$@" || true
ls "$OUT"
grep -E "Exception" Builds/logs/capture_run.log | sort | uniq -c | head -10 || true
