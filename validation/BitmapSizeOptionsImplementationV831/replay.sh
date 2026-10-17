#!/usr/bin/env bash
# Run by the root agent only, after root builds the product and these tools.
# Inputs are actual binaries. The V552 caller and host remain unchanged.
set -euo pipefail
repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo"
product=$(realpath "$1")
caller=$(realpath "$2")
host=$(realpath "$3")
golden=$(realpath "$4")
records=$(realpath -m "$5")
desktop_ref=$(realpath "$6")
core_ref=$(realpath "$7")
comparison_mode=${8:-strict}
[[ "$comparison_mode" == strict || "$comparison_mode" == --platform-corelib-crlf ]] || exit 2
dotnet_cmd=${DOTNET_CMD:-/workspace/toolchains/dotnet/dotnet}
coverage_dotnet=${COVERAGE_GATE_DOTNET_CMD:-/workspace/toolchains/dotnet/dotnet}
export DOTNET_ROOT="$(dirname "$dotnet_cmd")"
export DOTNET_HOST_PATH="$dotnet_cmd"
source_root=$(realpath "${PRODUCT_SOURCE_ROOT:-$repo}")
base="$repo/validation/BitmapSizeOptionsImplementationV831"
mkdir -p "$records"
sha256sum "$product/PresentationCore.dll" "$product/PresentationCore.pdb" "$caller" "$host" > "$records/before.sha256"
"$dotnet_cmd" "$base/Metadata/bin/Release/net10.0/Metadata.dll" "$product/PresentationCore.dll" "$repo/validation/NextApiLeafScopeV549/canonical-0.json" "$desktop_ref" "$core_ref" > "$records/metadata.json"
"$dotnet_cmd" "$base/Metadata/bin/Release/net10.0/Metadata.dll" capture "$desktop_ref/PresentationCore.dll" > "$records/full-reference-metadata.json"
"$dotnet_cmd" "$base/Metadata/bin/Release/net10.0/Metadata.dll" capture "$product/PresentationCore.dll" > "$records/full-product-metadata.json"
"$dotnet_cmd" "$base/Metadata/bin/Release/net10.0/Metadata.dll" compare "$records/full-reference-metadata.json" "$records/full-product-metadata.json" > "$records/full-metadata-comparison.json"
"$dotnet_cmd" "$host" "$product/PresentationCore.dll" "$caller" Availability product > "$records/availability.host.json"
"$dotnet_cmd" "$host" "$product/PresentationCore.dll" "$caller" Run product > "$records/run.host.json"
"$dotnet_cmd" "$base/Comparator/bin/Release/net10.0/Comparator.dll" controls "$golden/run.raw.json" > "$records/comparator-controls.log"
focused="$records/focused-runner"
mkdir -p "$focused"
cp -a "$base/FocusedTests/bin/Release/net10.0/." "$focused/"
cp -a "$product/." "$focused/"
cmp "$product/PresentationCore.dll" "$focused/PresentationCore.dll"
cmp "$product/PresentationCore.pdb" "$focused/PresentationCore.pdb"
COMPlus_ReadyToRun=0 "$dotnet_cmd" "$focused/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$records/coverage" > "$records/focused.log" 2>&1
source_file=src/RPF.PresentationCore/Media/Imaging/BitmapSizeOptions.cs
cmp "$source_root/$source_file" "$repo/$source_file"
line_count=$(wc -l < "$source_file")
printf '{"files":[{"path":"%s","ranges":[{"start":1,"end":%s}]}]}\n' "$source_file" "$line_count" > "$records/changed-lines.json"
coverage_gate="$repo/validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll"
"$coverage_dotnet" "$coverage_gate" --source-root "$source_root" --report "$records/coverage/coverage.cobertura.xml" --manifest "$records/changed-lines.json" --receipt "$records/changed-coverage.json" > "$records/changed-coverage.log"
"$coverage_dotnet" "$coverage_gate" --source-root "$source_root" --report "$records/coverage/coverage.cobertura.xml" --file "$source_file" --receipt "$records/whole-file-coverage.json" > "$records/whole-file-coverage.log"
sha256sum --check "$records/before.sha256" > "$records/after.log"
"$dotnet_cmd" "$base/Comparator/bin/Release/net10.0/Comparator.dll" "$golden/availability.raw.json" "$records/availability.host.json" host > "$records/availability-comparison.log"
set +e
"$dotnet_cmd" "$base/Comparator/bin/Release/net10.0/Comparator.dll" "$golden/run.raw.json" "$records/run.host.json" host > "$records/run-comparison.log" 2>&1
strict_status=$?
set -e
printf '%s\n' "$strict_status" > "$records/run-strict.exit"
if [[ "$comparison_mode" == --platform-corelib-crlf ]]; then
    "$dotnet_cmd" "$base/Comparator/bin/Release/net10.0/Comparator.dll" "$golden/run.raw.json" "$records/run.host.json" host --platform-corelib-crlf > "$records/run-platform-comparison.log"
else
    exit "$strict_status"
fi
