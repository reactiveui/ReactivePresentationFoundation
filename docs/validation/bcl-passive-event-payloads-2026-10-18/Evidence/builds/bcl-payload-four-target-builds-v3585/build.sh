#!/bin/bash
set -euo pipefail
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=4
cd /workspace/ReactivePresentationFoundation
for tfm in net8.0 net9.0 net11.0; do
 for owner in PresentationFramework ReachFramework; do
  /workspace/toolchains/dotnet/dotnet /tmp/recovery-v1201-tools/bounded-process/bin/BoundedProcessV1199.dll "/workspace/scratch/bcl-payload-four-target-builds-v3585/$tfm-$owner" /workspace/toolchains/dotnet/dotnet build "src/RPF.$owner/RPF.$owner.csproj" -c Release -f "$tfm" --no-restore --no-dependencies --artifacts-path /tmp/default-parse-build-v3482 --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false -p:ChecksumAlgorithm=SHA256 -warnaserror
  jq -e '.ExitCode == 0 and .TimedOut == false' "/workspace/scratch/bcl-payload-four-target-builds-v3585/$tfm-$owner/receipt.json" >/dev/null
 done
done
