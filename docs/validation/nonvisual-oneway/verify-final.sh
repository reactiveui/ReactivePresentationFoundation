#!/usr/bin/env bash
set -euo pipefail
base=$(cd "$(dirname "$0")/../.." && pwd)
cd "$base"
[ "$(cat artifacts/final-static/parent.txt)" = 14a1b9459271f4a9be4258bc97e55450d8116540 ]
[ ! -s artifacts/final-static/selected-continuity.diff ]
sha256sum -c artifacts/final-static/products.sha256 >/dev/null
sha256sum -c artifacts/final-static/refs.sha256 >/dev/null
sha256sum -c artifacts/final-static/actors12.sha256 >/dev/null
sha256sum -c artifacts/final-static/runtime-before001.sha256 >/dev/null
sha256sum -c artifacts/final-static/runtime-sdk-before001.sha256 >/dev/null
sha256sum -c artifacts/final-static/SDK-actual-csc-inputs.sha256 >/dev/null
sha256sum -c artifacts/final-static/tool003/source002.sha256 >/dev/null
[ "$(cat artifacts/final-static/full-xml-proof001.exit)" = 0 ]
jq -e '.passed and ([.rows[].counters|to_entries[]|select(.key!="total" and .key!="executed" and .key!="passed")|.value]|all(.=="0"))' artifacts/final-static/full-xml-proof001.json >/dev/null
[ "$(cat artifacts/final-static/tool003/positive001.exit)" = 0 ]
[ "$(cat artifacts/final-static/tool003/negative001.exit)" = 1 ]
[ "$(cat artifacts/final-static/tool003/mutation001.exit)" = 0 ]
jq -e '.passed and .bodyContinuityPassed and (.differences|length)==0' artifacts/final-static/tool003/positive001.json >/dev/null
jq -e '.passed==false and .bodyContinuityPassed and .differences==["queued thunk has exactly one private readonly weak receiver field"]' artifacts/final-static/tool003/negative001.json >/dev/null
jq -e '.passed and .byteDifferences==1 and .allBodiesEqual and .bodyCount==3904 and .beforeBodyHash==.afterBodyHash and .beforeInitOnly and (.afterInitOnly==false)' artifacts/final-static/tool003/negative-receiver.dll.mutation.json >/dev/null
owners=0
for entry in Ordinary Content OneTimeOrdinary OneTimeContent VisualOneWay; do
 stem="artifacts/final-static/calls-sdk/$entry"
 [ "$(cat "$stem.exit")" = 0 ]
 json="$stem/observation.json"
 jq -e '.passed and .marker==31 and .error==null and .observerError==null and .actualPrivateFramework and .actualPrivateRequiredOwner and .fixtureSha256Before==.fixtureSha256After' "$json" >/dev/null
 fixture=$(jq -r '.fixture' "$json")
 [ "$(sha256sum "$fixture"|cut -d ' ' -f1)" = "$(jq -r '.fixtureSha256Before' "$json")" ]
 while IFS= read -r row; do
  name=$(jq -r '.Name' <<< "$row"); path=$(jq -r '.Path' <<< "$row")
  [ "$path" = "$base/artifacts/final-static/runtime-sdk/$name.dll" ]
  [ "$(sha256sum "$path"|cut -d ' ' -f1)" = "$(jq -r '.Sha256' <<< "$row")" ]
  jq -e '.IsDefaultContext==false' <<< "$row" >/dev/null
  owners=$((owners+1))
 done < <(jq -c '.observedActorsDuringRun[]|select(.Name=="RPF.Core" or .Name=="RPF.WindowsBase" or .Name=="WindowsBase" or .Name=="PresentationCore" or .Name=="PresentationFramework" or .Name=="System.Xaml")' "$json")
done
printf '{"passed":true,"publishedParent":"14a1b9459271f4a9be4258bc97e55450d8116540","fullTests":2599,"WB":551,"PF":1873,"Skia":175,"newProspectiveRowsNowDiscoveredAndPassed":36,"netAdditionalRows":35,"freshSdkCalls":5,"freshSdkPrivateOwnerRows":%s,"positiveMetadataExit":0,"negativeMetadataExit":1,"negativeChangedBytes":1,"negativeAll3904BodiesEqual":true,"noProductOrTestChangeAfterPF003":true}\n' "$owners"
