#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=4 COMPlus_ReadyToRun=0
prep=/workspace/scratch/default-parse-verification-v3482
out=/workspace/scratch/default-parse-run-v3498
artifacts=/tmp/default-parse-build-v3482
runroot=/tmp/default-parse-coverage-v3498
bounded=/tmp/recovery-v1201-tools/bounded-process/bin/BoundedProcessV1199.dll
mkdir -p "$out" "$runroot/backup"
sha256sum src/RPF.PresentationFramework/DefaultValueConverter.cs tests/RPF.Presentation.Tests/BindingDefaultParsePrecedenceTests.cs > "$out/source-pre.sha256"
dotnet "$bounded" "$out/build" /workspace/toolchains/dotnet/dotnet build validation/BindingDefaultParsePrecedenceV3482/FocusedTests/FocusedTests.csproj -c Release --artifacts-path "$artifacts" --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false -p:ChecksumAlgorithm=SHA256
jq -e '.ExitCode == 0 and .TimedOut == false' "$out/build/receipt.json" > "$out/build-accepted.txt"
actors="$artifacts/bin/FocusedTests/release"
cp "$artifacts/bin/RPF.PresentationFramework/release_net10.0/PresentationFramework."{dll,pdb} "$actors/"
sha256sum "$actors/PresentationFramework.dll" "$actors/PresentationFramework.pdb" > "$out/actor-pre.sha256"
cp "$actors/PresentationFramework."{dll,pdb} "$runroot/backup/"
restore_actor() {
  cp "$runroot/backup/PresentationFramework."{dll,pdb} "$actors/"
  sha256sum -c "$out/actor-pre.sha256" > "$out/actor-restored-check.txt"
}
trap restore_actor EXIT
dotnet "$bounded" "$out/test-coverage" /tmp/recovery-v1201-runtime13/dotnet exec --fx-version 10.0.13 "$actors/FocusedTests.dll" --coverage --coverage-settings "$prep/coverage-settings.xml" --coverage-output "$runroot/coverage.cobertura.xml" --coverage-output-format cobertura --results-directory "$runroot/results"
jq -e '.ExitCode == 0 and .TimedOut == false' "$out/test-coverage/receipt.json" > "$out/test-coverage-accepted.txt"
dotnet "$bounded" "$out/gate" /workspace/toolchains/dotnet/dotnet /tmp/recovery-v1201-tools/coverage-source/bin/ChangedCodeCoverage.dll --report "$runroot/coverage.cobertura.xml" --manifest "$prep/scope.json" --source-root /workspace/ReactivePresentationFoundation --receipt "$out/changed-coverage.json"
jq -e '.ExitCode == 0 and .TimedOut == false' "$out/gate/receipt.json" > "$out/gate-accepted.txt"
sha256sum -c "$out/source-pre.sha256" > "$out/source-unchanged-check.txt"
