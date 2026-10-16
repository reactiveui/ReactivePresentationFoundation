#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
records_dir="$repo_root/validation/DispatcherLegacyInvoke/records"
# Product dependency assemblies must already be built; this slice deliberately does not rebuild project references.
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f net10.0 -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false --disable-build-servers -warnaserror | tee "$records_dir/product-build.log"
dotnet build validation/DispatcherLegacyInvoke/Metadata/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false --disable-build-servers -warnaserror | tee "$records_dir/metadata-build.log"
dotnet validation/DispatcherLegacyInvoke/Metadata/bin/Release/net11.0/Metadata.dll > "$records_dir/reference-metadata.txt"
dotnet build validation/DispatcherLegacyInvoke/DispatcherLegacyInvoke.csproj -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false --disable-build-servers -warnaserror | tee "$records_dir/test-build.log"
dotnet validation/DispatcherLegacyInvoke/bin/Release/net10.0/DispatcherLegacyInvoke.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$records_dir/coverage" > "$records_dir/test-run.log" 2>&1
dotnet build validation/ChangedCodeCoverage -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false --disable-build-servers -warnaserror
dotnet run --no-build -c Release --project validation/ChangedCodeCoverage -- --source-root "$repo_root" --report "$records_dir/coverage/coverage.cobertura.xml" --receipt "$records_dir/coverage-receipt.json" --manifest "$records_dir/changed-lines.json"
sha256sum src/RPF.WindowsBase/Dispatcher.LegacyInvoke.cs src/RPF.WindowsBase/Dispatcher.Invoke.cs src/RPF.WindowsBase/bin/Release/net10.0/RPF.WindowsBase.dll src/RPF.WindowsBase/bin/Release/net10.0/RPF.WindowsBase.pdb validation/DispatcherLegacyInvoke/LegacyInvokeTests.cs validation/DispatcherLegacyInvoke/bin/Release/net10.0/DispatcherLegacyInvoke.dll validation/DispatcherLegacyInvoke/bin/Release/net10.0/RPF.WindowsBase.dll > "$records_dir/inputs.sha256"
