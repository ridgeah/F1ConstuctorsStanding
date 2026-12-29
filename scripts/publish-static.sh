#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/public"
PUBLISH_DIR="$(mktemp -d)"
dotnet publish "$ROOT/src/F1Constructors.Web/F1Constructors.Web.csproj" -c Release -o "$PUBLISH_DIR"
rm -rf "$OUT"
mkdir -p "$OUT"
cp -a "$PUBLISH_DIR/wwwroot/." "$OUT/"
find "$OUT" \( -name '*.br' -o -name '*.gz' -o -name '*.map' \) -delete
rm -rf "$PUBLISH_DIR"
