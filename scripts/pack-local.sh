#!/usr/bin/env bash
# Builds X.Y.Z-dev.N packages of InnoAndLogic.Scoring.* into a consumer's package folder, before a tag exists (LLD 12).
#   scripts/pack-local.sh <folder> <N>
# Example: scripts/pack-local.sh ~/dev/tsx-aggregator/src/packages 3
set -euo pipefail

if [ "$#" -ne 2 ]; then
    echo "usage: $0 <folder> <N>" >&2
    exit 2
fi
folder="$1"
build_number="$2"
if ! [[ "$build_number" =~ ^[0-9]+$ ]]; then
    echo "N must be a whole number, not '$build_number'" >&2
    exit 2
fi
if [ ! -d "$folder" ]; then
    echo "no such folder: $folder" >&2
    exit 2
fi

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dotnet pack "$repo_root/InnoAndLogic.Scoring.sln" -c Release -o "$folder" --version-suffix "dev.$build_number"

echo "Packed into $folder:"
ls -1 "$folder" | grep -E "^InnoAndLogic\.Scoring\..*-dev\.$build_number\.s?nupkg$"
echo "Next: in the consumer, set the InnoAndLogic.Scoring.* versions to the -dev.$build_number version and run dotnet restore."
echo "Note: NuGet caches a restored version, so a repack after a change needs a new N (or run: dotnet nuget locals global-packages --clear)."
