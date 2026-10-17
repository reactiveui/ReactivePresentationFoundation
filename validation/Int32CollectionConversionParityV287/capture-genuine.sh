#!/usr/bin/env bash
# Preparation artifact: only the root executor may run this capture.
set -euo pipefail
cohort_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repo_dir=$(cd -- "$cohort_dir/../.." && pwd)
capture_dir=${1:?Pass a fresh absolute capture-directory path.}
case "$capture_dir" in /*) ;; *) echo 'Capture directory must be absolute.' >&2; exit 64 ;; esac
if [[ -e "$capture_dir" ]]; then
    echo 'Capture directory already exists; use a fresh path to preserve earlier evidence.' >&2
    exit 64
fi
mkdir -p "$capture_dir/closure/GenuineCaller" "$capture_dir/closure/CallerHost" "$capture_dir/closure/reference" "$capture_dir/frozen-caller" "$capture_dir/frozen-host"
cd -- "$repo_dir"
sha256sum -c "$cohort_dir/Guidance/input-identities.sha256" > "$capture_dir/input-identity-check.txt"
reference_dir="$repo_dir/validation/ApiBaselineV134/capture/references"
runtime_dir="$repo_dir/artifacts/resource-reference-exception/oracle"
sources=(
    "$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets"
    "$cohort_dir/GenuineCaller/GenuineCaller.csproj" "$cohort_dir/GenuineCaller/Calls.cs"
    "$cohort_dir/CallerHost/CallerHost.csproj" "$cohort_dir/CallerHost/Program.cs"
)
sha256sum "${sources[@]}" > "$capture_dir/sources-before.sha256"
sha256sum "$runtime_dir"/*.dll > "$capture_dir/runtime-before.sha256"
sha256sum "$reference_dir/PresentationCore.dll" "$reference_dir/WindowsBase.dll" "$reference_dir/System.Xaml.dll" > "$capture_dir/references-before.sha256"
cp -p "$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets" "$capture_dir/closure/"
cp -p "$cohort_dir/GenuineCaller/GenuineCaller.csproj" "$cohort_dir/GenuineCaller/Calls.cs" "$capture_dir/closure/GenuineCaller/"
cp -p "$cohort_dir/CallerHost/CallerHost.csproj" "$cohort_dir/CallerHost/Program.cs" "$capture_dir/closure/CallerHost/"
cp -p "$reference_dir/PresentationCore.dll" "$reference_dir/WindowsBase.dll" "$reference_dir/System.Xaml.dll" "$capture_dir/closure/reference/"
# Relocated closure builds can select the retained reference directory through OfficialReferenceDirectory.
dotnet build "$cohort_dir/GenuineCaller/GenuineCaller.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/caller-build.stdout.txt" 2> "$capture_dir/caller-build.stderr.txt"
dotnet build "$cohort_dir/CallerHost/CallerHost.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/host-build.stdout.txt" 2> "$capture_dir/host-build.stderr.txt"
cp -p "$cohort_dir/GenuineCaller/bin/Release/net10.0/Int32CollectionConversionReferenceCaller.dll" "$capture_dir/frozen-caller/"
cp -p "$cohort_dir/GenuineCaller/bin/Release/net10.0/Int32CollectionConversionReferenceCaller.pdb" "$capture_dir/frozen-caller/"
sha256sum "$capture_dir/frozen-caller/"* > "$capture_dir/frozen-caller-before.sha256"
cp -p "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.dll" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.pdb" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.deps.json" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.runtimeconfig.json" "$capture_dir/frozen-host/"
sha256sum "$capture_dir/frozen-host/"* > "$capture_dir/frozen-host-before.sha256"
host_path="$capture_dir/frozen-host/CallerHost.dll"
caller_path="$capture_dir/frozen-caller/Int32CollectionConversionReferenceCaller.dll"
set +e
dotnet "$host_path" "$runtime_dir/PresentationCore.dll" "$caller_path" Availability genuine > "$capture_dir/availability.raw.json" 2> "$capture_dir/availability.stderr.txt"
availability_exit=$?
printf '%s\n' "$availability_exit" > "$capture_dir/availability.exit.txt"
# Always retain the complete matrix, including an availability-blocked genuine attempt.
dotnet "$host_path" "$runtime_dir/PresentationCore.dll" "$caller_path" Run genuine > "$capture_dir/genuine-full.raw.json" 2> "$capture_dir/genuine-full.stderr.txt"
full_exit=$?
printf '%s\n' "$full_exit" > "$capture_dir/genuine-full.exit.txt"
set -e
sha256sum -c "$capture_dir/sources-before.sha256" > "$capture_dir/sources-after-check.txt"
sha256sum -c "$capture_dir/runtime-before.sha256" > "$capture_dir/runtime-after-check.txt"
sha256sum -c "$capture_dir/references-before.sha256" > "$capture_dir/references-after-check.txt"
sha256sum -c "$capture_dir/frozen-caller-before.sha256" > "$capture_dir/frozen-caller-after-check.txt"
sha256sum -c "$capture_dir/frozen-host-before.sha256" > "$capture_dir/frozen-host-after-check.txt"
if [[ "$availability_exit" -ne 0 || "$full_exit" -ne 0 ]]; then
    echo 'Genuine availability was not established or capture failed; inspect retained original diagnostics.' >&2
    exit 2
fi
