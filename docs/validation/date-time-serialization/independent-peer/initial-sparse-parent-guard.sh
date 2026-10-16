#!/bin/bash
set -eu
wt=/tmp/rpf-api-workers/datetime-value-serializer
a=$wt/artifacts/datetime-value-serializer-implementation
out=/tmp/rpf-datetime-value-serializer-independent/final-review
cd "$wt"
: > "$out/guard-summary.tsv"
for ledger in "$a/delivery.sha256" "$a/final-source-inputs.sha256" "$a/final-generated-inputs.sha256" "$a/final-runtime-inputs.sha256" "$a/final-tools-callers.sha256" "$wt/docs/validation/date-time-serialization/raw-evidence.sha256" "$wt/docs/validation/date-time-serialization/feature-inputs.sha256"; do
 sha256sum -c "$ledger" > "$out/$(basename "$ledger").check.txt"
 printf '%s\t%s\t0\n' "$ledger" "$(wc -l < "$ledger")" >> "$out/guard-summary.tsv"
done
(cd "$a/products" && sha256sum -c ../products.sha256) > "$out/products-check.txt"
printf 'candidate-products\t18\t0\n' >> "$out/guard-summary.tsv"
# Compare the full parent ledger and allow precisely the accepted discovery edit.
set +e
sha256sum -c "$a/parent-producer-complete.sha256" > "$out/parent-producer-delta.txt" 2>&1
status=$?
set -e
test "$status" = 1
test "$(rg ': FAILED$' "$out/parent-producer-delta.txt")" = 'src/RPF.System.Xaml/Markup/ValueSerializer.Discovery.cs: FAILED'
! rg -q 'FAILED open|No such file|could not be read' "$out/parent-producer-delta.txt"
printf 'parent-producer-expected-one-discovery-delta\t%s\t1(expected)\n' "$(wc -l < "$a/parent-producer-complete.sha256")" >> "$out/guard-summary.tsv"
cat "$out/guard-summary.tsv"
