#!/usr/bin/env bash
# Builds RouteLines in Release and makes the Thunderstore zip in dist/.
# Runs local only: the build needs Valheim's assemblies from your Steam install.
# The version comes from Version in Plugin.cs and is copied into manifest.json.
set -euo pipefail

command -v zip >/dev/null || { echo "error: zip is required" >&2; exit 1; }
cd "$(dirname "$0")/.."

VERSION="$(sed -n 's/.*const string Version = "\([^"]*\)".*/\1/p' src/RouteLines/Plugin.cs | head -1)"
[[ -n "$VERSION" ]] || { echo "error: no Version in Plugin.cs" >&2; exit 1; }
echo "Packaging RouteLines $VERSION"

dotnet build src/RouteLines -c Release
DLL=src/RouteLines/bin/Release/RouteLines.dll

STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT
mkdir -p "$STAGE/plugins"
cp package/thunderstore/icon.png README.md CHANGELOG.md LICENSE "$STAGE/"
cp "$DLL" "$STAGE/plugins/"
sed -E "s/(\"version_number\": \")[^\"]*\"/\1$VERSION\"/" package/thunderstore/manifest.json > "$STAGE/manifest.json"

mkdir -p dist
OUT="$PWD/dist/RouteLines-$VERSION.zip"
rm -f "$OUT"
(cd "$STAGE" && zip -rq "$OUT" .)
echo "Wrote $OUT"
