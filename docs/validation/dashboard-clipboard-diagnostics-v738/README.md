# Windows clipboard diagnostics V738 — 17 October 2026

**The actual Windows dashboard clipboard incident remains OPEN; Windows runtime validation is HOLD.** Frozen report tip `ff1b4372dbe622623c2e306dea4f92bd822b33b0` reports `RichTextBox.Copy()` failing at Open/native -6/Win32 5. The five historical external Servo engine failures remain OPEN. Injected or Linux passes do not close either issue.

## Change and boundary

V738 repairs the Windows unused `RustImageData` import and adds final-Open diagnostics for sampled opener/content-owner HWND identities, caller/thread/process identities, session lookup and diagnostic errors. The original Open failure remains authoritative. The policy retains 11 attempts and ten requested 10 ms sleeps: 100 ms requested total, not elapsed time. No ABI change or retry increase is included.

Samples are sequential and racy. Null opener is inconclusive, including `OpenClipboard(NULL)`; content ownership does not identify the current opener. HWND reuse, failed lookups and session information cannot independently prove contention or desktop/window-station access. An actual frozen-source/package Windows replay is required.

## Actual root results

Rust 1.99 / LLVM 23 instrumented execution passed **25 tests**, one process, one fresh profile and zero exclusions. The unfiltered reports contain 1,160 source filenames. The operational changed-source gate passed **169/171 logical lines (98.8304%) and 40/40 branches**; two unobserved Windows boundary lines remain in the denominator. The independent new-diagnostic/changed-wrapper gate passed **29/29 lines and 8/8 branches**. Full-report context is 3,430/209,244 lines and 314/17,321 branches. Selected-source coverage is not Windows behavior or whole-repository coverage.

All five synthetic delta-policy cases passed: complete ranges accepted; missing diagnostic line, missing branch, context-only and branchless maps rejected. The original combined nine-control invocation was killed with exit 137 under resource pressure; its empty log is retained, not counted as a pass. The bounded adaptation preserves the original mutation helpers and runs one indexed case per process. All nine actual bounded runs passed the expected rejection reason. Their immutable before/after raw-input receipts and original fixture hash inventories are retained. Synthetic controls validate the validator.

Strict .NET runner build logs are retained. The first controls build failed CS9298; enabling the file-based-program feature corrected it. The root Linux metadata/declaration wrapper passed with `-D warnings -A dead_code` (unused wrapper declarations); this does not establish Windows linking or native execution.

## Capsule and reproducibility

The original `evidence/coverage-receipt.json` retains absolute paths and SHA-256 pins for eight sources, actual binary, LLVM tools, inventories, logs, raw reports and profile. `inputs/source/` freezes those exact eight inputs. `inputs/validator/` retains the complete V738 gate, delta harness, original nine-mutation source and bounded adaptation. `inputs/runners/Receipt.cs` is the actual generator. The original V434 baseline is copied under `inputs/historical/` without rewriting its source. Frozen report/diff are retained under `inputs/`.

Complete raw LCOV/JSON, the single process profile, merged profile and Cargo JSON stream are retained as lossless gzip copies. Decompress them to staging and compare against the original receipt before adapting paths for replay; the historical receipt is unchanged. Native binary and LLVM tool binaries remain at their original pinned receipt paths and are not duplicated.

Synthetic full-report mutation payloads are omitted from this bounded capsule. Exact sources, expected-rejection logs, original uncompressed fixture hash inventories, immutable input receipts and compressed synthetic receipts are retained. The original compressed fixtures remain at `/tmp/rpf-v738-bounded-control-{0..8}`. Regenerating them requires the retained validator and original raw reports. The canonical invocation is in `validation/DashboardReportTriageV396/TRIAGE-V738.md`; the bounded runner selects indices 0 through 8 in separate processes, as documented in `FullReportControls.cs`.

Only the root's newly created dependency build cache was retired after execution; the tested binary survived at the same hash. Retirement inventory and post-check are retained. The historical accepted V449 cache was untouched. Rebuilds may regenerate dependencies.

One documentation bundling operation used Python to copy/compress and compare evidence before the worker received the no-Python constraint. Subsequent documentation and verification used shell tools. This operation did not execute product tests or alter product source. The capsule copies and gzip payloads were independently checked with `sha256sum` and `gzip`/`cmp`.

Run `sha256sum -c SHA256SUMS` here to verify retained bytes; this does not rerun tests or Windows validation.

The actual bounded command shape was `dotnet /tmp/rpf-v738-runners/ControlsV738/bin/Release/net10.0/ControlsV738.dll SOURCE_ROOT ORIGINAL_RECEIPT BUILT_GATE_DLL NEW_CONTROL_DIRECTORY INDEX`, with `INDEX` 0–8 and the original V738 receipt. Build the retained runner project sources with the retained `Directory.Build.props` (adjust only source paths in the project files when staging elsewhere). Build/test execution is not part of capsule integrity verification.
