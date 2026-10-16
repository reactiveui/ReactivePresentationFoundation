#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=/workspace/ReactivePresentationFoundation
cd "$repo_root"
actor_directory=${1:?Supply the root-produced immutable System.Xaml DLL/PDB actor directory}
run_label=${2:-actual}
/workspace/toolchains/dotnet/dotnet validation/ContentWrapperAttributeParity/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$repo_root" "$actor_directory" "$run_label"
