# Nongeneric DispatcherOperation.Result validation

This is a separate bounded feature over canonical parent `9c85b1cfa048c4b6d47df075863f57aaa4862e2a`, following the published cancellation-gate optimization. A detached worktree first pulled parent 849, froze source-matched A-before receipts, then intentionally advanced through B to 9c85 before candidate compilation. The intervening coauthor IDE/release changes were not developed or modified. Root's unrelated dirty work was not imported. No Git commit, staging, root README/worklist edit, or hosted CI action was performed by this worker.

The new public API is only the read-only, nonvirtual object-returning nongeneric Result property. The generic property explicitly hides it and retains its prior waiting/task behavior. An internal no-field legacy operation preserves actual return values from the already-exposed Delegate entrypoint. The private callback slot changes type from Delegate to object and becomes the successful completed payload; no operation fields or common-path allocations are added. Base snapshot policy, custom-clock admission differences, and native limitations are documented in the [usage guide](../../dispatcher-operation-result.md).

## Frozen before failure and after results

| Gate | Published B baseline | Result candidate |
| --- | --- | --- |
| Implementation product | WB9279d7fc…, PFf3aebe87… | WB77690f8e…; full 18-file ledger retained |
| Unchanged genuine base getter caller | MissingMethodException, exit2 | marker31, exit0 |
| Identical shared source through actual SDK | 2 CS1061 errors, exit1 | 0 warnings/errors; source caller marker31 |
| Full WindowsBase | 203 passed | 221 passed, including 18 new result rows |
| Current presentation actor | 1,488 passed | 1,488 passed |
| Skia actor | 159 passed | 159 passed |
| Existing dispatcher lifetime rows | 4 WB + 13 presentation pass | 4 WB + 13 presentation pass |
| Selected WPF public/protected declarations | new getter/property absent | all 21 selected members match |
| Existing metadata and NRT/custom attributes | frozen records | byte-identical after removing only the new base getter/property |
| Base Result effective NRT | absent | Unknown, nonvirtual System.Object, no setter |
| Generic/nullable genuine observers | marker31 | marker31 |
| Independent CTS lifetime actor | both weak sources collected | both weak sources collected |
| Action queue/pump allocation | 168 B | 168 B |
| Integer Func queue/pump allocation | 200 B | 200 B |
| Legacy cached delegate queue/pump | 264 B | 264 B |
| Repeated base getter | unavailable, recorded exit3 | 0 B/read; stable retained box |
| Raw uninitialized base / typed / legacy instance | 80 B /80 B /absent | 80 B /80 B /80 B |

All successful suites have zero failed/skipped tests. The candidate products and fresh WindowsBase actor compile strictly with zero warnings/errors. The presentation product is rebuilt strictly; its exact fresh 849 actor is retained, matching the unchanged 206 tracked presentation files, including 202 C# sources. Its SHA is `4e61469541f52350c61ca039ae7a2a2e9af2c6a43ea8e3d6bc4e0759412ebeaa`. The retained Skia actor SHA is `57920f97adde693eb5b72f3bbf3b43534c4a35960187c82d9ceb81888c93f835`. This feature does not change embedded enum constants. The old pre-849 constructor-publication actor was not substituted or repaired.

The genuine base caller SHA is `04552a5a1f2e64ec0cea1ce8a9be2e21cf298a16bd7009a1c2b50fdc8860f612`; it was compiled against Microsoft public WPF references and executes unchanged in a private context against each actual implementation/facade. `validation/DispatcherBaseResult/Shared/Calls.cs` is unchanged between the genuine and actual SDK source builds. The SDK selection is net10.0/Portable/UseWPF=false, .NETCore, and pinned products. Genuine generic and nullable observers are also unchanged (`0947b20e…` and `92b57715…`). The independent cancellation-source actor remains `48b956c5…`.

## Contract and metadata limits

The installed Windows Desktop 10.0.13 reference XML says base Result returns “The result of the operation -or- null if the operation has not completed.” It separately documents waiting/self-wait errors on Wait, and a null result from the base protected Action hook. Microsoft public [Result documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcheroperation.result?view=windowsdesktop-10.0) gives the same incomplete-result rule. The [operation class remarks](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcheroperation?view=windowsdesktop-10.0) distinguish the legacy exception route; [InvokeAsync documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.threading.dispatcher.invokeasync?view=windowsdesktop-10.0) stores callback failures/cancellation in the task. Neither establishes all native base-getter terminal behavior. No Microsoft implementation body was inspected and no native WPF execution was performed.

Reference DLL SHA: `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`; XML SHA: `e98ca1d52adcb8305684cd17a9f7d1b0e9631c5c63ff34b2cedf4d5f08d2a3fb`. Exact selected declarations, custom attributes, scopes, and XML excerpts are retained. The curated XML excerpt uses LF line endings for repository storage; the full XML hash identifies the untouched installed reference. The broad declaration scanner excludes custom attributes; the dedicated metadata reader and frozen observer supply those separate checks. The new property's compiler NullableAttribute(0)/getter NullableContextAttribute(0) cancel the existing containing nullable context; the attribute-free reference is likewise effectively Unknown. This structural context difference is explicit, with no new browsing/behavior attributes. Existing selected metadata records normalize identically before/after.

## Ownership, publication, and clock observations

The 18 new test rows cover nonpumping owner/foreign/executing snapshots, unchanged typed waiting and shared task, value-box stability, actual reference/null/delegate payloads, successful Action, fault/abort/token snapshots, continuation publication, legacy values/arguments/null args/FIFO/shutdown/error wrapper, payload ownership, and aborted target/argument release. The callback accessor rejects non-Executing access. Only the executing Action, generic, and internal legacy hooks read it; completed Delegate results cannot be mistaken for callbacks. Execute/Abort status CAS ownership and payload-before-Completed volatile publication preserve the existing cancellation and task publication boundary.

The same frozen standalone retention observer runs six controls against B and candidate. Scalar callback targets collect while their operations remain held. Generic self-results remain retained in both epochs; legacy self-results are newly retained in the candidate, then collect when the operation is released. Aborted or ordinary faulted legacy captures/args collect. A control exception explicitly retaining its argument in Exception.Data keeps that argument, while its unrelated method target collects; the argument collects after operation/task release. Result and intentional exception ownership are not reported as callback leaks. Retaining an operation also retains its successful boxed result; allocation equality does not imply identical retained heap size.

The throwing-TimeProvider control explicitly records the admission difference. Before, live and stopped legacy calls consult the clock and throw its exception (two reads). After, live Delegate admission queues Pending without clock reads, shutdown aborts it, and stopped admission reports InvalidOperationException; a null method still reports ArgumentNullException first. This is the RPF TimeProvider extension only. It intentionally aligns immediate Delegate admission with generic Func admission rather than preserving the old timer-clock dependency; no native WPF timing rule is claimed.

## Provenance and reproducibility

Ignored artifacts live at `/tmp/rpf-api-workers/dispatcher-base-result/artifacts/dispatcher-base-result/{baseline-a849,baseline-b,candidate}`. They retain exact products, complete runtime trees, raw TRX/TUnit reports, frozen callers, source inventories, and scripts. The published records are curated text/JSON and hashes; no binaries or runtime trees are included. Large native PDBs were omitted when copying the Linux test dependency closure across filesystems; retained dependencies are then hardlinked only inside /tmp. Every replacement actor/product link is removed before copying, and shared links are never overwritten. Exact runtime inventories cover the files actually executed.

The first composite A-before epoch uses canonical A WB23e980a7… with the source-matched current 849 PFf3…/facade and unchanged families, not the historical A PF. Component guards explain that composition. It passed203/1488/159 and measured208/240 B before B publication. Those receipts are retained unchanged and are not substituted for the B 168/200 comparison. All 522 producer003 source guards pass on the B parent before the Result overlay. Candidate source and complete actor/runtime/product guards pass before/after execution.

Builds use `-c Release -f net10.0 -m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror`; environment caps are DOTNET_GCHeapHardLimit=0x80000000, DOTNET_CLI_USE_MSBUILD_SERVER=0, MSBUILDDISABLENODEREUSE=1. Heavy lane2 was coordinated and released after WB/facade/PF and the fresh WB actor. Tiny observers/SDK builds run serially. Tests use maximum-parallel-tests 2, report-trx, and absolute result directories. Shared-host elapsed ticks are diagnostics rather than speed claims.

The initial new WB test compilation reported 18 style/analyzer errors. They were corrected directly, with the failed log preserved; the second strict actor build passed. The tests retain two narrowly justified performance suppressions for synchronous cancellation and forced collection, with no global warning suppression. The initial operation-run script's status capture was corrected, and genuine/nullable/CTS outputs and exit statuses were independently rechecked before curation. Native Windows/macOS/WPF behavior and the remaining Dispatcher API remain unverified. No WebBrowser/Servo code was developed or modified.

## Review records

- [Published B baseline observations](records/baseline-b/retention-observer.json), [candidate ownership and clock observations](records/candidate/retention-observer.json), [candidate layout and NRT](records/candidate/observer-shape.json), and [zero-allocation getter](records/candidate/observer-getter.json).
- [WindowsBase result/lifetime rows](records/candidate/windowsbase-summary.json), [presentation lifetime rows](records/candidate/presentation-summary.json), and [Skia summary](records/candidate/skia-summary.json).
- [Public declaration comparisons](records/candidate/scoped-result-declarations.json), [dedicated metadata](records/candidate/public-metadata.json), [existing metadata comparison exit](records/candidate/existing-public-metadata-difference.exit), and [exact public XML](records/inputs/public-xml.txt).
- [Genuine caller before](records/baseline-b/genuine-base-result.json) and [after](records/candidate/genuine-base-result-rechecked.json), [SDK source before](records/baseline-b/source-sdk-build001.txt) and [after](records/candidate/source-sdk-build001.txt), and [SDK caller execution](records/candidate/source-sdk-runtime.json).
- [Candidate products](records/candidate/products.sha256), [product sources](records/provenance/candidate-source001.sha256), [test/fixture sources](records/provenance/candidate-actors-source003.sha256), and [environment](records/provenance/dotnet-info.txt). Runtime ledgers are relative to their named runtime directory; source ledgers are relative to the worktree. Absolute artifact paths in frozen receipts identify the original executions.

`SHA256SUMS` covers this report and every curated record. The original raw files, exact binaries, and execution scripts remain under the ignored artifact root; they were not rewritten to shorten paths or conceal earlier failed attempts.
