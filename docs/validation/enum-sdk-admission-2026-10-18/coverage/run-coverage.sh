#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=4 COMPlus_ReadyToRun=0
evidence=/workspace/scratch/four-owner-admission-coverage-v3393
runroot=/tmp/four-owner-admission-coverage-v3393
mkdir -p "$evidence" "$runroot/backup"
cp /workspace/scratch/four-owner-admission-coverage-v3380/coverage-settings.xml "$evidence/coverage-settings.xml"
cp /workspace/scratch/four-owner-admission-coverage-v3380/actor-paths.txt "$evidence/actor-paths.txt"
cp .artifacts/uia-binding-v3206/bin/RPF.Wpf.Compatibility/release_net10.0/RPF.Wpf.Compatibility.{dll,pdb} /tmp/four-owner-focused-v3363/bin/Focused/release/
while IFS= read -r actor; do cp --parents "$actor" "$runroot/backup"; done < "$evidence/actor-paths.txt"
xargs -d '\n' sha256sum < "$evidence/actor-paths.txt" > "$evidence/actor-pre.sha256"
restore_actors() {
  while IFS= read -r actor; do cp "$runroot/backup$actor" "$actor"; done < "$evidence/actor-paths.txt"
  sha256sum -c "$evidence/actor-pre.sha256"
}
trap restore_actors EXIT
export NEXT_ENUM_INPUTS=/workspace/scratch/four-owner-admission-run-v3370/inputs.json NEXT_ENUM_OBSERVATIONS="$evidence/observations"
dotnet /tmp/recovery-v1201-tools/bounded-process/bin/BoundedProcessV1199.dll "$evidence/run" /workspace/toolchains/dotnet/dotnet exec --fx-version 10.0.13 /tmp/four-owner-focused-v3363/bin/Focused/release/NextEnumOwnerAdmissionV3346.dll --coverage --coverage-settings "$evidence/coverage-settings.xml" --coverage-output "$runroot/coverage.cobertura.xml" --coverage-output-format cobertura --results-directory "$runroot/results"
