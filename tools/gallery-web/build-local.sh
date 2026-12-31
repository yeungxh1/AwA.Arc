#!/usr/bin/env bash
# Build a local NetWasm gallery using an adjacent AwAUI checkout. Nothing is pushed.
set -euo pipefail
if (( $# == 0 )); then
    echo 'Usage: bash tools/gallery-web/build-local.sh <new directory> [Core Ai Blocks Editor Markdown Studio Office]' >&2
    exit 2
fi
here=$(cd "$(dirname "$0")" && pwd)
arc=$(cd "$here/../.." && pwd)
ui=$(cd "${AWAUI_ROOT:-$arc/../AwAUI}" && pwd)
out=$1
shift
if (( $# == 0 )); then set -- Core Ai Blocks Editor Markdown Studio Office; fi
for bundle in "$@"; do
    case "$bundle" in
        Core|Ai|Blocks|Editor|Markdown|Studio|Office) ;;
        *) echo "Unknown bundle $bundle" >&2; exit 2 ;;
    esac
done
# Never mix output or package caches from two separate builds.
mkdir -p "$(dirname "$out")"
mkdir "$out"
out=$(cd "$out" && pwd)
mkdir "$out/feed"
export DOTNET_PROCESSOR_COUNT=${DOTNET_PROCESSOR_COUNT:-4}
export BINARYEN_CORES=${BINARYEN_CORES:-4}
args=(-c Release --disable-build-servers --nologo -m:"$DOTNET_PROCESSOR_COUNT")

cd "$ui"
base=$(dotnet msbuild src/AwAUI.UI -nologo -getProperty:Version)
if [[ ! $base =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
    echo "Expected an AwAUI checkout with a published x.y.z base version, got $base" >&2
    exit 1
fi
# The local version must satisfy dependencies on the stable base version.
version="${base%.*}.$((${base##*.} + 1))-local.gallery.$(date -u +%Y%m%d%H%M%S).$$"
# UI uses internal CSS selectors and the matching diagnostics protocol.
# Ship these dependencies from the same checkout, even between NuGet releases.
for part in Css Diagnostics Render UI; do
    dotnet pack "src/AwAUI.$part" "${args[@]}" -o "$out/feed" \
        -p:CustomAfterDirectoryBuildProps="$here/LocalPackage.props" \
        -p:GalleryLocalVersion="$version"
    test -s "$out/feed/AwAUI.$part.$version.nupkg"
done

cd "$arc"
for bundle in "$@"; do
    dotnet publish samples/AwA.Arc.Gallery.NetWasm "${args[@]}" \
        -p:ArcGalleryBundle="$bundle" -p:NetWasmPublishTarget=browser \
        -p:AwAUIRoot="$ui/" -p:DirectoryPackagesPropsPath="$here/LocalGallery.props" \
        -p:GalleryBaseVersion="$base" -p:GalleryLocalVersion="$version" \
        -p:RestoreAdditionalProjectSources="$out/feed" -o "$out/out/$bundle"
done
node "$here/stage.mjs" "$out/out" "$out/site" --brotli
