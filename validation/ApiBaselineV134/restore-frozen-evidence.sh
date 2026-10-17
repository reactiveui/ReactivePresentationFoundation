#!/usr/bin/env bash
# Metadata evidence restoration only. Does not build product assemblies.
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
base=validation/ApiBaselineV134
for compressed in "$base"/freeze/products/*.gz "$base"/capture/audit/*.jsonl.gz; do
  gzip -dc "$compressed" > "${compressed%.gz}"
done
sha256sum -c "$base/compression-verification.sha256"
mkdir -p "$base/capture/products" "$base/capture/references"
for producer in "$base"/freeze/products/*.dll; do
  cp "$producer" "$base/capture/products/$(basename "$producer")"
done
# Install the official Desktop 10.0.13 reference pack separately at the original
# toolchain path. No network access or execution of these references occurs here.
while IFS=$'\t' read -r original expected bytes; do
  test -f "$original"
  test "$(stat -c %s "$original")" = "$bytes"
  test "$(sha256sum "$original" | cut -d ' ' -f1)" = "$expected"
  cp "$original" "$base/capture/references/$(basename "$original")"
done < <(jq -r '.[] | [.path,.sha256,(.bytes|tostring)] | @tsv' "$base/original-reference-identities.json")
# Check frozen candidate/reference/evidence paths without refreshing guards.
while IFS=$'\t' read -r frozen expected bytes; do
  test -f "$frozen"
  test "$(stat -c %s "$frozen")" = "$bytes"
  test "$(sha256sum "$frozen" | cut -d ' ' -f1)" = "$expected"
done < <(jq -r '.reference[].file,.candidate[].file,.evidence[] | [.path,.sha256,(.bytes|tostring)] | @tsv' "$base/capture/expanded-inputs.json")
bash "$base/build-tools.sh"
/workspace/toolchains/dotnet/dotnet build "$base/runner/ApiBaselineV134.csproj" -c Release -m:1 -warnaserror
/workspace/toolchains/dotnet/dotnet build "$base/independent/Independent.csproj" -c Release -m:1 -warnaserror
printf '%s\n' 'Frozen evidence restored and isolated tools built. Root replay requires fresh root-audit/ and root-worklist.json paths.'
