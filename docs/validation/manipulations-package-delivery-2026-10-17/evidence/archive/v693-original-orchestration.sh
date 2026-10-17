#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo=/workspace/ReactivePresentationFoundation
producer=/tmp/rpf-pack-v668
feed=$producer/artifacts/packages
evidence=/tmp/manipulations-delivery-v693
test ! -e "$evidence"
mkdir "$evidence"
test "$(git -C "$producer" rev-parse HEAD)" = f7dc8feda7e5170decdc708f80dabbb24df9d658
test -z "$(git -C "$producer" status --short --untracked-files=no)"
version=$(basename "$(find "$feed" -maxdepth 1 -name 'RPF.Core.*.nupkg')")
version=${version#RPF.Core.}; version=${version%.nupkg}
printf '%s\n' "$version" > "$evidence/version.txt"
sourcefile=$producer/src/RPF.Input.Manipulations/Manipulator2D.cs
sourcehash=$(sha256sum "$sourcefile"); sourcehash=${sourcehash%% *}
for tfm in net8.0 net9.0 net10.0 net11.0; do
  dll=$producer/src/RPF.Input.Manipulations/bin/Release/$tfm/System.Windows.Input.Manipulations.dll
  pdb=${dll%.dll}.pdb
  dllhash=$(sha256sum "$dll"); dllhash=${dllhash%% *}
  pdbhash=$(sha256sum "$pdb"); pdbhash=${pdbhash%% *}
  jq -cn --arg TargetFramework "$tfm" --arg AssemblyPath "$dll" --arg AssemblySha256 "$dllhash" --arg PdbSha256 "$pdbhash" '{TargetFramework:$TargetFramework,AssemblyPath:$AssemblyPath,AssemblySha256:$AssemblySha256,PdbSha256:$PdbSha256}'
done | jq -s --arg Source "$sourcefile" --arg SourceSha256 "$sourcehash" '{Source:$Source,SourceSha256:$SourceSha256,Artifacts:.}' > "$evidence/producer-sdk.json"
jq --arg Version "$version" '{Version:$Version,Artifacts:.Artifacts}' "$evidence/producer-sdk.json" > "$evidence/producer-structural.json"
sha256sum "$feed"/*.nupkg > "$evidence/feed-before.sha256"
dotnet /tmp/manipulations-v680/bin/Driver/release/Driver.dll "$feed" "$evidence/producer-structural.json" "$evidence/full-archive.json" > "$evidence/structural.log" 2>&1
unzip -p "$feed/RPF.Input.Manipulations.$version.nupkg" lib/net10.0/System.Windows.Input.Manipulations.dll > "$evidence/package-net10.dll"
cmp "$evidence/package-net10.dll" "$producer/src/RPF.Input.Manipulations/bin/Release/net10.0/System.Windows.Input.Manipulations.dll"
metadata=/tmp/manipulations-full-v485/tool/Metadata.dll
dotnet "$metadata" "$evidence/package-net10.dll" > "$evidence/package-net10.json"
dotnet "$metadata" --compare /tmp/manipulations-full-v485/reproduction/canonical-1.stdout "$evidence/package-net10.json" > "$evidence/package-net10-compare.json"
dotnet "$metadata" --compare-source /tmp/manipulations-full-v485/reproduction/canonical-1.stdout "$evidence/package-net10.json" > "$evidence/package-net10-compare-source.json"
dotnet /tmp/package-transition-v669/sdk-driver/V389.Driver.dll prepare "$repo" "$feed" "$version" /dev/shm/manipulations-sdk-v691 "$evidence/producer-sdk.json" /workspace/toolchains/nuget > "$evidence/sdk-prepare.log" 2>&1
sha256sum -c "$evidence/feed-before.sha256" > "$evidence/feed-after-prepare.log"
printf 'PASS structural, both strict metadata modes, SDK producer preparation\n'
