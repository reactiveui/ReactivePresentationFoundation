#!/usr/bin/env bash
set -euo pipefail
here=/workspace/scratch/clipboard-v1158
out=/dev/shm/clipboard-v1158-narrow
root=/workspace/ReactivePresentationFoundation
rustc=/workspace/toolchains/rustup/toolchains/stable-x86_64-unknown-linux-gnu/bin/rustc
deps=/tmp/rpf-native-v673/x86_64-unknown-linux-gnu/release/deps
clip="$deps/libclipboard_rs-ea08c136e93ac977.rlib"
image="$deps/libimage-06db33ab925caf74.rlib"
llvm=/tmp/rpf-llvm-tools-v444/llvm-tools-1.99.0-x86_64-unknown-linux-gnu/llvm-tools-preview/lib/rustlib/x86_64-unknown-linux-gnu/bin
[[ ! -e "$out" ]] || { echo 'Fresh output directory required' >&2; exit 1; }
mkdir "$out"
cd "$root"
while IFS= read -r path; do sha256sum "$path"; done < "$here/source-inputs.txt" > "$out/source-before.sha256"
"$rustc" --version --verbose > "$out/rustc-version.txt"
"$llvm/llvm-cov" --version > "$out/llvm-version.txt"
sha256sum "$here/harness.rs" "$here/NarrowGate.cs" "$rustc" "$llvm/llvm-cov" "$llvm/llvm-profdata" > "$out/tool-inputs.sha256"
sha256sum "$deps"/*.rlib > "$out/dependency-before.sha256"
sha256sum /tmp/rpf-native-v673/release/deps/libwayland_scanner-08a09fde2cbf8bb0.so /tmp/rpf-native-v673/release/deps/libthiserror_impl-e20ca257aa2b2454.so > "$out/host-macro-before.sha256"
RUSTC_BOOTSTRAP=1 "$rustc" --edition=2024 --test -C instrument-coverage -Z coverage-options=branch -C panic=abort -Z panic-abort-tests -L dependency=/tmp/rpf-native-v673/release/deps -L dependency="$deps" --extern clipboard_rs="$clip" --extern image="$image" "$here/harness.rs" -o "$out/tests" > "$out/build.log" 2>&1
RUSTC_BOOTSTRAP=1 LLVM_PROFILE_FILE="$out/test.profraw" "$out/tests" clipboard::windows_ --test-threads=1 -Z unstable-options --force-run-in-process 2>&1 | tee "$out/tests.log"
rg -q 'test result: ok\. 27 passed; 0 failed; 0 ignored;' "$out/tests.log"
sha256sum -c "$out/source-before.sha256" > "$out/source-after.log"
sha256sum -c "$out/dependency-before.sha256" > "$out/dependency-after.log"
sha256sum -c "$out/host-macro-before.sha256" > "$out/host-macro-after.log"
"$llvm/llvm-profdata" merge -sparse "$out/test.profraw" -o "$out/test.profdata"
"$llvm/llvm-cov" export "$out/tests" -instr-profile="$out/test.profdata" -format=lcov > "$out/coverage.lcov"
"$llvm/llvm-cov" export "$out/tests" -instr-profile="$out/test.profdata" > "$out/coverage.json"
dotnet run --project "$here/NarrowGate.csproj" -c Release -p:BaseIntermediateOutputPath="$out/obj/" -p:OutputPath="$out/bin/" -- "$root" "$out/coverage.lcov" "$out/coverage.json" 2>&1 | tee "$out/gate.log"
sha256sum "$out/tests" "$out/test.profraw" "$out/coverage.json" "$out/coverage.lcov" "$out/tests.log" "$out/gate.log" > "$out/evidence.sha256"
