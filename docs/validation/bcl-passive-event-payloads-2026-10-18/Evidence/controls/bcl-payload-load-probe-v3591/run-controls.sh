#!/bin/bash
set -euo pipefail
ulimit -c 0
export DOTNET_PROCESSOR_COUNT=2 DOTNET_ReadyToRun=0 COMPlus_ReadyToRun=0
runtime=/tmp/recovery-v1201-runtime13/dotnet
host=/tmp/bcl-payload-caller-build-v3566/bin/Host/release/BclEventPayloadCandidateHost.dll
negative=/tmp/bcl-payload-load-probe-v3591/bin/NegativeControl/release/NegativeControl.dll
run=/workspace/scratch/bcl-payload-controls-v3592
mkdir "$run"
for control in manifest-sha file-sha mvid identity extra-file extra-directory wrong-member wrong-bcl-member unused-support; do
 attempt="$run/$control"
 "$runtime" "$negative" /workspace/scratch/bcl-payload-binding-v3584/candidates.inputs.json "$control" "$attempt" "$negative" > "$run/$control.sha256"
 read -r digest < "$run/$control.sha256"
 status=0
 "$runtime" "$host" "$attempt/root-inputs.json" "$digest" "$attempt/evidence" > "$attempt/stdout.txt" 2> "$attempt/stderr.txt" || status=$?
 printf '%s\n' "$status" > "$attempt/exit.txt"
 test "$status" = 2
 jq -r '.error | split("\n")[0]' "$attempt/stderr.txt" > "$attempt/reason.txt"
 printf '%s\t%s\t%s\n' "$control" "$status" "$(cat "$attempt/reason.txt")" >> "$run/input-controls.tsv"
done
probe=/workspace/scratch/bcl-payload-load-probe-v3591
mkdir "$run/caller"
cp /tmp/bcl-payload-load-probe-v3591/bin/Caller/release/BclEventPayloadReferenceCaller.dll "$run/caller/"
"$runtime" /tmp/bcl-payload-caller-build-v3566/bin/Prepare/release/Prepare.dll "$probe" "$run/caller/BclEventPayloadReferenceCaller.dll" "$host" /workspace/scratch/bcl-payload-binding-v3584/candidates "$run/probe.inputs.json" > "$run/probe.inputs.sha256"
read -r digest < "$run/probe.inputs.sha256"
for mode in unknown-default load-file other-alc direct-guard-stream no-default-wpf; do
 probe_dll=/tmp/bcl-payload-caller-build-v3566/bin/Prepare/release/Prepare.dll
 if test "$mode" = no-default-wpf; then probe_dll=/workspace/scratch/bcl-payload-binding-v3584/candidates/PresentationFramework.dll; fi
 status=0
 RPF_NEGATIVE_LOAD_MODE="$mode" RPF_NEGATIVE_ASSEMBLY_PATH="$probe_dll" "$runtime" "$host" "$run/probe.inputs.json" "$digest" "$run/load-$mode.evidence" > "$run/load-$mode.stdout.txt" 2> "$run/load-$mode.stderr.txt" || status=$?
 printf '%s\n' "$status" > "$run/load-$mode.exit.txt"
 test "$status" = 2
 jq -r '.error | split("\n")[0]' "$run/load-$mode.stderr.txt" > "$run/load-$mode.reason.txt"
 printf '%s\t%s\t%s\n' "$mode" "$status" "$(cat "$run/load-$mode.reason.txt")" >> "$run/load-controls.tsv"
done
cat "$run/input-controls.tsv" "$run/load-controls.tsv"
