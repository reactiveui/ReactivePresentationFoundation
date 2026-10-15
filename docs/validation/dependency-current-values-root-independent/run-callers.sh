#!/usr/bin/env bash
set -euo pipefail
. /workspace/setup/activate.sh
cd /workspace/ReactivePresentationFoundation
review=$PWD/artifacts/dependency-current-values-root-independent
boundary=/tmp/rpf-api-workers/dependency-current-values-boundaries/artifacts/dependency-current-value-boundaries/frozen-callers
revision=/workspace/rpf-api-workers/dependency-current-values-revision/artifacts/dependency-current-values-revision/frozen-callers
primary=$revision/CurrentValues.Genuine.dll
observer=$revision/p1-observer/CurrentValues.Observer.dll
pendingObserver=$boundary/PendingObserver/Release/net10.0/Pending.Observer.dll
pending=$boundary/PendingGenuine/Release/net10.0-windows/Pending.Genuine.dll
retirement=$boundary/RetirementGenuine/Release/net10.0-windows/Retirement.Genuine.dll
failure=$boundary/FailureGenuine/Release/net10.0-windows/Failures.Genuine.dll
cold=$revision/CurrentValues.Cold.dll
for f in CurrentValues Pending Retirement Failures; do [ "$(cat "artifacts/dependency-current-values-root/$f.SourceSdk-build.exit")" = 0 ]; done
sha256sum "$primary" "$observer" "$pendingObserver" "$pending" "$retirement" "$failure" "$cold" validation/DependencyCurrentValues/{Shared/PublicCalls.cs,PendingShared/PublicCalls.cs,FailureShared/PublicCalls.cs,RetirementShared/OldCandidateCalls.cs} > "$review/actors-before.sha256"
for tuple in 'SourceSdk CurrentValues' 'PendingSourceSdk Pending' 'RetirementSourceSdk Retirement' 'FailureSourceSdk Failures'; do read -r dir name <<< "$tuple"; sha256sum "validation/DependencyCurrentValues/$dir/bin/Release/net10.0/$name.SourceSdk.dll" >> "$review/actors-before.sha256"; done
sha256sum -c artifacts/dependency-current-values-root/producer-before.sha256 > "$review/producers-before.txt"
sha256sum -c artifacts/dependency-current-values-root/test-source-before.sha256 > "$review/tests-before.txt"
call(){
 local host=$1 runtime=$2 actor=$3 phase=$4 flavor=$5 method=$6 measurement=${7:-}
 local name=$phase-$flavor-$method${measurement:+-$measurement}
 set +e
 if [ -n "$measurement" ]; then dotnet "$host" "$runtime" "$actor" "$method" "$measurement" > "$review/observations/$name.json"; else dotnet "$host" "$runtime" "$actor" "$method" > "$review/observations/$name.json"; fi
 local status=$?
 set -e
 echo "$status" > "$review/observations/$name.exit"
 jq -c --arg phase "$phase" --arg flavor "$flavor" --arg name "$method${measurement:+-$measurement}" --arg actor "$actor" --argjson exit "$status" '{phase:$phase,flavor:$flavor,name:$name,actor:$actor,exit:$exit,observation:.}' "$review/observations/$name.json" >> "$review/calls.jsonl"
}
mkdir "$review/observations"
for epoch in before after; do
 cp -a artifacts/dependency-object-equality-root-independent/after-runtime "$review/$epoch-runtime"
 products=/tmp/rpf-dependency-object-equality-root/products
 manifest=$PWD/artifacts/dependency-object-equality-root/products.sha256
 if [ "$epoch" = after ]; then products=/tmp/rpf-dependency-current-values-root/products; manifest=$PWD/artifacts/dependency-current-values-root/products.sha256; cp "$products/"* "$review/$epoch-runtime/"; fi
 (cd "$products" && sha256sum -c "$manifest") > "$review/$epoch-products-before.txt"
 (cd "$review/$epoch-runtime" && sha256sum *) > "$review/$epoch-runtime.sha256"
 for flavor in Genuine SourceSdk; do
  if [ "$flavor" = SourceSdk ] && [ "$epoch" = before ]; then continue; fi
  p=$primary; q=$pending; r=$retirement; s=$failure
  if [ "$flavor" = SourceSdk ]; then
   p=$PWD/validation/DependencyCurrentValues/SourceSdk/bin/Release/net10.0/CurrentValues.SourceSdk.dll
   q=$PWD/validation/DependencyCurrentValues/PendingSourceSdk/bin/Release/net10.0/Pending.SourceSdk.dll
   r=$PWD/validation/DependencyCurrentValues/RetirementSourceSdk/bin/Release/net10.0/Retirement.SourceSdk.dll
   s=$PWD/validation/DependencyCurrentValues/FailureSourceSdk/bin/Release/net10.0/Failures.SourceSdk.dll
  fi
  for method in ExistingLocalControl LocalSourcePreserved StyleSourcePreserved DefaultSourcePreserved NullAndDefaultEqual CloneOrigins BindingIdentity; do call "$observer" "$review/$epoch-runtime" "$p" "$epoch" "$flavor-primary" "$method"; done
  for method in GetterAttachedOneTime ConverterOneWay ConverterOneTime ValidatorOneWay ValidatorOneTime GetterAdmissionOneWay GetterAdmissionOneTime; do call "$pendingObserver" "$review/$epoch-runtime" "$q" "$epoch" "$flavor-pending" "$method"; done
  for method in AcceptedRetirementReturningOldCandidate RejectedValidationReturningOldCandidate; do call "$pendingObserver" "$review/$epoch-runtime" "$r" "$epoch" "$flavor-retirement" "$method"; done
  for method in LocalCoercionFailure LocalValidationFailure LocalNewerCurrent LocalPendingWrapper LocalUnsetObservation; do call "$pendingObserver" "$review/$epoch-runtime" "$s" "$epoch" "$flavor-failure" "$method"; done
 done
 for measure in construction get-value warm-replacement allocation-control first-modifier-0 first-modifier-1 first-modifier-16 first-modifier-256; do call "$observer" "$review/$epoch-runtime" "$primary" "$epoch" measure Measure "$measure"; done
 for count in 0 1 16 256; do call "$observer" "$review/$epoch-runtime" "$cold" "$epoch" cold Measure "$count"; done
 (cd "$products" && sha256sum -c "$manifest") > "$review/$epoch-products-after.txt"
 (cd "$review/$epoch-runtime" && sha256sum -c "$review/$epoch-runtime.sha256") > "$review/$epoch-runtime-after.txt"
done
sha256sum -c "$review/actors-before.sha256" > "$review/actors-after.txt"
sha256sum -c artifacts/dependency-current-values-root/producer-before.sha256 > "$review/producers-after.txt"
sha256sum -c artifacts/dependency-current-values-root/test-source-before.sha256 > "$review/tests-after.txt"
jq -s . "$review/calls.jsonl" > "$review/calls.json"
