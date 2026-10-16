#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
export PATH=/workspace/toolchains/dotnet:$PATH
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
actor_directory="${1:?Supply the root-built actor directory}"
record_directory=/workspace/ReactivePresentationFoundation/validation/FontWeightValueParity/records
sha256sum -c "$record_directory/sources-frozen.sha256"
sha256sum -c "$record_directory/genuine-caller-frozen.sha256"
sha256sum "$actor_directory/PresentationCore.dll" "$actor_directory/PresentationCore.pdb" > "$record_directory/actual-actor-before.sha256"
dotnet run --project validation/FontWeightValueParity/Metadata -c Release --no-build -- /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll "$actor_directory/PresentationCore.dll" > "$record_directory/actual-metadata-comparison.json"
dotnet run --project validation/FontWeightValueParity/Compare -c Release --no-build -- metadata "$record_directory/actual-metadata-comparison.json" > "$record_directory/actual-metadata-equality.json"
dotnet run --project validation/FontWeightValueParity/CallerHost -c Release --no-build -- validation/FontWeightValueParity/GenuineCaller/bin/Release/net10.0/FontWeightValueParity.GenuineCaller.dll "$actor_directory/PresentationCore.dll" > "$record_directory/actual-genuine-caller.json"
dotnet run --project validation/FontWeightValueParity/Compare -c Release --no-build -- rows "$record_directory/source-genuine-caller.json" "$record_directory/actual-genuine-caller.json" > "$record_directory/actual-genuine-caller-equality.json"
dotnet build validation/FontWeightValueParity/FocusedTests -c Release -p:CandidateDir="$actor_directory" > "$record_directory/guarded-focused-build.log" 2>&1
dotnet run --project validation/FontWeightValueParity/Evidence -c Release -- "$actor_directory" validation/FontWeightValueParity/GenuineCaller/bin/Release/net10.0/FontWeightValueParity.GenuineCaller.dll validation/FontWeightValueParity/FocusedTests/bin/Release/net10.0/FocusedTests.dll "$record_directory" > "$record_directory/guarded-launch.log" 2>&1
dotnet run --project validation/ChangedCodeCoverage -c Release --no-build -- --report "$record_directory/actual-focused/coverage.cobertura.xml" --receipt "$record_directory/actual-focused/coverage-receipt.json" --source-root /workspace/ReactivePresentationFoundation --file src/RPF.PresentationCore/FontWeight.cs --file src/RPF.PresentationCore/FontWeights.cs > "$record_directory/actual-focused/coverage-gate.log"
sha256sum -c "$record_directory/sources-frozen.sha256" > "$record_directory/sources-after-check.txt"
sha256sum -c "$record_directory/genuine-caller-frozen.sha256" > "$record_directory/genuine-caller-after-check.txt"
sha256sum -c "$record_directory/actual-actor-before.sha256" > "$record_directory/actual-actor-after-check.txt"
gzip -c "$record_directory/actual-focused.log" > "$record_directory/actual-focused.log.gz"
gzip -c "$record_directory/actual-focused/coverage.cobertura.xml" > "$record_directory/actual-focused/coverage.cobertura.xml.gz"
rm -f "$record_directory/actual-focused/FocusedTests-linux-net10.0-report.html"
cat "$record_directory/actual-metadata-equality.json" "$record_directory/actual-genuine-caller-equality.json" "$record_directory/actual-focused/coverage-gate.log"
