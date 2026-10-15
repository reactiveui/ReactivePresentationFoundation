#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/property-metadata-nullable-root-independent
worker=/tmp/rpf-api-workers/property-metadata-nullable-calls
proof=$worker/artifacts/property-metadata-nullable-calls
before=/tmp/rpf-dispatcher-result-root/products
after=/tmp/rpf-property-metadata-nullable-root/products
genuine=$proof/frozen-callers/Genuine.dll
observer=$worker/validation/PropertyMetadataNullableCalls/Observer/bin/Release/net10.0/Observer.dll
sdk=$PWD/validation/PropertyMetadataNullableCalls/SourceSdk/bin/Release/net10.0/SourceSdk.dll
inspector=$proof/Inspector/bin/Release/net11.0/Inspector.dll
compare=$proof/Compare/bin/Release/net10.0/Compare.dll
sourceguard=$proof/SourceGuard/bin/Release/net10.0/SourceGuard.dll
il=$proof/ILGuard/bin/Release/net10.0/ILGuard.dll
field=$proof/FieldGuard/bin/Release/net10.0/FieldGuard.dll
# Root will identify the final build receipt and 18-product manifest at READY.
[ "$(cat artifacts/property-metadata-nullable-root/source-sdk-build.exit)" = 0 ]
sha256sum "$genuine" "$observer" "$sdk" "$inspector" "$compare" "$sourceguard" "$il" "$field" validation/PropertyMetadataNullableCalls/Shared/MetadataCalls.cs > "$review/actors-before.sha256"
[ "$(sha256sum "$genuine"|cut -d' ' -f1)" = 9c8e447b92a21c09dceb3a2e36a6b2cb3104cb7d4b0dfef9f7c4d91b82aff669 ]
sha256sum -c artifacts/property-metadata-nullable-root/producer-before.sha256 > "$review/producers-before.txt"
for epoch in before after; do
 products=$before; manifest=$PWD/artifacts/dispatcher-result-root/products.sha256
 if [ "$epoch" = after ]; then products=$after; manifest=$PWD/artifacts/property-metadata-nullable-root/products.sha256; fi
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
for path in src/RPF.WindowsBase/PropertyMetadata.cs src/RPF.PresentationCore/UIPropertyMetadata.cs; do
 name=$(basename "$path")
 dotnet "$sourceguard" "$review/before-source/$path" "$path" > "$review/$name-source.json"
done
sha256sum -c "$review/actors-before.sha256" > "$review/actors-after.txt"
sha256sum -c artifacts/property-metadata-nullable-root/producer-before.sha256 > "$review/producers-after.txt"
for epoch in before after; do (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"; done
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dispatcher-result-root/products.sha256) > "$review/before-products-after.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-metadata-nullable-root/products.sha256) > "$review/after-products-after.txt"
