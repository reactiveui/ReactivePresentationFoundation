#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
replay_dir=artifacts/xaml-schema-context-oracle-replay-v42
mkdir -p "$replay_dir"
gzip -dc validation/XamlSchemaContextParity/records/canonical-caller.dll.gz > "$replay_dir/ContextParityCaller.dll"
gzip -dc validation/XamlSchemaContextParity/records/canonical-caller.pdb.gz > "$replay_dir/ContextParityCaller.pdb"
cp validation/XamlSchemaContextParity/records/ContextParityCaller.runtimeconfig.json validation/XamlSchemaContextParity/records/ContextParityCaller.deps.json "$replay_dir/"
cp artifacts/reference-extension-oracle/System.Xaml.dll artifacts/reference-extension-oracle/WindowsBase.dll "$replay_dir/"
COMPlus_ReadyToRun=0 /workspace/toolchains/dotnet/dotnet "$replay_dir/ContextParityCaller.dll" "$replay_dir/official-replay.json"
cmp validation/XamlSchemaContextParity/records/official.json "$replay_dir/official-replay.json"
