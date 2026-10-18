#!/usr/bin/env bash
# Source proposal only. Root alone may execute after reviewing packet/manifests.
set -euo pipefail
if test "$#" != 4; then
  printf '%s\n' 'Use EXPECTED_PACKET_SHA CANDIDATE_TSV EXPECTED_CANDIDATE_SHA NEW_ABSOLUTE_STAGE' >&2
  exit 2
fi
packet=/workspace/scratch/routed-metadata-policy-refresh-v3577
digest=$(sha256sum "$packet/packet-pins.sha256"); digest=${digest%% *}
test "$digest" = "$1"
sha256sum -c "$packet/packet-pins.sha256"
sha256sum -c "$packet/tool-inputs.sha256"
sha256sum -c "$packet/provenance-inputs.sha256"
candidate_manifest=$(realpath -e "$2")
digest=$(sha256sum "$candidate_manifest"); digest=${digest%% *}
test "$digest" = "$3"
stage=$4
case "$stage" in /*) ;; *) exit 2 ;; esac
test ! -e "$stage"
mkdir -p "$stage/results"
cp "$candidate_manifest" "$stage/candidate.tsv"
cp "$packet/captured/reference.tsv" "$packet/captured/runtime.tsv" "$stage/"
cp "$packet/tool-inputs.sha256" "$packet/packet-pins.sha256" "$stage/"
# Validate every consumed actor byte before and after; the existing tool also
# enforces the profile's owner names, canonical paths, core hashes and identity.
awk -F '\t' 'NF == 3 && ($1 == "primary" || $1 == "core") {print $2 "  " $3}' "$stage/"{candidate,reference,runtime}.tsv > "$stage/actor-inputs.sha256"
sha256sum -c "$stage/actor-inputs.sha256" > "$stage/input-precheck.txt"
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=3
tool=/tmp/abstract-metadata-build-v3350/bin/AbstractContractMetadata/release/AbstractContractMetadata.dll
declare -A profile directory manifesthash
profile[candidate]=actual-abstract-contracts-v3340
profile[reference]=genuine-reference-v3340
profile[runtime]=genuine-runtime-owners-v3340
for actor in candidate reference runtime; do
  directory[$actor]=$(awk -F '\t' 'NR == 2 && NF == 2 && $1 == "primary" {print $2}' "$stage/$actor.tsv")
  digest=$(sha256sum "$stage/$actor.tsv"); manifesthash[$actor]=${digest%% *}
done
printf 'actor\toperation\ttype\texit\n' > "$stage/results/process-exits.tsv"
failures=0
for name in RoutedEventArgs RoutedEventHandlerInfo; do
  type=System.Windows.$name
  mkdir "$stage/results/$name"
  for actor in candidate reference runtime; do
    status=0
    dotnet "$tool" extract-profile "${profile[$actor]}" "$stage/$actor.tsv" "${manifesthash[$actor]}" "${directory[$actor]}/PresentationCore.dll" "$type" > "$stage/results/$name/$actor.json" 2> "$stage/results/$name/$actor.stderr.log" || status=$?
    printf '%s\textract\t%s\t%s\n' "$actor" "$type" "$status" >> "$stage/results/process-exits.tsv"
    if test "$status" != 0; then failures=$((failures+1)); fi
  done
  for actor in reference runtime; do
    status=0
    dotnet "$tool" compare "$stage/results/$name/$actor.json" "$stage/results/$name/candidate.json" > "$stage/results/$name/compare-$actor.json" 2> "$stage/results/$name/compare-$actor.stderr.log" || status=$?
    printf '%s\tcompare-candidate\t%s\t%s\n' "$actor" "$type" "$status" >> "$stage/results/process-exits.tsv"
    if test "$status" != 0; then
      failures=$((failures+1))
    elif ! jq -e '.passed == true and .rawEqual == true and .rejectedLeafMutations > 0 and .rejectedCardinalityMutations > 0' "$stage/results/$name/compare-$actor.json" > /dev/null; then
      failures=$((failures+1))
    fi
  done
done
sha256sum -c "$stage/actor-inputs.sha256" > "$stage/input-postcheck.txt"
sha256sum -c "$stage/tool-inputs.sha256" > "$stage/tool-postcheck.txt"
cat "$stage/results/process-exits.tsv"
test "$failures" = 0
