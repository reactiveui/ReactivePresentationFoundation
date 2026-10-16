#!/usr/bin/env bash
# Recorded successful corrections/supplements after explicit root READY.
set -euo pipefail
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
worker=/tmp/rpf-api-workers/dependency-refresh-authority-final
root=/workspace/ReactivePresentationFoundation
before=/tmp/rpf-dispatcher-operation-events-root/windowsbase-runtime
after=/tmp/rpf-dependency-refresh-authority-root/windowsbase-runtime
: "${REPLAY_OUTPUT:?New observation output directory with initial replay observations}"
dotnet "$worker/artifacts/dependency-refresh-authority-final/frozen-callers/Observer/Release/net10.0/Refresh.Observer.dll" "$after" "$root/validation/DependencyRefreshAuthority/StyleSourceSdk/bin/Release/net10.0/Refresh.StyleSourceSdk.dll" HiddenLowerStyleDuringBindingCoercion > "$REPLAY_OUTPUT/after-RootStyleSdk.json"
dotnet /tmp/rpf-api-workers/dependency-current-values-boundaries/validation/DependencyCurrentValues/Contracts/bin/Release/net11.0/CurrentValues.Contracts.dll "$root/artifacts/verification-packages/microsoft.windowsdesktop.app.ref/10.0.12/ref/net10.0" /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 "$before" "$after" "$REPLAY_OUTPUT/api-layout.json" > "$REPLAY_OUTPUT/api-layout.txt" 2>&1
dotnet "$after/RPF.WindowsBase.Tests.dll" --treenode-filter '/*/*/ValuePublicationLifetimeTests/*' --maximum-parallel-tests 2 --report-trx --results-directory "$REPLAY_OUTPUT/lifetime-results" > "$REPLAY_OUTPUT/lifetime.txt" 2>&1
# Build portable tools/Check.csproj separately, then:
# dotnet tools/bin/Release/net10.0/Check.dll REPLAY WORKER-CURRENT-AFTER-OBSERVATIONS NEW-REPORT.json
