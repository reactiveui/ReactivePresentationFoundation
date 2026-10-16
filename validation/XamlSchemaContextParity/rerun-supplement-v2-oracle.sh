#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
replay_dir=artifacts/xaml-schema-context-supplement-v2-oracle-replay-v42
mkdir -p "$replay_dir"
gzip -dc validation/XamlSchemaContextParity/records/supplement-v2/canonical-caller.dll.gz > "$replay_dir/ContextSupplementCallerV2.dll"
gzip -dc validation/XamlSchemaContextParity/records/supplement-v2/canonical-caller.pdb.gz > "$replay_dir/ContextSupplementCallerV2.pdb"
cp validation/XamlSchemaContextParity/records/supplement-v2/ContextSupplementCallerV2.runtimeconfig.json validation/XamlSchemaContextParity/records/supplement-v2/ContextSupplementCallerV2.deps.json "$replay_dir/"
cp artifacts/reference-extension-oracle/System.Xaml.dll artifacts/reference-extension-oracle/WindowsBase.dll "$replay_dir/"
COMPlus_ReadyToRun=0 /workspace/toolchains/dotnet/dotnet "$replay_dir/ContextSupplementCallerV2.dll" "$replay_dir/official-replay.json"
cmp validation/XamlSchemaContextParity/records/supplement-v2/official.json "$replay_dir/official-replay.json"
