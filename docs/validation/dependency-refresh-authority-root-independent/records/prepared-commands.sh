#!/usr/bin/env bash
# Prepared commands only. Execute only after the root agent explicitly sends ROOT P2 READY.
set -euo pipefail
: "${ROOT_P2_READY:?Root explicit READY and frozen path bindings required}"
: "${BEFORE_RUNTIME:?Absolute coherent root Events runtime}"
: "${AFTER_RUNTIME:?Absolute coherent root P2 runtime}"
: "${AFTER_WB_RUNTIME:?Absolute fresh root WB310 actor runtime}"
: "${CONTRACTS:?Frozen CurrentValues.Contracts.dll path}"
: "${FRAMEWORK_REFS:?Pinned framework reference directory}"
: "${ROOT_SDK_CALLER:?Root freshly rebuilt Refresh.SourceSdk.dll}"
: "${REPLAY_OUTPUT:?New absolute output directory}"

. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
P2_WORKER=/tmp/rpf-api-workers/dependency-refresh-authority-final
FROZEN="$P2_WORKER/artifacts/dependency-refresh-authority-final/frozen-callers"
OBSERVER="$FROZEN/Observer/Release/net10.0/Refresh.Observer.dll"
GENUINE="$FROZEN/Genuine/Release/net10.0-windows/Refresh.Genuine.dll"
SDK="$P2_WORKER/artifacts/dependency-refresh-authority-final/current-before/source-sdk-caller/Refresh.SourceSdk.dll"
STYLE_GENUINE="$P2_WORKER/validation/DependencyRefreshAuthority/StyleGenuine/bin/Release/net10.0-windows/Refresh.StyleGenuine.dll"
STYLE_SDK="$P2_WORKER/validation/DependencyRefreshAuthority/StyleSourceSdk/bin/Release/net10.0/Refresh.StyleSourceSdk.dll"
MEASURE="$FROZEN/Measure/Release/net10.0/Refresh.Measure.dll"
WPF_REFS=/workspace/ReactivePresentationFoundation/artifacts/verification-packages/microsoft.windowsdesktop.app.ref/10.0.12/ref/net10.0
test ! -e "$REPLAY_OUTPUT"
mkdir -p "$REPLAY_OUTPUT"

# Execute recorded source/product/actor/runtime manifests before this block and repeat afterward.
# Root READY must provide their authoritative names and manifest working directories.
for epoch in before after; do
  runtime="$BEFORE_RUNTIME"
  if test "$epoch" = after; then runtime="$AFTER_RUNTIME"; fi
  for method in CoerceNestedLocalSet CoerceNestedLocalClear RawSetNestedLocalSetDuringCoercion FirstSetNestedLocalSetDuringInitialization AcceptedRawWriteAfterNestedValidationControl RejectedNestedRequestControl AcceptedThenRejectedNestedRequests UnrelatedTargetControl UnrelatedPropertyControl NestedFirstExceptionControl EqualityNestedLocalSet; do
    dotnet "$OBSERVER" "$runtime" "$GENUINE" "$method" > "$REPLAY_OUTPUT/$epoch-Genuine-$method.json"
    dotnet "$OBSERVER" "$runtime" "$SDK" "$method" > "$REPLAY_OUTPUT/$epoch-SourceSdk-$method.json"
  done
  dotnet "$OBSERVER" "$runtime" "$STYLE_GENUINE" HiddenLowerStyleDuringBindingCoercion > "$REPLAY_OUTPUT/$epoch-StyleGenuine.json"
  dotnet "$OBSERVER" "$runtime" "$STYLE_SDK" HiddenLowerStyleDuringBindingCoercion > "$REPLAY_OUTPUT/$epoch-StyleSourceSdk.json"
  for measurement in construction get-value coerce current depth-1 depth-16 depth-64 allocation-control; do
    dotnet "$OBSERVER" "$runtime" "$MEASURE" Measure "$measurement" > "$REPLAY_OUTPUT/$epoch-Measure-$measurement.json"
  done
done
for method in CoerceNestedLocalSet CoerceNestedLocalClear RawSetNestedLocalSetDuringCoercion FirstSetNestedLocalSetDuringInitialization AcceptedRawWriteAfterNestedValidationControl RejectedNestedRequestControl AcceptedThenRejectedNestedRequests UnrelatedTargetControl UnrelatedPropertyControl NestedFirstExceptionControl EqualityNestedLocalSet; do
  dotnet "$OBSERVER" "$AFTER_RUNTIME" "$ROOT_SDK_CALLER" "$method" > "$REPLAY_OUTPUT/after-RootSdk-$method.json"
done
dotnet "$CONTRACTS" "$WPF_REFS" "$FRAMEWORK_REFS" /tmp/rpf-dispatcher-operation-events-root/products /tmp/rpf-dependency-refresh-authority-root/products "$REPLAY_OUTPUT/api-layout.json" > "$REPLAY_OUTPUT/api-layout.txt"
dotnet "$AFTER_WB_RUNTIME/RPF.WindowsBase.Tests.dll" --treenode-filter '/*/*/ValuePublicationLifetimeTests/*' --maximum-parallel-tests 2 --report-trx --results-directory "$REPLAY_OUTPUT/lifetime-results" > "$REPLAY_OUTPUT/lifetime.txt" 2>&1
# Preserve unexpected nonzero observer exits and their JSON; do not mask them or label exit0 alone a pass.
