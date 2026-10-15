#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/dependency-object-equality-root-independent
worker=/workspace/rpf-api-workers/dependency-object-equality/artifacts/dependency-object-equality
before=/tmp/rpf-property-change-args-root/products
after=/tmp/rpf-dependency-object-equality-root/products
genuine=$worker/frozen-callers/Genuine.dll
sdk=$PWD/validation/DependencyObjectEquality/SourceSdk/bin/Release/net10.0/SourceSdk.dll
observer=$worker/Observer/bin/Release/net10.0/Observer.dll
inspector=$worker/Inspector/bin/Release/net10.0/Inspector.dll
sourceguard=$worker/SourceGuard/bin/Release/net10.0/SourceGuard.dll
il=/workspace/rpf-api-workers/dependency-object-nullable-calls/artifacts/dependency-object-nullable-calls/ILGuard/bin/Release/net10.0/ILGuard.dll
[ "$(cat artifacts/dependency-object-equality-root/positive-sdk-build.exit)" = 0 ]
[ "$(cat artifacts/dependency-object-equality-root/negative-sdk-build.exit)" = 1 ]
[ "$(wc -l < artifacts/dependency-object-equality-root/negative-sdk-errors.txt)" = 2 ]
[ "$(rg -c 'error CS0239' artifacts/dependency-object-equality-root/negative-sdk-errors.txt)" = 2 ]
sha256sum -c "$review/inputs-before.sha256" > "$review/inputs-before-check.txt"
sha256sum -c artifacts/dependency-object-equality-root/producer-before.sha256 > "$review/producers-before.txt"
sha256sum -c artifacts/dependency-object-equality-root/test-source-before.sha256 > "$review/tests-before.txt"
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-change-args-root/products.sha256) > "$review/before-products-before.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dependency-object-equality-root/products.sha256) > "$review/after-products-before.txt"
dotnet build "$review/owner-host/EqualityOwnerHost.csproj" -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror > "$review/owner-host-build.txt" 2>&1
printf '0\n' > "$review/owner-host-build.exit"
host=$review/owner-host/bin/Release/net10.0/EqualityOwnerHost.dll
sha256sum "$sdk" "$il" "$host" > "$review/current-actors.sha256"
for epoch in before after; do
 cp -a artifacts/property-change-args-root-independent/after-runtime "$review/$epoch-runtime"
 if [ "$epoch" = after ]; then cp "$after/"* "$review/$epoch-runtime/"; fi
 (cd "$review/$epoch-runtime" && sha256sum *) > "$review/$epoch-runtime.sha256"
 dotnet "$observer" "$review/$epoch-runtime" "$genuine" > "$review/$epoch-genuine.json"
 printf '0\n' > "$review/$epoch-genuine.exit"
 dotnet "$inspector" "$review/$epoch-runtime" > "$review/$epoch-metadata.json"
 set +e
 dotnet "$host" "$review/$epoch-runtime" "$genuine" "$review/$epoch-private-genuine.json" > "$review/$epoch-private-genuine.txt"
 status=$?
 set -e
 echo "$status" > "$review/$epoch-private-genuine.exit"
 if [ "$epoch" = before ]; then test "$status" -eq 1; else test "$status" -eq 0; fi
done
dotnet "$observer" "$review/after-runtime" "$sdk" > "$review/after-sdk.json"
printf '0\n' > "$review/after-sdk.exit"
dotnet "$host" "$review/after-runtime" "$sdk" "$review/after-private-sdk.json" > "$review/after-private-sdk.txt"
printf '0\n' > "$review/after-private-sdk.exit"
dotnet "$sourceguard" "$review/before-source/DependencyObject.cs" src/RPF.WindowsBase/DependencyObject.cs > "$review/bodies.json"
set +e
dotnet "$il" "$review/before-runtime" "$review/after-runtime" > "$review/own-symbolic-il.json"
status=$?
set -e
echo "$status" > "$review/own-symbolic-il.exit"
sha256sum -c "$review/inputs-before.sha256" > "$review/inputs-after.txt"
sha256sum -c "$review/current-actors.sha256" > "$review/current-actors-after.txt"
sha256sum -c "$review/owner-host-source.sha256" > "$review/owner-host-source-after.txt"
sha256sum -c artifacts/dependency-object-equality-root/producer-before.sha256 > "$review/producers-after.txt"
sha256sum -c artifacts/dependency-object-equality-root/test-source-before.sha256 > "$review/tests-after.txt"
for epoch in before after; do (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"; done
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-change-args-root/products.sha256) > "$review/before-products-after.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dependency-object-equality-root/products.sha256) > "$review/after-products-after.txt"
