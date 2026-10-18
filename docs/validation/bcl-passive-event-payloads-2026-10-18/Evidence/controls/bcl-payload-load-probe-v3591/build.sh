#!/bin/bash
set -euo pipefail
export PATH=/workspace/toolchains/dotnet:$PATH DOTNET_PROCESSOR_COUNT=2
for project in /workspace/scratch/bcl-event-payload-caller-v3548/negative/NegativeControl.csproj /workspace/scratch/bcl-payload-load-probe-v3591/caller/Caller.csproj; do
/workspace/toolchains/dotnet/dotnet build "$project" -c Release --artifacts-path /tmp/bcl-payload-load-probe-v3591 --disable-build-servers -nr:false -m:1 -p:UseSharedCompilation=false -p:ChecksumAlgorithm=SHA256 -warnaserror
done
