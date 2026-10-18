#!/usr/bin/env bash
set -euo pipefail
export DOTNET_PROCESSOR_COUNT=2
host=/workspace/toolchains/dotnet/dotnet
tool=/tmp/enum-metadata-gate-v3158/bin/EnumMetadataGate/release/EnumMetadataGate.dll
core=/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0
refs=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
runtime=/workspace/scratch/theme-runtime-authority-v3382/authority
out=/workspace/scratch/theme-enum-metadata-v3410
test ! -e "$out"
mkdir "$out"
jq -r '.[] | [.Genuine.Owner,.Genuine.FullName] | @tsv' /workspace/scratch/theme-missing-enums-v3268/evidence/missing7.json > "$out/targets.tsv"
printf 'owner\ttype\tactor\textractExit\tcompareExit\n' > "$out/results.tsv"
while IFS=$'\t' read -r owner type; do
  destination="$out/$owner/$type"
  mkdir -p "$destination"
  candidate="/tmp/theme-build-v3407/bin/RPF.$owner/release_net10.0/$owner.dll"
  candidatehash=$(sha256sum "$candidate"); candidatehash=${candidatehash%% *}
  "$host" "$tool" extract "$candidate" "$candidatehash" "$type" "$core" --enum-only-assembly > "$destination/candidate.json" 2> "$destination/candidate.stderr.log"
  for actor in reference runtime; do
    if test "$actor" = reference; then source="$refs/$owner.dll"; else source="$runtime/$owner.dll"; fi
    digest=$(sha256sum "$source"); digest=${digest%% *}
    extractstatus=0
    "$host" "$tool" extract "$source" "$digest" "$type" "$core" > "$destination/$actor.json" 2> "$destination/$actor.stderr.log" || extractstatus=$?
    comparestatus=SKIPPED
    if test "$extractstatus" = 0; then
      comparestatus=0
      "$host" "$tool" compare "$destination/$actor.json" "$destination/candidate.json" > "$destination/compare-$actor.json" 2> "$destination/compare-$actor.stderr.log" || comparestatus=$?
    fi
    printf '%s\t%s\t%s\t%s\t%s\n' "$owner" "$type" "$actor" "$extractstatus" "$comparestatus" >> "$out/results.tsv"
  done
done < "$out/targets.tsv"
cat "$out/results.tsv"
