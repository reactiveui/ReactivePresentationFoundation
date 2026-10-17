#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
base=validation/ApiBaselineV134
: > "$base/compression-verification.sha256"
for file in "$base"/freeze/products/*.dll "$base"/freeze/products/*.pdb "$base"/capture/audit/*.jsonl; do
  gzip -n -c "$file" > "$file.gz"
  expected=$(sha256sum "$file" | cut -d ' ' -f1)
  actual=$(gzip -dc "$file.gz" | sha256sum | cut -d ' ' -f1)
  test "$actual" = "$expected"
  printf '%s  %s\n' "$expected" "$file" >> "$base/compression-verification.sha256"
done
