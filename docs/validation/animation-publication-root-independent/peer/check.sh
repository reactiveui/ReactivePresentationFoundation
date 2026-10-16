#!/bin/bash
set -u
wt=/tmp/rpf-api-workers/animation-authority-bridge
a=$wt/artifacts/animation-authority-bridge
out=/tmp/rpf-animation-authority-independent/final-review
s1=/tmp/rpf-api-workers/value-serializer-foundation
: > "$out/guard-summary.tsv"
check() {
  local label=$1 cwd=$2 ledger=$3
  (cd "$cwd" && sha256sum -c "$ledger") > "$out/guard-$label.txt" 2>&1
  local status=$?
  printf '%s\t%s\t%s\t%s\n' "$label" "$(wc -l < "$ledger")" "$status" "$ledger" >> "$out/guard-summary.tsv"
  [ "$status" = 0 ] || { cat "$out/guard-$label.txt"; exit 1; }
}
check delivery "$wt" "$a/delivery/delivery-manifest.sha256"
check curated "$wt" "$wt/docs/validation/animation-authority-bridge/files.sha256"
check guard-identities "$wt" "$wt/docs/validation/animation-authority-bridge/records/guards.sha256"
for name in Skia-runtime-before WB-actual-build-inputs WB-runtime-before compiler-tools producer-complete test-source unchanged-producers; do check "$name" "$wt" "$a/final/guards/$name.sha256"; done
check feature "$wt" "$wt/docs/validation/animation-authority-bridge/records/feature-source.sha256"
check before-products "$a/epoch7776/before/products" "$a/epoch7776/before/products.sha256"
check after-products "$a/epoch7776/after/products" "$a/epoch7776/after/products.sha256"
check borrowed-producers "$s1" "$a/epoch7776/before/producer-complete.sha256"
check borrowed-deps "$s1" "$a/epoch7776/before/current-dependency-inputs.sha256"
check pf-actor "$wt" "$a/epoch7776/after/PF-actor.sha256"
check pf-runtime "$wt" "$a/epoch7776/after/PF-runtime002-before.sha256"
check root-actors "$wt" "$a/final/root-replay/inputs.sha256"
check sdk-original "$wt" "$a/epoch7776/sdk-original/inputs.sha256"
check sdk-query "$wt" "$a/epoch7776/sdk-query/inputs.sha256"
check visual-actor "$wt" "$a/visual/frozen-actor.sha256"
check visual-before "$wt" "$a/visual/before-runtime.sha256"
check borrowed-runtime "$s1" "$s1/artifacts/value-serializer-foundation/current-main/runtime-current.sha256"
check borrowed-tests "$s1" "$s1/artifacts/value-serializer-foundation/current-main/test-source-current.sha256"
cat "$out/guard-summary.tsv"
