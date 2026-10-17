#!/usr/bin/env bash
# ROOT EXECUTOR ONLY. Preparation does not build, execute, freeze observations, or accept parity.
set -euo pipefail
cohort_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repo_dir=$(cd -- "$cohort_dir/../.." && pwd)
capture_dir=${1:?Pass a fresh absolute capture directory.}
phase=${2:-Availability}
case "$capture_dir" in /*) ;; *) echo 'Capture directory must be absolute.' >&2; exit 64 ;; esac
if [[ "$phase" != Availability && "$phase" != Full ]]; then echo 'Phase must be Availability or Full.' >&2; exit 64; fi
if [[ -e "$capture_dir" ]]; then echo 'Preserve original evidence: choose a fresh capture directory.' >&2; exit 64; fi
mkdir -p "$capture_dir/closure/GenuineCaller" "$capture_dir/closure/CallerHost" "$capture_dir/closure/Decoder" "$capture_dir/closure/Guidance" "$capture_dir/closure/reference" "$capture_dir/frozen-caller" "$capture_dir/frozen-host" "$capture_dir/frozen-runtime"
cd -- "$repo_dir"
reference_dir="$repo_dir/validation/ApiBaselineV134/capture/references"
runtime_dir="$repo_dir/artifacts/resource-reference-exception/oracle"
cache_reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
actor_name=System.Windows.Input.Manipulations.dll
sources=("$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets" "$cohort_dir/README.md" "$cohort_dir/input-matrix.tsv" "$cohort_dir/capture-genuine.sh" "$cohort_dir/capture-full.sh" "$cohort_dir/PREPARED.sha256" "$cohort_dir/GenuineCaller/GenuineCaller.csproj" "$cohort_dir/GenuineCaller/Calls.cs" "$cohort_dir/CallerHost/CallerHost.csproj" "$cohort_dir/CallerHost/Program.cs" "$cohort_dir/Decoder/Decoder.csproj" "$cohort_dir/Decoder/Program.cs" "$cohort_dir/Guidance/"*)
sources+=("$repo_dir/validation/ManipulationProcessorScopeV439/Guidance/"* "$repo_dir/validation/ManipulationProcessorImplementationV453/Draft/"* "$repo_dir/validation/ManipulationSharedImplementationV451/ProductDraft/"*)
sha256sum "${sources[@]}" > "$capture_dir/source-doc-before.sha256"
find "$runtime_dir" -type f -print0 | sort -z | xargs -0 sha256sum > "$capture_dir/runtime-before.sha256"
sha256sum "$reference_dir/$actor_name" "$cache_reference_dir/$actor_name" "$cache_reference_dir/System.Windows.Input.Manipulations.xml" > "$capture_dir/references-before.sha256"
# Always retain before/after guards and an exhaustive final file manifest, even after a failed build or runtime invocation.
finish() {
    original_exit=$?
    trap - EXIT
    set +e
    guard_exit=0
    sha256sum "${sources[@]}" > "$capture_dir/source-doc-after.sha256"
    find "$runtime_dir" -type f -print0 | sort -z | xargs -0 sha256sum > "$capture_dir/runtime-after.sha256"
    sha256sum "$reference_dir/$actor_name" "$cache_reference_dir/$actor_name" "$cache_reference_dir/System.Windows.Input.Manipulations.xml" > "$capture_dir/references-after.sha256"
    for name in source-doc runtime references; do
        cmp "$capture_dir/$name-before.sha256" "$capture_dir/$name-after.sha256" > "$capture_dir/$name-before-after.diff.txt" 2>&1 || guard_exit=2
    done
    if [[ -f "$capture_dir/frozen-before.sha256" ]]; then sha256sum -c "$capture_dir/frozen-before.sha256" > "$capture_dir/frozen-after-check.txt" 2>&1 || guard_exit=2; fi
    if [[ -f "$capture_dir/pe-before.raw.json" ]]; then
        dotnet "$capture_dir/frozen-host/CallerHost.dll" Inspect "$capture_dir/frozen-runtime" "$reference_dir/$actor_name" "$capture_dir/frozen-caller/ManipulationsSequenceSupplementCallerV557.dll" "$capture_dir/frozen-host/CallerHost.dll" > "$capture_dir/pe-after.raw.json" 2> "$capture_dir/pe-after.stderr.txt" || guard_exit=2
        cmp "$capture_dir/pe-before.raw.json" "$capture_dir/pe-after.raw.json" > "$capture_dir/pe-before-after.diff.txt" 2>&1 || guard_exit=2
    fi
    printf '%s\n' "$original_exit" > "$capture_dir/capture-original.exit.txt"
    printf '%s\n' "$guard_exit" > "$capture_dir/guards.exit.txt"
    find "$capture_dir" -type f ! -name CAPTURE.sha256 -print0 | sort -z | xargs -0 sha256sum > "$capture_dir/CAPTURE.sha256"
    if [[ "$original_exit" -ne 0 ]]; then exit "$original_exit"; fi
    exit "$guard_exit"
}
trap finish EXIT
sha256sum -c "$cohort_dir/Guidance/input-identities.sha256" > "$capture_dir/input-identity-check.txt"
sha256sum -c "$cohort_dir/PREPARED.sha256" > "$capture_dir/prepared-identity-check.txt"
cmp "$reference_dir/$actor_name" "$cache_reference_dir/$actor_name"
unzip -p "$repo_dir/artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg" "runtimes/win-x64/lib/net10.0/$actor_name" > "$capture_dir/closure/runtime-manipulations-from-package.dll"
cmp "$capture_dir/closure/runtime-manipulations-from-package.dll" "$runtime_dir/$actor_name"
cp -p "$cohort_dir/Directory.Build.props" "$cohort_dir/Directory.Build.targets" "$cohort_dir/README.md" "$cohort_dir/input-matrix.tsv" "$cohort_dir/capture-genuine.sh" "$cohort_dir/capture-full.sh" "$cohort_dir/PREPARED.sha256" "$capture_dir/closure/"
cp -p "$cohort_dir/Guidance/"* "$capture_dir/closure/Guidance/"
mkdir -p "$capture_dir/closure/reused-v439-guidance" "$capture_dir/closure/review-v453-draft" "$capture_dir/closure/review-v451-shared"
cp -p "$repo_dir/validation/ManipulationProcessorScopeV439/Guidance/"* "$capture_dir/closure/reused-v439-guidance/"
cp -p "$repo_dir/validation/ManipulationProcessorImplementationV453/Draft/"* "$capture_dir/closure/review-v453-draft/"
cp -p "$repo_dir/validation/ManipulationSharedImplementationV451/ProductDraft/"* "$capture_dir/closure/review-v451-shared/"
cp -p "$cohort_dir/GenuineCaller/"*.cs "$cohort_dir/GenuineCaller/"*.csproj "$capture_dir/closure/GenuineCaller/"
cp -p "$cohort_dir/CallerHost/"*.cs "$cohort_dir/CallerHost/"*.csproj "$capture_dir/closure/CallerHost/"
cp -p "$cohort_dir/Decoder/"*.cs "$cohort_dir/Decoder/"*.csproj "$capture_dir/closure/Decoder/"
cp -p "$reference_dir/$actor_name" "$cache_reference_dir/System.Windows.Input.Manipulations.xml" "$capture_dir/closure/reference/"
cp -a "$runtime_dir/." "$capture_dir/frozen-runtime/"
mkdir -p "$capture_dir/closure/repository-build-inputs"
for build_input in global.json Directory.Build.props Directory.Build.targets Directory.Packages.props NuGet.Config nuget.config; do
    if [[ -f "$repo_dir/$build_input" ]]; then cp -p "$repo_dir/$build_input" "$capture_dir/closure/repository-build-inputs/"; fi
done
dotnet --info > "$capture_dir/dotnet-info.txt" 2> "$capture_dir/dotnet-info.stderr.txt"
dotnet build "$cohort_dir/GenuineCaller/GenuineCaller.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/caller-build.stdout.txt" 2> "$capture_dir/caller-build.stderr.txt"
dotnet build "$cohort_dir/CallerHost/CallerHost.csproj" -c Release -p:TargetFramework=net10.0 > "$capture_dir/host-build.stdout.txt" 2> "$capture_dir/host-build.stderr.txt"
cp -p "$cohort_dir/GenuineCaller/bin/Release/net10.0/ManipulationsSequenceSupplementCallerV557.dll" "$cohort_dir/GenuineCaller/bin/Release/net10.0/ManipulationsSequenceSupplementCallerV557.pdb" "$cohort_dir/GenuineCaller/bin/Release/net10.0/ManipulationsSequenceSupplementCallerV557.deps.json" "$capture_dir/frozen-caller/"
cp -p "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.dll" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.pdb" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.deps.json" "$cohort_dir/CallerHost/bin/Release/net10.0/CallerHost.runtimeconfig.json" "$capture_dir/frozen-host/"
cp -p "$cohort_dir/GenuineCaller/obj/project.assets.json" "$capture_dir/closure/GenuineCaller/project.assets.json"
cp -p "$cohort_dir/CallerHost/obj/project.assets.json" "$capture_dir/closure/CallerHost/project.assets.json"
host_path="$capture_dir/frozen-host/CallerHost.dll"
caller_path="$capture_dir/frozen-caller/ManipulationsSequenceSupplementCallerV557.dll"
find "$capture_dir/frozen-caller" "$capture_dir/frozen-host" "$capture_dir/frozen-runtime" -type f -print0 | sort -z | xargs -0 sha256sum > "$capture_dir/frozen-before.sha256"
dotnet "$host_path" CapturePdbDocuments "$capture_dir/frozen-caller/ManipulationsSequenceSupplementCallerV557.pdb" "$capture_dir/closure/pdb-documents/caller" > "$capture_dir/caller-pdb-documents.json" 2> "$capture_dir/caller-pdb-documents.stderr.txt"
dotnet "$host_path" CapturePdbDocuments "$capture_dir/frozen-host/CallerHost.pdb" "$capture_dir/closure/pdb-documents/host" > "$capture_dir/host-pdb-documents.json" 2> "$capture_dir/host-pdb-documents.stderr.txt"
dotnet "$host_path" Inspect "$capture_dir/frozen-runtime" "$reference_dir/$actor_name" "$caller_path" "$host_path" > "$capture_dir/pe-before.raw.json" 2> "$capture_dir/pe-before.stderr.txt"
set +e
dotnet "$host_path" "$capture_dir/frozen-runtime/$actor_name" "$caller_path" Availability genuine > "$capture_dir/availability.raw.json" 2> "$capture_dir/availability.stderr.txt"
availability_exit=$?
printf '%s\n' "$availability_exit" > "$capture_dir/availability.exit.txt"
set -e
if [[ "$availability_exit" -ne 0 ]]; then echo 'HOLD: genuine availability failed; full matrix is blocked. Preserve original diagnostics.' >&2; exit 2; fi
if [[ "$phase" == Full ]]; then
    # Use precisely the same frozen caller, host and runtime, after successful availability.
    set +e
    dotnet "$host_path" "$capture_dir/frozen-runtime/$actor_name" "$caller_path" Run genuine > "$capture_dir/genuine-full.raw.json" 2> "$capture_dir/genuine-full.stderr.txt"
    full_exit=$?
    printf '%s\n' "$full_exit" > "$capture_dir/genuine-full.exit.txt"
    set -e
    if [[ "$full_exit" -ne 0 ]]; then echo 'HOLD: full genuine capture failed.' >&2; exit 2; fi
fi
echo "Genuine $phase capture retained for root review; no parity acceptance is inferred."
