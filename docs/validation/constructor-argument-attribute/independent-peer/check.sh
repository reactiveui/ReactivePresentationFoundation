#!/bin/bash
set -eu
wt=/tmp/rpf-api-workers/constructor-argument-attribute-plan
a=$wt/artifacts/constructor-argument-attribute-plan
out=/tmp/rpf-constructor-argument-independent/final-review
cd "$wt"
: > "$out/guard-summary.tsv"
for ledger in "$a/FINAL-READY.sha256" "$a/new-files.sha256" "$a/curated.sha256" "$a/current/products.sha256" "$a/current/new-feature-source.sha256" "$a/current/published-selected-source.sha256" "$a/current/published-WB-tests.sha256" "$a/current/caller-source.sha256" "$a/current/fresh-WB-actor.sha256" "$a/current/tools.sha256" "$a/current/fixtures-final/borrowed-host.sha256" /workspace/ReactivePresentationFoundation/artifacts/constructor-argument-worker-final/runtime-final.sha256; do
 sha256sum -c "$ledger" > "$out/guard-$(basename "$ledger").txt"
 printf '%s\t%s\t0\n' "$ledger" "$(wc -l < "$ledger")" >> "$out/guard-summary.tsv"
done
for family in RPF.Core RPF.WindowsBase WindowsBase PresentationCore PresentationFramework; do for suffix in dll pdb xml; do cmp "$a/current/products-before/$family.$suffix" "$a/current/products-after/$family.$suffix"; done; done
printf 'all15 retained products byte-identical\n' > "$out/retained-products.txt"
cat "$out/guard-summary.tsv"
