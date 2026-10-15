#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/dependency-property-nullable-root-independent
worker=/tmp/rpf-api-workers/dependency-property-nullable-calls
proof=$worker/artifacts/dependency-property-nullable-calls
before=/tmp/rpf-property-metadata-nullable-root/products
after=/tmp/rpf-dependency-property-nullable-root/products
genuine=$proof/frozen-genuine/Genuine.dll
observer=$worker/validation/DependencyPropertyNullableCalls/Observer/bin/Release/net10.0/Observer.dll
sdk=$PWD/validation/DependencyPropertyNullableCalls/SourceSdk/bin/Release/net10.0/SourceSdk.dll
inspector=$proof/tools/Inspector/bin/Release/net11.0/Inspector.dll
compare=$proof/tools/Compare/bin/Release/net10.0/Compare.dll
sourceguard=$proof/tools/SourceGuard/bin/Release/net10.0/SourceGuard.dll
il=$proof/tools/ILGuard/bin/Release/net10.0/ILGuard.dll
field=$proof/tools/FieldSnapshot/bin/Release/net10.0/FieldSnapshot.dll
# Root will identify the final build receipt and 18-product manifest at READY.
[ "$(cat artifacts/dependency-property-nullable-root/source-sdk-build.exit)" = 0 ]
sha256sum "$genuine" "$observer" "$sdk" "$inspector" "$compare" "$sourceguard" "$il" "$field" validation/DependencyPropertyNullableCalls/Shared/PropertyCalls.cs > "$review/actors-before.sha256"
[ "$(sha256sum "$genuine"|cut -d' ' -f1)" = bbad637d20c0b62e5e93cdb1627787682dacee64908b9dec02b65f5d5ca4b5bb ]
sha256sum -c artifacts/dependency-property-nullable-root/producer-before.sha256 > "$review/producers-before.txt"
for epoch in before after; do
 products=$before; manifest=$PWD/artifacts/property-metadata-nullable-root/products.sha256
 if [ "$epoch" = after ]; then products=$after; manifest=$PWD/artifacts/dependency-property-nullable-root/products.sha256; fi
 (cd "$products" && sha256sum -c "$manifest") > "$review/$epoch-products-before.txt"
 # Minimal managed runtime: all 18 actual products and inherited managed dependencies.
 cp -a artifacts/dependency-current-values-root-independent/after-runtime "$review/$epoch-runtime"
 cp "$products/"* "$review/$epoch-runtime/"
 (cd "$review/$epoch-runtime" && sha256sum *) > "$review/$epoch-runtime.sha256"
 dotnet "$inspector" "$review/$epoch-runtime" > "$review/$epoch-metadata.jsonl"
 dotnet "$compare" "$review/$epoch-metadata.jsonl" > "$review/$epoch-canonical-comparison.json"
 dotnet "$observer" "$review/$epoch-runtime" "$genuine" > "$review/$epoch-genuine.json"
 printf '0\n' > "$review/$epoch-genuine.exit"
done
dotnet "$observer" "$review/after-runtime" "$sdk" > "$review/after-sdk.json"
printf '0\n' > "$review/after-sdk.exit"
dotnet "$compare" "$review/before-metadata.jsonl" "$review/after-metadata.jsonl" > "$review/before-after-comparison.json"
dotnet "$il" "$review/before-runtime" "$review/after-runtime" > "$review/own-il.json"
printf '0\n' > "$review/own-il.exit"
dotnet "$field" "$review/before-runtime" "$review/after-runtime" > "$review/fields.json"
printf '0\n' > "$review/fields.exit"
for path in src/RPF.WindowsBase/DependencyProperty.cs src/RPF.WindowsBase/DependencyPropertyKey.cs; do
 name=$(basename "$path")
 dotnet "$sourceguard" "$review/before-source/$path" "$path" > "$review/$name-source.json"
done
sha256sum -c "$review/actors-before.sha256" > "$review/actors-after.txt"
sha256sum -c artifacts/dependency-property-nullable-root/producer-before.sha256 > "$review/producers-after.txt"
for epoch in before after; do (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"; done
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-metadata-nullable-root/products.sha256) > "$review/before-products-after.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dependency-property-nullable-root/products.sha256) > "$review/after-products-after.txt"
