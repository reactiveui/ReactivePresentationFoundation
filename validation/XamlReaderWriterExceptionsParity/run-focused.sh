#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2 COMPlus_ReadyToRun=0
repo=/workspace/ReactivePresentationFoundation
actor=$(realpath "$1")
runroot=$(realpath -m "$2")
records=$(realpath -m "$3")
cd "$repo"
mkdir -p "$runroot/runner" "$runroot/canonical-caller" "$records"
sha256sum --check validation/XamlReaderWriterExceptionsParity/records/freeze.sha256 > "$records/prelaunch-freeze-check.txt"
caller="$runroot/canonical-caller"
for extension in dll pdb; do
 gzip -dc "validation/XamlReaderWriterExceptionsParity/records/frozen-caller/Oracle.$extension.gz" > "$caller/Oracle.$extension"
done
for project in Host Metadata Launcher; do
 /workspace/toolchains/dotnet/dotnet build "validation/XamlReaderWriterExceptionsParity/$project/$project.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$records/$project-build.log" 2>&1
done
/workspace/toolchains/dotnet/dotnet validation/XamlReaderWriterExceptionsParity/Host/bin/Release/net10.0/Host.dll "$repo/artifacts/reference-extension-oracle/System.Xaml.dll" "$caller/Oracle.dll" "$records/genuine-runtime-identity.json" > "$records/genuine-oracle.json"
cmp validation/XamlReaderWriterExceptionsParity/records/oracle-runtime-10.0.12.json "$records/genuine-oracle.json"
/workspace/toolchains/dotnet/dotnet build validation/XamlReaderWriterExceptionsParity/FocusedTests/FocusedTests.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir="$actor" -p:CanonicalCallerDir="$caller" > "$records/focused-build.log" 2>&1
cp -a validation/XamlReaderWriterExceptionsParity/FocusedTests/bin/Release/net10.0/. "$runroot/runner/"
cp -a "$actor/." "$runroot/runner/"
/workspace/toolchains/dotnet/dotnet validation/XamlReaderWriterExceptionsParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor" "$runroot/runner" "$caller" "$records/actual" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$runroot/results" > "$records/focused-test.log" 2>&1
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo" --report "$runroot/results/coverage.cobertura.xml" --file src/RPF.System.Xaml/XamlObjectReaderException.cs --file src/RPF.System.Xaml/XamlXmlWriterException.cs --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.log"
/workspace/toolchains/dotnet/dotnet validation/XamlReaderWriterExceptionsParity/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 /workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0 /workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll "$records/product-metadata.json" "$actor/System.Xaml.dll" > "$records/metadata.log"
jq -e -s 'map(.contractSha256)|unique|length==1' validation/XamlReaderWriterExceptionsParity/records/reference-metadata-10.0.13.json "$records/product-metadata.json" > "$records/metadata-comparison.log"
gzip -n -c "$runroot/results/coverage.cobertura.xml" > "$records/coverage.cobertura.xml.gz"
gzip -n -c "$records/focused-test.log" > "$records/run.log.gz"
sha256sum --check validation/XamlReaderWriterExceptionsParity/records/freeze.sha256 > "$records/postlaunch-freeze-check.txt"
