#!/usr/bin/env bash
set -euo pipefail
ulimit -c 0
export DOTNET_PROCESSOR_COUNT=2
stage=/tmp/uia27-full-metadata-v3415
out=/workspace/scratch/uia-profile-controls-v3424
host=/workspace/toolchains/dotnet/dotnet
tool=/tmp/abstract-metadata-build-v3350/bin/AbstractContractMetadata/release/AbstractContractMetadata.dll
profile=actual-abstract-contracts-v3340
type=System.Windows.Automation.Provider.IRawElementProviderSimple
owner="$stage/candidate/UIAutomationTypes.dll"
zeros=0000000000000000000000000000000000000000000000000000000000000000
mkdir "$out"
hash() { local digest; digest=$(sha256sum "$1"); printf '%s' "${digest%% *}"; }
manifesthash=$(hash "$stage/candidate.tsv")
targethash=$(hash "$stage/candidate-targets.tsv")
printf 'control\texit\texpectedMessageObserved\n' > "$out/results.tsv"
reject() {
  local label=$1 message=$2 status=0
  shift 2
  "$host" "$tool" "$@" > "$out/$label.stdout.json" 2> "$out/$label.stderr.log" || status=$?
  test "$status" != 0
  rg -F -q "$message" "$out/$label.stderr.log"
  printf '%s\t%s\ttrue\n' "$label" "$status" >> "$out/results.tsv"
}
reject manifest-hash 'SHA-256 mismatch or noncanonical hash' extract-profile "$profile" "$stage/candidate.tsv" "$zeros" "$owner" "$type"
awk -F '\t' -v OFS='\t' -v hash="$zeros" 'NF==3 && $1=="primary" && $3~/UIAutomationClient.dll$/ {$2=hash} {print}' "$stage/candidate.tsv" > "$out/wrong-file-hash.tsv"
reject owner-file-hash 'SHA-256 mismatch or noncanonical hash' extract-profile "$profile" "$out/wrong-file-hash.tsv" "$(hash "$out/wrong-file-hash.tsv")" "$owner" "$type"
awk -F '\t' '!(NF==3 && $1=="primary" && $3~/UIAutomationClient.dll$/)' "$stage/candidate.tsv" > "$out/missing-owner.tsv"
reject missing-owner 'Owner profile requires its explicit genuine owner closure' extract-profile "$profile" "$out/missing-owner.tsv" "$(hash "$out/missing-owner.tsv")" "$owner" "$type"
cp "$stage/candidate.tsv" "$out/duplicate-owner.tsv"
awk -F '\t' 'NF==3 && $1=="primary" && $3~/UIAutomationClient.dll$/' "$stage/candidate.tsv" >> "$out/duplicate-owner.tsv"
reject duplicate-owner 'Non-canonical, duplicate, or out-of-directory owner DLL' extract-profile "$profile" "$out/duplicate-owner.tsv" "$(hash "$out/duplicate-owner.tsv")" "$owner" "$type"
reject unlisted-target 'Target must be a canonical pinned primary DLL' extract-profile "$profile" "$stage/candidate.tsv" "$manifesthash" "$stage/core/System.Runtime.dll" "$type"
reject target-list-hash 'SHA-256 mismatch' body-proof-profile "$profile" "$stage/candidate.tsv" "$manifesthash" "$stage/candidate-targets.tsv" "$zeros"
cat "$stage/candidate-targets.tsv" "$stage/candidate-targets.tsv" > "$out/duplicate-targets.tsv"
reject duplicate-targets 'Targets require unique' body-proof-profile "$profile" "$stage/candidate.tsv" "$manifesthash" "$out/duplicate-targets.tsv" "$(hash "$out/duplicate-targets.tsv")"
clone=/tmp/uia-profile-fake-owner-v3424
mkdir "$clone"
cp "$stage/candidate/"*.dll "$clone/"
cp "$clone/System.Xaml.dll" "$clone/UIAutomationClient.dll"
sed "s|$stage/candidate|$clone|g" "$stage/candidate.tsv" > "$out/fake-owner.pending.tsv"
fakehash=$(hash "$clone/UIAutomationClient.dll")
awk -F '\t' -v OFS='\t' -v hash="$fakehash" 'NF==3 && $1=="primary" && $3~/UIAutomationClient.dll$/ {$2=hash} {print}' "$out/fake-owner.pending.tsv" > "$out/fake-owner.tsv"
reject fake-internal-owner 'Physical file must have its genuine explicit assembly owner name' extract-profile "$profile" "$out/fake-owner.tsv" "$(hash "$out/fake-owner.tsv")" "$clone/UIAutomationTypes.dll" "$type"
cat "$out/results.tsv"
