#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
replay_dir=artifacts/xaml-schema-context-supplement-oracle-replay-v42
mkdir -p "$replay_dir"
gzip -dc validation/XamlSchemaContextParity/records/supplement-canonical-caller.dll.gz > "$replay_dir/ContextSupplementCaller.dll"
gzip -dc validation/XamlSchemaContextParity/records/supplement-canonical-caller.pdb.gz > "$replay_dir/ContextSupplementCaller.pdb"
cp validation/XamlSchemaContextParity/records/ContextSupplementCaller.runtimeconfig.json validation/XamlSchemaContextParity/records/ContextSupplementCaller.deps.json "$replay_dir/"
cp artifacts/reference-extension-oracle/System.Xaml.dll artifacts/reference-extension-oracle/WindowsBase.dll "$replay_dir/"
COMPlus_ReadyToRun=0 /workspace/toolchains/dotnet/dotnet "$replay_dir/ContextSupplementCaller.dll" "$replay_dir/supplement-official-replay.json"
cmp validation/XamlSchemaContextParity/records/supplement-official.json "$replay_dir/supplement-official-replay.json"
