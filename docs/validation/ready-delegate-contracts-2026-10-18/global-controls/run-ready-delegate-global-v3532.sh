#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=2 COMPlus_ReadyToRun=0
root=/tmp/ready-delegate-global-controls-v3532
fixture=/tmp/ready-delegate-fixture-build-v3526/bin
runtime=/tmp/recovery-v1201-runtime13/dotnet
bounded=/tmp/recovery-v1201-tools/bounded-process/bin/BoundedProcessV1199.dll
jq -e '.ExitCode == 0 and .TimedOut == false' /workspace/scratch/ready-delegate-probe-build-v3532/receipt.json > "$root/build-accepted.txt"
mkdir "$root/caller"
cp "$root/build/bin/Caller/release/ReadyDelegateContractsReferenceCaller.dll" "$root/caller/"
"$runtime" exec --fx-version 10.0.13 "$fixture/Prepare/release/Prepare.dll" "$root/source" "$root/caller/ReadyDelegateContractsReferenceCaller.dll" "$fixture/Host/release/ReadyDelegateCandidateHost.dll" /tmp/ready-delegate-binding-v3528/candidates "$root/root-inputs.json" > "$root/manifest.sha256"
read -r manifest_sha < "$root/manifest.sha256"
printf 'case\texit\ttimedOut\n' > "$root/results.tsv"
for mode in unknown-default load-file other-alc direct-guard-stream no-default-wpf; do
  probe_dll="$fixture/Prepare/release/Prepare.dll"
  if test "$mode" = no-default-wpf; then probe_dll=/tmp/ready-delegate-binding-v3528/candidates/WindowsBase.dll; fi
  RPF_NEGATIVE_LOAD_MODE="$mode" RPF_NEGATIVE_ASSEMBLY_PATH="$probe_dll" dotnet "$bounded" "/workspace/scratch/ready-delegate-global-v3532-$mode" "$runtime" exec --fx-version 10.0.13 "$fixture/Host/release/ReadyDelegateCandidateHost.dll" "$root/root-inputs.json" "$manifest_sha" "$root/evidence-$mode" || true
  jq -e '.ExitCode == 2 and .TimedOut == false' "/workspace/scratch/ready-delegate-global-v3532-$mode/receipt.json" > "$root/$mode-expected-exit.txt"
  printf '%s\t2\tfalse\n' "$mode" >> "$root/results.tsv"
done
cat "$root/results.tsv"
