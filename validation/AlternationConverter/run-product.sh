#!/usr/bin/env bash
set -euo pipefail
repo_dir=$(cd "$(dirname "$0")/../.." && pwd)
actor_dir=$(cd "$1" && pwd)
evidence_dir=$2
mkdir -p "$evidence_dir"
evidence_dir=$(cd "$evidence_dir" && pwd)
cd "$repo_dir"
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
caller_path="$repo_dir/validation/AlternationConverter/Caller/bin/Release/net10.0/Caller.dll"
probe_path="$repo_dir/validation/AlternationConverter/Probe/bin/Release/net10.0/Probe.dll"
host_path="$repo_dir/validation/AlternationConverter/Host/bin/Release/net10.0/Host.dll"
sha256sum "$actor_dir"/*.dll "$actor_dir"/*.pdb "$caller_path" "$probe_path" "$host_path" | jq -Rn '[inputs | capture("^(?<hash>[^ ]+)  (?<path>.+)$")] | map({key:.path,value:.hash}) | from_entries' > "$evidence_dir/prelaunch.json"
COMPlus_ReadyToRun=0 dotnet "$probe_path" "$actor_dir/PresentationFramework.dll" "$evidence_dir/product-probe.json" "$evidence_dir/prelaunch.json"
COMPlus_ReadyToRun=0 dotnet "$host_path" "$actor_dir" "$caller_path" "$evidence_dir/prelaunch.json" > "$evidence_dir/product-caller.json"
jq '.rows' validation/AlternationConverter/records/oracle.json > "$evidence_dir/oracle-rows.json"
jq '.rows' "$evidence_dir/product-probe.json" > "$evidence_dir/product-rows.json"
diff -u "$evidence_dir/oracle-rows.json" "$evidence_dir/product-rows.json" > "$evidence_dir/probe.diff"
dotnet validation/AlternationConverter/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 /workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll "$evidence_dir/product-metadata.json" "$actor_dir/PresentationFramework.dll"
diff -u validation/AlternationConverter/records/canonical-metadata.json "$evidence_dir/product-metadata.json" > "$evidence_dir/metadata.diff"
dotnet build validation/AlternationConverter/FocusedTests -c Release --nologo -p:ActorDirectory="$actor_dir" -p:RunAnalyzers=false -p:GenerateDocumentationFile=false > "$evidence_dir/focused-build.log"
focused_dir="$repo_dir/validation/AlternationConverter/FocusedTests/bin/Release/net10.0"
cmp "$actor_dir/PresentationFramework.dll" "$focused_dir/PresentationFramework.dll"
cmp "$actor_dir/PresentationFramework.pdb" "$focused_dir/PresentationFramework.pdb"
sha256sum "$actor_dir/PresentationFramework.dll" "$actor_dir/PresentationFramework.pdb" "$focused_dir/PresentationFramework.dll" "$focused_dir/PresentationFramework.pdb" > "$evidence_dir/collector-before.sha256"
sha256sum "$focused_dir"/*.dll "$focused_dir"/*.pdb > "$evidence_dir/focused-before.sha256"
dotnet "$focused_dir/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/focused-coverage.log"
sha256sum --check "$evidence_dir/focused-before.sha256" > "$evidence_dir/collector-restoration.log"
sha256sum --check "$evidence_dir/collector-before.sha256" >> "$evidence_dir/collector-restoration.log"
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo_dir" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage-receipt.json" --file src/RPF.PresentationFramework/AlternationConverter.cs > "$evidence_dir/coverage-gate.log"
dotnet "$focused_dir/FocusedTests.dll" > "$evidence_dir/focused-plain.log"
COMPlus_ReadyToRun=0 dotnet "$host_path" "$actor_dir" "$caller_path" "$evidence_dir/prelaunch.json" > "$evidence_dir/product-caller-after.json"
