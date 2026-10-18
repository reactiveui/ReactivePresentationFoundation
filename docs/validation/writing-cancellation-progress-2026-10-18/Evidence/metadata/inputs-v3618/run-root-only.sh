#!/usr/bin/env bash
# Source only: not executed by author. Root reviews and runs under its bounded runner.
set -euo pipefail
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=3 LC_ALL=C
packet=/workspace/scratch/return-writing-metadata-v3618
stage=/tmp/return-writing-metadata-v3618
tool=/tmp/abstract-metadata-build-v3350/bin/AbstractContractMetadata/release/AbstractContractMetadata.dll
[[ $# == 1 && $1 =~ ^[0-9a-f]{64}$ ]] || { printf 'usage: bash run-root-only.sh ROOT_REVIEWED_PACKET_PINS_SHA256\n' >&2; exit 2; }
printf '%s  %s\n' "$1" "$packet/packet-pins.sha256" | sha256sum -c -
sha256sum -c "$packet/packet-pins.sha256"
sha256sum -c "$packet/tool-inputs.sha256"
sha256sum -c "$packet/source-inputs.sha256"
# Package provenance is checked independently from metadata profile acceptance.
printf '%s  %s\n' af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2 /tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg 0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480 /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/microsoft.windowsdesktop.app.ref.10.0.13.nupkg 328d34a9376870ce0cb6215e14d2a01a2ce42be6e5603b0ebad901128f903eec /workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/microsoft.netcore.app.ref.10.0.13.nupkg | sha256sum -c -
test ! -e "$stage"
mkdir -p "$stage/candidate" "$stage/results"
while IFS=$'\t' read -r owner hash path; do cp -- "$path" "$stage/candidate/$owner"; printf '%s  %s\n' "$hash" "$stage/candidate/$owner" | sha256sum -c -; done < "$packet/candidate-sources.tsv"
cp -- "$packet/"*.tsv "$stage/"
# Independently bind the two selected official owners to archive member bytes.
for owner in ReachFramework PresentationFramework; do
 unzip -p /tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg "runtimes/win-x64/lib/net10.0/$owner.dll" | cmp - "/tmp/uia27-full-metadata-v3415/runtime/$owner.dll"
 unzip -p /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/microsoft.windowsdesktop.app.ref.10.0.13.nupkg "ref/net10.0/$owner.dll" | cmp - "/tmp/uia27-full-metadata-v3415/reference/$owner.dll"
done
printf 'actor\toperation\ttype\texit\n' > "$stage/results/process-exits.tsv"
declare -A profile directory manifesthash
profile[candidate]=actual-abstract-contracts-v3340; profile[reference]=genuine-reference-v3340; profile[runtime]=genuine-runtime-owners-v3340
directory[candidate]="$stage/candidate"; directory[reference]=/tmp/uia27-full-metadata-v3415/reference; directory[runtime]=/tmp/uia27-full-metadata-v3415/runtime
for actor in candidate reference runtime; do digest=$(sha256sum "$stage/$actor.tsv"); manifesthash[$actor]=${digest%% *}; done
failures=0
while IFS=$'\t' read -r owner type; do
 name=${type##*.}; mkdir "$stage/results/$name"
 for actor in candidate reference runtime; do
  status=0
  dotnet "$tool" extract-profile "${profile[$actor]}" "$stage/$actor.tsv" "${manifesthash[$actor]}" "${directory[$actor]}/$owner.dll" "$type" > "$stage/results/$name/$actor.json" 2> "$stage/results/$name/$actor.stderr.log" || status=$?
  printf '%s\textract\t%s\t%s\n' "$actor" "$type" "$status" >> "$stage/results/process-exits.tsv"
  if test "$status" != 0; then failures=$((failures+1)); fi
 done
 for actor in reference runtime; do
  status=0
  dotnet "$tool" compare "$stage/results/$name/$actor.json" "$stage/results/$name/candidate.json" > "$stage/results/$name/compare-$actor.json" 2> "$stage/results/$name/compare-$actor.stderr.log" || status=$?
  printf '%s\tcompare-candidate\t%s\t%s\n' "$actor" "$type" "$status" >> "$stage/results/process-exits.tsv"
  if test "$status" != 0; then failures=$((failures+1)); fi
 done
done < "$stage/targets.tsv"
for actor in candidate reference runtime; do
 digest=$(sha256sum "$stage/$actor-delegates.tsv"); targethash=${digest%% *}; status=0
 dotnet "$tool" body-proof-profile "${profile[$actor]}" "$stage/$actor.tsv" "${manifesthash[$actor]}" "$stage/$actor-delegates.tsv" "$targethash" > "$stage/results/$actor-delegate-body-proof.json" 2> "$stage/results/$actor-delegate-body-proof.stderr.log" || status=$?
 printf '%s\tbody-proof\tALL_3_DELEGATES\t%s\n' "$actor" "$status" >> "$stage/results/process-exits.tsv"
 if test "$status" != 0; then failures=$((failures+1)); fi
done
sha256sum -c "$packet/source-inputs.sha256" > "$stage/input-postcheck.txt"
sha256sum -c "$packet/tool-inputs.sha256" > "$stage/tool-postcheck.txt"
sha256sum -c "$packet/packet-pins.sha256" > "$stage/packet-postcheck.txt"
cat "$stage/results/process-exits.tsv"
test "$failures" = 0
