#!/usr/bin/env bash
# Prepared for the root executor; preparation itself does not run this script.
set -euo pipefail
cohort_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repo_dir=$(cd -- "$cohort_dir/../.." && pwd)
capture_dir=${1:?Pass a fresh absolute capture-directory path.}
case "$capture_dir" in /*) ;; *) echo 'Capture directory must be absolute.' >&2; exit 64 ;; esac
if [[ -e "$capture_dir" ]]; then
    echo 'Capture directory already exists; preserve earlier evidence by choosing a fresh path.' >&2
    exit 64
fi
mkdir -p "$capture_dir/closure/GenuineCaller" "$capture_dir/closure/CallerHost" "$capture_dir/closure/Guidance" "$capture_dir/closure/reference" "$capture_dir/frozen-caller" "$capture_dir/frozen-host"
cd -- "$repo_dir"
reference_dir="$repo_dir/validation/ApiBaselineV134/capture/references"
runtime_dir="$repo_dir/artifacts/resource-reference-exception/oracle"
cache_reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
sha256sum -c "$cohort_dir/Guidance/input-identities.sha256" > "$capture_dir/input-identity-check.txt"
sha256sum -c "$cohort_dir/PREPARED.sha256" > "$capture_dir/prepared-identity-check.txt"
cmp "$reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.dll"
unzip -p "$repo_dir/artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg" runtimes/win-x64/lib/net10.0/System.Windows.Controls.Ribbon.dll > "$capture_dir/closure/runtime-ribbon-from-package.dll"
cmp "$capture_dir/closure/runtime-ribbon-from-package.dll" "$runtime_dir/System.Windows.Controls.Ribbon.dll"
sources=(
    "$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets" "$cohort_dir/README.md"
    "$cohort_dir/capture-genuine.sh" "$cohort_dir/PREPARED.sha256"
    "$cohort_dir/GenuineCaller/GenuineCaller.csproj" "$cohort_dir/GenuineCaller/Calls.cs"
    "$cohort_dir/CallerHost/CallerHost.csproj" "$cohort_dir/CallerHost/Program.cs"
    "$cohort_dir/Guidance/"*
)
sha256sum "${sources[@]}" > "$capture_dir/source-doc-before.sha256"
sha256sum "$runtime_dir/"*.dll > "$capture_dir/runtime-before.sha256"
sha256sum "$reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.xml" > "$capture_dir/references-before.sha256"
cp -p "$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets" "$cohort_dir/README.md" "$cohort_dir/capture-genuine.sh" "$cohort_dir/PREPARED.sha256" "$capture_dir/closure/"
cp -p "$cohort_dir/Guidance/"* "$capture_dir/closure/Guidance/"
cp -p "$cohort_dir/GenuineCaller/"*.cs "$cohort_dir/GenuineCaller/"*.csproj "$capture_dir/closure/GenuineCaller/"
cp -p "$cohort_dir/CallerHost/"*.cs "$cohort_dir/CallerHost/"*.csproj "$capture_dir/closure/CallerHost/"
cp -p "$reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.xml" "$capture_dir/closure/reference/"
# Root must inspect the retained build diagnostics before accepting a frozen caller.
dotnet build "$cohort_dir/GenuineCaller/GenuineCaller.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/caller-build.stdout.txt" 2> "$capture_dir/caller-build.stderr.txt"
dotnet build "$cohort_dir/CallerHost/CallerHost.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/host-build.stdout.txt" 2> "$capture_dir/host-build.stderr.txt"
cp -p "$cohort_dir/GenuineCaller/bin/Release/net10.0/RibbonControlLengthReferenceCaller.dll" "$cohort_dir/GenuineCaller/bin/Release/net10.0/RibbonControlLengthReferenceCaller.pdb" "$capture_dir/frozen-caller/"
cp -p "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.dll" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.pdb" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.deps.json" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.runtimeconfig.json" "$capture_dir/frozen-host/"
host_path="$capture_dir/frozen-host/CallerHost.dll"
caller_path="$capture_dir/frozen-caller/RibbonControlLengthReferenceCaller.dll"
sha256sum "$capture_dir/frozen-caller/"* "$capture_dir/frozen-host/"* > "$capture_dir/frozen-before.sha256"
dotnet "$host_path" Inspect "$runtime_dir" "$reference_dir/System.Windows.Controls.Ribbon.dll" "$caller_path" "$host_path" > "$capture_dir/pe-before.raw.json" 2> "$capture_dir/pe-before.stderr.txt"
set +e
dotnet "$host_path" "$runtime_dir/System.Windows.Controls.Ribbon.dll" "$caller_path" Availability genuine > "$capture_dir/availability.raw.json" 2> "$capture_dir/availability.stderr.txt"
availability_exit=$?
printf '%s\n' "$availability_exit" > "$capture_dir/availability.exit.txt"
# Always attempt the complete matrix, including when genuine availability is blocked.
dotnet "$host_path" "$runtime_dir/System.Windows.Controls.Ribbon.dll" "$caller_path" Run genuine > "$capture_dir/genuine-full.raw.json" 2> "$capture_dir/genuine-full.stderr.txt"
full_exit=$?
printf '%s\n' "$full_exit" > "$capture_dir/genuine-full.exit.txt"
set -e
dotnet "$host_path" Inspect "$runtime_dir" "$reference_dir/System.Windows.Controls.Ribbon.dll" "$caller_path" "$host_path" > "$capture_dir/pe-after.raw.json" 2> "$capture_dir/pe-after.stderr.txt"
cmp "$capture_dir/pe-before.raw.json" "$capture_dir/pe-after.raw.json" > "$capture_dir/pe-before-after.diff.txt"
sha256sum "${sources[@]}" > "$capture_dir/source-doc-after.sha256"
sha256sum "$runtime_dir/"*.dll > "$capture_dir/runtime-after.sha256"
sha256sum "$reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.dll" "$cache_reference_dir/System.Windows.Controls.Ribbon.xml" > "$capture_dir/references-after.sha256"
sha256sum "$capture_dir/frozen-caller/"* "$capture_dir/frozen-host/"* > "$capture_dir/frozen-after.sha256"
cmp "$capture_dir/source-doc-before.sha256" "$capture_dir/source-doc-after.sha256"
cmp "$capture_dir/runtime-before.sha256" "$capture_dir/runtime-after.sha256"
cmp "$capture_dir/references-before.sha256" "$capture_dir/references-after.sha256"
cmp "$capture_dir/frozen-before.sha256" "$capture_dir/frozen-after.sha256"
sha256sum -c "$cohort_dir/Guidance/input-identities.sha256" > "$capture_dir/input-identity-after-check.txt"
if [[ "$availability_exit" -ne 0 || "$full_exit" -ne 0 ]]; then
    echo 'HOLD: genuine availability or the full capture failed; inspect the original nested diagnostics.' >&2
    exit 2
fi
echo 'Genuine availability and capture completed. Root review is still required; no parity acceptance is inferred.'
