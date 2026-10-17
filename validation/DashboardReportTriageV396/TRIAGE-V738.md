# Dashboard report triage V738 — 2026-10-17

**Windows clipboard remains OPEN.** This is a source-only diagnostic patch and a concrete repair of the Windows unused import. No build, test, native execution, Git operation, network request, or Microsoft implementation-body inspection was performed by this worker. The root must verify compilation, controls and current coverage before accepting the patch. An actual Windows dashboard replay is required to close the clipboard incident.

## Frozen evidence

Root supplied report tip `ff1b4372dbe622623c2e306dea4f92bd822b33b0` (09:36 UTC), exported as `/tmp/dashboard-v737-LiveTestingErrors.md`, SHA256 `751d4dd48baa70b239feedc034edd5d2463fb80df05d56b229b87f523ee2d396`. The accompanying `/tmp/dashboard-v737-report.diff` is SHA256 `489408c6d9e79a72e071facd7eb79e23cc31a2cc261dfbba88e1657b12202787`.

The actual frozen source was `84451752a54e4bfb20880ff6a7bcc7647414b374`, already containing the earlier hidden-HWND/thread-local clipboard repair. Both host native/adapter builds, full Release solutions, 21 fresh `.535` SDK packages and dashboard publishes passed. Package commit identities, package consumption hashes and packaged/published native hashes were checked by the reporting workflow. Both full solution builds had zero warnings/errors. The Linux dashboard passed; the Windows dashboard failed at `DashboardRichTextProbe.cs:63` through `RichTextBox.Copy()` with stage Open, native status -6 and Win32 5 (`ERROR_ACCESS_DENIED`). No format or secondary close error was reported. Windows native compilation separately emitted `unused import: RustImageData` twice.

The report explicitly leaves the external Servo engine and full solution test suite unverified. **It does not close the five historical external-engine test failures** described in TRIAGE-V586. The successful first-party adapter and Linux dashboard are different evidence. No external-engine change is included here.

The earlier Windows repair dossier records 21 deterministic Rust passes, 143/145 logical lines (98.6207%) and 32/32 branches, with actual Windows runtime HOLD. Those measurements describe its frozen sources, not this patch. The CSV dossier separately records CSV/Xorg transport evidence and cannot establish Windows clipboard behavior.

## Decision and patch

`clipboard.rs` now imports `RustImageData` alongside `ClipboardContent` under the existing non-Windows cfg. Its use in `windows_packet.rs` retains its own import. This removes the concrete unused import without a warning suppression or behavioral change.

The existing transaction still permits 11 open attempts and ten 10 ms requested sleeps. The final open failure now emits one extra diagnostic line before the existing publication-failure line. It samples:

- The HWND reported by `GetOpenClipboardWindow`, separately from `GetClipboardOwner` (content owner).
- Thread/process IDs for the caller's HWND and each non-null sampled HWND, with lookup errors explicit.
- The current process/thread IDs and current process session ID, with session-query errors explicit.
- The configured open-attempt count and requested sleep total, which is **not elapsed wall-clock time**.

The original `Failure` owns the final open error before any diagnostic syscall. Failed diagnostics cannot replace it, change native -6, call empty/write/close, or retry a destructive operation. Diagnostics run only after exhausted Open failure. Successful publication and registration/owner/empty/write/close failures do not invoke these queries. There is no C ABI change and no managed product change.

These samples are sequential and racy. A sampled opener can disappear before the ID lookup, and a HWND can be reused. A null opener is **inconclusive**, including when a caller opened with `OpenClipboard(NULL)`; it is not proof that the clipboard was free. A content owner is not necessarily the process holding the clipboard open. A non-null sampled opener gives a lead for that instant, not proof that it caused all 11 failures. A caller-window thread/process mismatch or failed caller lookup is actionable evidence for the owner lifecycle; a session ID by itself neither proves nor excludes window-station/desktop access restrictions.

The report does not justify increasing the retry budget, reopening/emptying after partial publication, changing thread identity, changing privileges, or weakening the dashboard assertion. WPF's whole-operation retry behavior should not be imitated from assumption: this direct Win32 multi-format transport can already have destructively emptied or partially published data. No new retry semantics are proposed without a demonstrated cause and appropriate controls.

Public API contract references for root review (no bodies were fetched by this worker):

- [OpenClipboard](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-openclipboard)
- [GetOpenClipboardWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getopenclipboardwindow)
- [GetClipboardOwner](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getclipboardowner)
- [GetWindowThreadProcessId](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowthreadprocessid)
- [ProcessIdToSessionId](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-processidtosessionid)

## Controls and coverage scope

Four new Rust tests use the existing production WinApi function-pointer injection. The new cases assert exact identities/session/error formatting, explicit unavailable observations, preservation of Win32 5 despite later diagnostic errors 1400 and 87, one snapshot after 11 attempts, no destructive calls on failed open, and no diagnostic queries on success or another failure stage. Existing policy, memory-ownership, encoding and packet tests remain. Expected focused count is **25**, pending execution.

`V738/Gate.cs` is a versioned copy of the accepted historical coverage gate, with newly reviewed API/test/ABI hashes, a 25-test receipt, a separate binary-pointer path, and exact normalization of only the two import statements in the baseline residual proof. The two unobserved Windows TLS/forwarding lines stay in the combined denominator. All full-report/hash/source guards and 98% aggregate requirements remain. The complete new diagnostic function bodies and changed publication wrapper are also independently gated at 98% line and branch coverage; existing covered code cannot conceal an untested new path. The fixed ranges are protected by the full API source hash. No measured coverage number is claimed for the new code.

`V738/DeltaControls.cs` and its project directly exercise this new gate policy with **synthetic counters**, not measured execution: fully covered ranges accepted; one missing diagnostic line rejected despite sufficient covered context; one missing branch rejected similarly; context-only and no-branch maps rejected. The existing nine `CoverageControlsV525` adversarial full-report controls can run unchanged against the newly built V738 gate and its genuine new receipt. Neither set has been executed here.

## Root runner recipe

1. Review the four changed product/test files, including all new Win32 signatures and table entries. Review the new source-hash pins and delta ranges in the gate. Build strict stable Rust library and test-support Windows configurations to verify the unused import is gone and new imports link. A Linux metadata wrapper alone does not establish Windows linking.
2. Run the existing canonical focused Cargo suite from current source, using the root's established matching compiler/dependency setup. Preserve complete command, versions, binary hash, exit and output. The filter is `clipboard::windows_ --test-threads=1`; expected 25 tests. This worker did not run it.
3. For coverage, use a fresh isolated root-owned target/profile directory, the established Rust 1.99 / LLVM 23 pair, test-only `RUSTC_BOOTSTRAP=1` and `RUSTFLAGS='-C instrument-coverage -Z coverage-options=branch'`. First compile with `cargo test --locked --manifest-path native/rpf-window/Cargo.toml --lib --no-run --message-format=json`; read the actual binary path from Cargo's JSON. Run that binary once with the above filter and one fresh process profile. Do not merge build profiles or old runs.
4. Record the actual binary path in `artifacts/dashboard-clipboard-v738/coverage-test-binary.txt`, leaving the V434 pointer untouched. Export complete unfiltered LCOV and LLVM JSON with the matching tools. Use the existing v1 receipt schema and eight-source before/after manifests from the historical gate README, with **new current hashes**, 25 passing tests, one process/profile and zero exclusions. Preserve the original baseline `artifacts/dashboard-clipboard-v434/clipboard-baseline.rs`; its bytes must not be regenerated from current source. Include all source, binary, tool, profile, report, inventory and log pins.
5. Build/run the gate with the repository's strict .NET 10 settings. It is plain C# source, intentionally usable both by a file-based app and the controls project. For example, `dotnet run --file validation/DashboardReportTriageV396/V738/Gate.cs -p:TargetFramework=net10.0 -p:TreatWarningsAsErrors=true -- SOURCE_ROOT RAW_LCOV RAW_JSON NEW_RECEIPT`. Preserve the actual build/analyzer output and both coverage gates' output. A failure needs investigation; do not change denominators or reuse the old percentage.
6. Run `dotnet run --project validation/DashboardReportTriageV396/V738/DeltaControls.csproj -c Release`. Run the retained `validation/DashboardClipboardRepairV434/CoverageControlsV525/Controls.cs` with `SOURCE_ROOT NEW_RECEIPT BUILT_V738_GATE NEW_CONTROL_DIRECTORY`. Preserve exit/output and verify original source/reports are unchanged. Synthetic fixture success is validator evidence only.
7. Run the same frozen-source fresh-package Windows/Linux workflow and unchanged dashboard TUnit filter from V737. Retain the extra `Windows clipboard open diagnostic:` line adjacent to the original stage/error line. Verify package/native identity and Windows warning counts. Only an actual passing Windows checklist closes the clipboard incident; a deterministic injected pass does not.

## Next-report triage

| Observation | Interpretation and next step |
| --- | --- |
| Windows checklist passes | Record exact frozen source/native/package identities and actual assertion result; close only the reproduced clipboard failure. |
| Still Open/5; caller HWND resolves to caller IDs | Owner-window existence/thread association appears coherent at sample time; inspect sampled opener and host interactive-session/desktop context. |
| Caller HWND lookup fails or resolves to different IDs | Investigate owner window destruction/reuse or cross-thread lifetime with actual recorded IDs. |
| Non-null sampled opener | Inspect that recorded process/thread/window in the same host session; retain timing and avoid assuming persistent contention. |
| Null opener or failed identity query | Cause remains unknown; do not interpret as clipboard availability or invent a blocking process. |
| Session query fails | Preserve its separate error; it must not replace the original Open/5. |
| Failure advances to another stage | The open symptom changed; investigate that exact stage before claiming publication success. |
| Only injected controls/coverage pass | Source validation advances; native Windows incident stays OPEN. |

Desktop name, window-station ACLs, thread impersonation/token state, process integrity and the state of a null-HWND opener are not observed by this patch. Escalate to those specific host observations only if the new evidence still leaves the cause unknown. No privilege or desktop switch is included.
