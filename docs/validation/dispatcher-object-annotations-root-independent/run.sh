#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/dispatcher-object-annotations-root-independent
worker=/tmp/rpf-dispatcher-object-annotations
before=/tmp/rpf-freezable-nullable-root/products
after=/tmp/rpf-dispatcher-object-annotations-root/products
genuine=$worker/artifacts/dispatcher-object-annotations/baseline/Genuine.dll
metadata=$worker/validation/DispatcherObjectContracts/Metadata/bin/Release/net11.0/Metadata.dll
shape=$worker/validation/DispatcherObjectContracts/ShapeProof/bin/Release/net11.0/ShapeProof.dll
il=$review/il-tool/bin/Release/net10.0/ILGuard.dll
host=$PWD/artifacts/foundation-independent-review/dispatcher-private-observer/bin/Release/net10.0/DispatcherPrivateObserver.dll
sdk=$PWD/validation/DispatcherObjectContracts/SourceSdk/bin/Release/net10.0/SourceSdk.dll
[ "$(cat artifacts/dispatcher-object-annotations-root/source-sdk-build.exit)" = 0 ]
[ "$(sha256sum "$genuine" | cut -d' ' -f1)" = 7a9627a41d65ec2979bd3a775f7ab8bd88dde178defe072be087e1783e9d0152 ]
sha256sum "$genuine" "$metadata" "$shape" "$il" "$host" "$sdk" "$review/actors/SourceSdk.Before.dll" validation/DispatcherObjectContracts/Shared/Caller.cs "$review/il-tool/Program.cs" "$review/il-tool/ILGuard.csproj" > "$review/actors-before.sha256"
sha256sum -c artifacts/dispatcher-object-annotations-root/producer-before.sha256 > "$review/producers-before.txt"
sha256sum -c "$review/before-sdk-capture.sha256" > "$review/before-sdk-capture-before.txt"
for epoch in before after; do
 products=$before; manifest=$PWD/artifacts/freezable-nullable-root/products.sha256
 if [ "$epoch" = after ]; then products=$after; manifest=$PWD/artifacts/dispatcher-object-annotations-root/products.sha256; fi
 (cd "$products" && sha256sum -c "$manifest") > "$review/$epoch-products-before.txt"
 cp -a artifacts/freezable-nullable-root-independent/after-runtime "$review/$epoch-runtime"
 cp "$products/"* "$review/$epoch-runtime/"
 (cd "$review/$epoch-runtime" && sha256sum *) > "$review/$epoch-runtime.sha256"
 dotnet "$metadata" "$review/$epoch-runtime" > "$review/$epoch-metadata.jsonl"
 set +e
 dotnet "$shape" metadata "$review/$epoch-metadata.jsonl" > "$review/$epoch-canonical-comparison.json"
 status=$?
 set -e
 echo "$status" > "$review/$epoch-canonical-comparison.exit"
 if [ "$epoch" = before ]; then test "$status" -eq 1; else test "$status" -eq 0; fi
 for flavor in Genuine SourceSdk; do
  actor=$genuine
  if [ "$flavor" = SourceSdk ]; then actor=$sdk; if [ "$epoch" = before ]; then actor=$review/actors/SourceSdk.Before.dll; fi; fi
  for method in Run CanonicalMetadata; do
   set +e
   dotnet "$host" fixture "$review/$epoch-runtime" "$actor" DispatcherObjectContracts.Caller "$method" "$review/$epoch-$flavor-$method.json" > "$review/$epoch-$flavor-$method.txt"
   status=$?
   set -e
   echo "$status" > "$review/$epoch-$flavor-$method.exit"
   if [ "$epoch" = before ] && [ "$method" = CanonicalMetadata ]; then test "$status" -eq 1; else test "$status" -eq 0; fi
  done
 done
 (cd "$products" && sha256sum -c "$manifest") > "$review/$epoch-products-after.txt"
 (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"
done
dotnet "$shape" "$review/before-runtime" "$review/after-runtime" "$review/before-source/schema/browser-base-api.cs.template" schema/browser-base-api.cs.template > "$review/source-fields.json"
printf '0\n' > "$review/source-fields.exit"
dotnet "$il" "$review/before-runtime" "$review/after-runtime" > "$review/own-il.json"
printf '0\n' > "$review/own-il.exit"
sha256sum -c "$review/actors-before.sha256" > "$review/actors-after.txt"
sha256sum -c "$review/before-sdk-capture.sha256" > "$review/before-sdk-capture-after.txt"
sha256sum -c artifacts/dispatcher-object-annotations-root/producer-before.sha256 > "$review/producers-after.txt"
sha256sum -c artifacts/dispatcher-object-annotations-root/test-source-before.sha256 > "$review/tests-after.txt"
sha256sum -c artifacts/dispatcher-object-annotations-root/caller-source-before.sha256 > "$review/callers-after.txt"
