#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=2 COMPlus_ReadyToRun=0
bounded=/tmp/recovery-v1201-tools/bounded-process/bin/BoundedProcessV1199.dll
runtime=/tmp/recovery-v1201-runtime13/dotnet
fixture=/tmp/ready-delegate-fixture-build-v3526/bin
root=/tmp/ready-delegate-negative-results-v3530
mkdir "$root"
printf 'case\texit\ttimedOut\n' > "$root/results.tsv"
for control in manifest-sha file-sha mvid identity extra-file extra-directory wrong-member unused-support; do
  attempt="$root/$control"
  args=(/tmp/ready-delegate-binding-v3528/root-inputs.json "$control" "$attempt")
  if test "$control" = unused-support; then args+=("$fixture/NegativeControl/release/NegativeControl.dll"); fi
  "$runtime" exec --fx-version 10.0.13 "$fixture/NegativeControl/release/NegativeControl.dll" "${args[@]}" > "$root/$control-manifest.sha256"
  read -r control_sha < "$root/$control-manifest.sha256"
  dotnet "$bounded" "/workspace/scratch/ready-delegate-negative-v3530-$control" "$runtime" exec --fx-version 10.0.13 "$fixture/Host/release/ReadyDelegateCandidateHost.dll" "$attempt/root-inputs.json" "$control_sha" "$attempt/evidence" || true
  jq -e '.ExitCode == 2 and .TimedOut == false' "/workspace/scratch/ready-delegate-negative-v3530-$control/receipt.json" > "$root/$control-expected-exit.txt"
  printf '%s\t2\tfalse\n' "$control" >> "$root/results.tsv"
done
cat "$root/results.tsv"
