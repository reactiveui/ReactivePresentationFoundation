# Clipboard failed-opener history — 17 October 2026

The Windows dashboard clipboard incident remains OPEN and native Windows acceptance remains HOLD. The latest inspected report publication is `25bb8809b150c464ebedf595c509641eb9dc2b88`, produced from `cbc57dd30d25160787386a8fefc1f29821768635`. Both hosts built and packed 21 fresh `.584` packages with zero warnings/errors. Linux passed with 55 runtime report lines. Windows `RichTextBox.Copy()` still failed at Open, Win32 5, native STATUS -6; the application exited normally with code 1 after 5.59 seconds. STATUS -6 is an operation result, not a version. This report does not verify the subsequent opener-history change.

## Behavior

Each failed Open attempt now captures the actual sampled opener identity before sleeping, preserving the original Win32 error before diagnostic queries can overwrite it. History is ordered and capped at 11 entries. The policy remains 11 Open attempts and ten requested 10 ms sleeps (100 ms requested total). Opener, content owner and caller identities remain distinct. Sequential observations are racy; a null opener or failed lookup cannot establish why Windows denied access.

Only `native/rpf-window/src/clipboard/windows_api.rs` and its `tests.rs` change product/test behavior in this follow-up. The frozen source capsule also includes unchanged module context and Cargo manifests for attribution.

## Actual verification and limits

Root executed instrumented Rust 1.99 / LLVM 23 against the exact three production API, transaction and packet modules with the actual cached `clipboard_rs` 0.3.5 and image codec dependencies, without rewriting those dependencies. All 27 tests passed in one process. Before/after checks matched all pinned source, dependency and host-macro inputs. The independently executed retained gate reports:

| Scope | Lines | Branches |
|---|---:|---:|
| Three modules before their test sections | 178/178 | 44/44 |
| New diagnostics and changed wrapper | 40/40 | 12/12 |

Both scopes are 100%. This is an exact-module narrow harness, not canonical Cargo execution, full clipboard-module TLS/forwarding coverage, dependency instrumentation coverage, or Windows linking/runtime acceptance. It does not replace or extend the historical V738 accepted aggregate receipt. Gate output containing “V738” labels describes its explicitly bounded new-diagnostic scope only; its final line expressly disclaims aggregate acceptance.

Earlier v1148/v1155 attempts failed during compilation (missing packet context, then host macro/panic strategy requirements), before tests executed. Their original logs are retained. The successful runner uses the cached abort-strategy dependencies and single-process abort-test execution. Those earlier failures are not test failures and are not counted toward 27 passes.

## Capsule and commands

`inputs/source/` preserves the eight exact canonical source/build-manifest inputs. `inputs/runner/` contains the original harness, gate, runner script, strict C# build settings, dependency metadata and full root stdout. `evidence/actual/` contains the original LLVM JSON/LCOV exports, compressed raw/merged profiles, logs, tool/dependency/source hashes and original evidence manifest. Original absolute paths and SHA pins are preserved, including the tested executable hash; executable, DLL, PDB and rlib bytes are deliberately omitted. The original tool/cache paths are prerequisites for replay, not portable payloads.

The exact successful command is retained in `inputs/runner/narrow.sh`; it was invoked as:

```sh
bash /workspace/scratch/clipboard-v1158/narrow.sh > /workspace/scratch/clipboard-v1158/root-run.log 2>&1
```

It requires a fresh `/dev/shm/clipboard-v1158-narrow`, exact canonical source paths, the pinned cached dependency paths, Rust/LLVM tools and .NET 10. It compiles the real modules with `--test -C instrument-coverage -Z coverage-options=branch -C panic=abort -Z panic-abort-tests`, then executes `clipboard::windows_ --test-threads=1 -Z unstable-options --force-run-in-process`, exports LLVM coverage and runs the retained C# gate. Reconstructing paths requires staging the frozen inputs and explicitly adapting the script/harness paths; hashes establish the recorded run, not a claim that later rebuilt binaries are identical.

Verify this capsule without builds/tests from this directory:

```sh
sha256sum -c SHA256SUMS
gzip -t evidence/actual/test.profraw.gz evidence/actual/test.profdata.gz
```

The sealed manifest covers every retained file other than itself. Original `evidence.sha256` also pins omitted executable bytes at their original path; it is a provenance record, not the portable capsule check. Historical V738 evidence is unchanged.
