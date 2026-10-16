#!/bin/bash
set -eu
wt=/tmp/rpf-api-workers/iquery-ambient-annotations
proof=$wt/artifacts/iquery-ambient-annotations/final
out=/tmp/rpf-iquery-ambient-independent/final-review
cd "$wt"
: > "$out/guard-summary.tsv"
for ledger in bridge/candidate-producer.sha256 bridge/test-source.sha256 bridge/final-products.sha256 bridge/fresh-PF-actor.sha256 bridge/runtime-before.sha256 bridge/actual-SDK-compiler.sha256 PFContinuity-tool.sha256 pf-continuity-runtime.sha256 products.sha256; do
  set +e
  sha256sum -c "$proof/$ledger" > "$out/guard-$(basename "$ledger").txt" 2>&1
  status=$?
  set -e
  printf '%s\t%s\t%s\n' "$ledger" "$(wc -l < "$proof/$ledger")" "$status" >> "$out/guard-summary.tsv"
  test "$status" = 0
 done
sha256sum -c artifacts/iquery-ambient-annotations/fixture-source.sha256 > "$out/fixture-source-check.txt"
sha256sum -c artifacts/iquery-ambient-annotations/frozen-genuine.sha256 > "$out/frozen-genuine-check.txt"
sha256sum -c artifacts/iquery-ambient-annotations/initial-evidence-tool.sha256 > "$out/sx-evidence-tool-check.txt"
cat "$out/guard-summary.tsv"
