#!/usr/bin/env bash
set -euo pipefail
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=3
stage=/tmp/simple-contracts-metadata-v3473
old=/tmp/uia27-full-metadata-v3415
tool=/tmp/abstract-metadata-build-v3350/bin/AbstractContractMetadata/release/AbstractContractMetadata.dll
test ! -e "$stage"
mkdir -p "$stage/candidate" "$stage/results"
cp "$old/candidate/"*.dll "$stage/candidate/"
for owner in PresentationCore ReachFramework WindowsBase RPF.Core System.Xaml; do
  case "$owner" in
    PresentationCore) project=RPF.PresentationCore ;;
    ReachFramework) project=RPF.ReachFramework ;;
    WindowsBase) project=RPF.WindowsBase ;;
    RPF.Core) project=RPF.Core ;;
    System.Xaml) project=RPF.System.Xaml ;;
  esac
  cp "/tmp/event-carrier-build-v3457/bin/$project/release_net10.0/$owner.dll" "$stage/candidate/"
done
for owner in UIAutomationClient UIAutomationTypes; do cp "/tmp/provider-description-build-v3454/bin/RPF.$owner/release_net10.0/$owner.dll" "$stage/candidate/"; done
{
  printf 'profile\tactual-abstract-contracts-v3340\nprimary\t%s/candidate\ncore\t%s/core\n' "$stage" "$old"
  while IFS=$'\t' read -r role ignored path; do
    if test "$role" = primary && test -n "${path:-}"; then
      owner=${path##*/}; digest=$(sha256sum "$stage/candidate/$owner"); digest=${digest%% *}
      printf 'primary\t%s\t%s/candidate/%s\n' "$digest" "$stage" "$owner"
    elif test "$role" = core && test -n "${path:-}"; then printf 'core\t%s\t%s\n' "$ignored" "$path"; fi
  done < "$old/candidate.tsv"
} > "$stage/candidate.tsv"
cp "$old/reference.tsv" "$stage/reference.tsv"
cp "$old/runtime.tsv" "$stage/runtime.tsv"
cat > "$stage/targets.tsv" <<'TARGETS'
UIAutomationClient	System.Windows.Automation.ClientSideProviderDescription
UIAutomationClient	System.Windows.Automation.ClientSideProviderFactoryCallback
PresentationCore	System.Windows.AutoResizedEventArgs
PresentationCore	System.Windows.AutoResizedEventHandler
ReachFramework	System.Windows.Xps.Packaging.PackagingProgressEventArgs
ReachFramework	System.Windows.Xps.Packaging.PackagingProgressEventHandler
TARGETS
sha256sum "$stage/candidate/"*.dll "$old/"{reference,runtime,core}/*.dll > "$stage/input-pre.sha256"
printf 'actor\toperation\ttype\texit\n' > "$stage/results/process-exits.tsv"
declare -A profile directory manifesthash
profile[candidate]=actual-abstract-contracts-v3340; profile[reference]=genuine-reference-v3340; profile[runtime]=genuine-runtime-owners-v3340
directory[candidate]="$stage/candidate"; directory[reference]="$old/reference"; directory[runtime]="$old/runtime"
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
  awk -F '\t' -v d="${directory[$actor]}" -v OFS='\t' '$2~/EventHandler$|FactoryCallback$/ {print "delegate",d "/" $1 ".dll",$2}' "$stage/targets.tsv" > "$stage/$actor-delegates.tsv"
  digest=$(sha256sum "$stage/$actor-delegates.tsv"); targethash=${digest%% *}; status=0
  dotnet "$tool" body-proof-profile "${profile[$actor]}" "$stage/$actor.tsv" "${manifesthash[$actor]}" "$stage/$actor-delegates.tsv" "$targethash" > "$stage/results/$actor-delegate-body-proof.json" 2> "$stage/results/$actor-delegate-body-proof.stderr.log" || status=$?
  printf '%s\tbody-proof\tALL_3_DELEGATES\t%s\n' "$actor" "$status" >> "$stage/results/process-exits.tsv"
  if test "$status" != 0; then failures=$((failures+1)); fi
done
sha256sum -c "$stage/input-pre.sha256" > "$stage/input-postcheck.txt"
cat "$stage/results/process-exits.tsv"
test "$failures" = 0
