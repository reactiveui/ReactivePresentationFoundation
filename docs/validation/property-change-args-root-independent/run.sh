#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/property-change-args-root-independent
before=/tmp/rpf-dependency-object-nullable-root/products
after=/tmp/rpf-property-change-args-root/products
host=$PWD/artifacts/foundation-independent-review/dispatcher-private-observer/bin/Release/net10.0/DispatcherPrivateObserver.dll
meta=/tmp/rpf-property-change-args-contracts/Metadata/bin/Release/net11.0/Metadata.dll
compare=/tmp/rpf-property-change-args-contracts/Comparison/bin/Release/net10.0/Comparison.dll
field=/tmp/rpf-property-change-args-annotations/artifacts/property-change-args-annotations/FieldAudit/bin/Release/net11.0/FieldAudit.dll
body=/workspace/rpf-api-workers/nullable-foundation/validation/NullableFoundationContracts/Audit/bin/Release/net11.0/Audit.dll
genuine=/tmp/rpf-property-change-args-annotations/artifacts/property-change-args-annotations/candidate/runtime/PropertyChangeArgs.Genuine.dll
sdk=$PWD/validation/PropertyChangeArgsContracts/SourceSdk/bin/Release/net10.0/PropertyChangeArgs.SourceSdk.dll
generator=$PWD/artifacts/generators/RPF.WindowsBase/Release/net10.0/artifacts/bin/GenerateWpfEventApi.cs/debug/GenerateWpfEventApi.dll
[ "$(cat artifacts/property-change-args-root/source-sdk-build.exit)" = 0 ]
[ "$(sha256sum "$genuine" | cut -d' ' -f1)" = 870e27c346de8a5b267b800939ce19e38e1338cf3800199f823db17e86bd7ca8 ]
sha256sum "$host" "$meta" "$compare" "$field" "$body" "$genuine" "$sdk" "$generator" validation/PropertyChangeArgsContracts/Shared/Caller.cs validation/PropertyChangeArgsContracts/SourceSdk/PropertyChangeArgs.SourceSdk.csproj tools/GenerateWpfEventApi.cs src/RPF.WindowsBase/DependencyPropertyChangeStorage.cs > "$review/actors-and-inputs.sha256"
sha256sum -c artifacts/property-change-args-root/producer-before.sha256 > "$review/source-before.txt"
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dependency-object-nullable-root/products.sha256) > "$review/before-products-before.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-change-args-root/products.sha256) > "$review/after-products-before.txt"
for epoch in before after; do
  cp -a artifacts/dependency-object-nullable-root-independent/after-runtime "$review/$epoch-runtime"
  if [ "$epoch" = after ]; then cp "$after/"* "$review/$epoch-runtime/"; fi
  (cd "$review/$epoch-runtime" && sha256sum *) > "$review/$epoch-runtime.sha256"
  dotnet "$meta" "$review/$epoch-runtime" > "$review/$epoch-public-metadata.jsonl"
  dotnet "$compare" "$review/$epoch-public-metadata.jsonl" > "$review/$epoch-comparison.json"
  dotnet "$host" fixture "$review/$epoch-runtime" "$genuine" PropertyChangeArgsContracts.Caller Run "$review/$epoch-genuine.json" > "$review/$epoch-genuine.txt"
  echo 0 > "$review/$epoch-genuine.exit"
done
dotnet "$host" fixture "$review/after-runtime" "$sdk" PropertyChangeArgsContracts.Caller Run "$review/after-sdk.json" > "$review/after-sdk.txt"
echo 0 > "$review/after-sdk.exit"
dotnet "$field" "$review/before-runtime" "$review/after-runtime" > "$review/fields-unchanged.json"
mkdir -p "$review/before-generated/schema" "$review/after-generated"
cp schema/* "$review/before-generated/schema/"
git show HEAD:schema/dependency-property-changed-event-args.cs.template > "$review/before-generated/schema/dependency-property-changed-event-args.cs.template"
dotnet "$generator" "$review/before-generated/schema/wpf-events.json" RPF.WindowsBase "$review/before-generated/WpfEventApi.g.cs"
cp src/RPF.WindowsBase/obj/Release/net10.0/WpfEventApi.g.cs "$review/after-generated/"
printf '%s\n' WpfEventApi.g.cs > "$review/body-paths.txt"
dotnet "$body" bodies "$review/before-generated" "$review/after-generated" "$review/body-paths.txt" "$review/bodies.json" > "$review/bodies.txt"
sha256sum -c "$review/actors-and-inputs.sha256" > "$review/actors-after.txt"
sha256sum -c artifacts/property-change-args-root/producer-before.sha256 > "$review/source-after.txt"
(cd "$before" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/dependency-object-nullable-root/products.sha256) > "$review/before-products-after.txt"
(cd "$after" && sha256sum -c /workspace/ReactivePresentationFoundation/artifacts/property-change-args-root/products.sha256) > "$review/after-products-after.txt"
for epoch in before after; do (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"; done
