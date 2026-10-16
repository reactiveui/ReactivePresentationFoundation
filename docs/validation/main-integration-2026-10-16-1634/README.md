# Focused main integration verification — 2026-10-16 16:34 UTC

The focused verification completed at **16:34:12 UTC** with **12/12 selected tests passing** (six ValueSerializer context-authority tests and six automation enum tests), **18 accepted fresh ordinary caller entries**, and **100% changed executable coverage: 2/2 lines and 8/8 branches**. [verification-receipt.json](records/verification-receipt.json) records the completed result.

The source comparison is merge `71524e04` against its first parent (`71524e04^1`). This receipt covers the new-to-branch upstream changes to the two context-bearing ValueSerializer wrappers and six automation enum declarations: AutomationControlType, AutomationEvents, AutomationHeadingLevel, AutomationLiveSetting, AutomationOrientation, and PatternInterface. The wrappers consult the supplied context before the context-free fallback validates a null type/property identity. Enum declarations have no executable coverage denominator; their metadata and ordinary caller contracts are checked separately.

This is a focused post-merge check, distinct from the [16:20 hourly regression](../hourly-regression-2026-10-16-1620/README.md), whose 2,813 passing tests used pre-merge binaries. No full suite or sample was rerun here. These results do not validate every merged change, the unbuilt dirty Set/Name attribute work, or native UI execution. The hourly cadence still permits the next existing full-suite/sample execution no earlier than **17:20:47 UTC**.

## Executed composition and source provenance

[frozen-producer-inputs.json](records/frozen-producer-inputs.json) preserves exact copied producer DLL/PDB/XML hashes and original paths. The retained product DLL identities include:

| Product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `d7b569ab0f84bfa20014c1619f0b5964420d519c91c44dbdfa967e7e817f11b5` |
| System.Xaml.dll | `758743fd416657e20ff85b4d92bf166b20d2aadc9c7978ff3c0c7a9b00d13753` |
| PresentationCore.dll | `49517245629af17b3f7cf2e273aba36bd36a119e934b71d84d940d1b8588b966` |
| PresentationFramework.dll | `5b81bd9a3b89cd54ce7c9235029536fd1b6f89f9c7c76692fecb6ad197b2913f` |

These are immutable historical execution inputs, not a claim about later contents of mutable producer output directories or a clean rebuild of all source at merge HEAD. [prepared-scope.json](records/prepared-scope.json) identifies selected source/test/caller hashes and filters; [source-postguards.json](records/source-postguards.json) confirms those tracked source inputs remained unchanged during verification. Its preparation status predates execution; the completed receipt supplies the final status. [current-compiler-inputs.json](records/current-compiler-inputs.json) records compiler source hashes and the isolated executed compiler DLL.

The WindowsBase and PresentationFramework test consumers, genuine-reference callers, isolated current compiler, and final actual-SDK callers built with project-reference builds disabled and finished with zero warnings/errors. These are consumer/compiler builds against the frozen composition, not a synchronized product rebuild. [build-history.json](records/build-history.json) retains relevant build logs, including failed attempts.

## Test, coverage, and caller evidence

[selected-test-results.json](records/selected-test-results.json) retains individual TRX outcomes; [test-summaries.json](records/test-summaries.json) records original TRX hashes and counters. The six context tests cover authoritative nullable overrides, fallback null validation, original exception identity, bounded ordinary reentry, and attribute/fallback precedence.

[coverage-receipt.json](records/coverage-receipt.json) binds the collector report to ValueSerializer source hash `4019b4368b952d1efad91af32ef812c1ad9896c7b5d403387f8baf4141bcecf3`. Its gate selects executable lines 26 and 44 only, each with four covered branches, exceeding the 98% minimum. The retained [compressed Cobertura report](records/coverage.cobertura.xml.gz) decompresses to the report whose SHA-256 is recorded in the receipt. This percentage describes those changed executable lines, not the whole assembly or enum declarations.

Seven context entries (Control, NullTypeOverride, NullPropertyOverride, NonnullFallback, OriginalThrow, BoundedReentry, Run) ran through each of the genuine-reference and actual source-SDK callers. Two enum entries (Control, AllEnums) ran through each caller form. All 18 accepted entries returned marker **31**, passed with no application error or observer failures, and preserved fixture hashes. [host-summaries.json](records/host-summaries.json) records each exact private owner path/hash; [host-receipts.json](records/host-receipts.json) retains full actor observations, including the original rejected owner expectation. Context owners match the frozen System.Xaml hash; enum AllEnums owners match PresentationCore. The genuine enum Control uses WindowsBase, while the ordinary SDK Control binds directly to RPF.WindowsBase.

The portable observer source is `validation/DecoratorRecovery/PortableHost/Program.cs`, compiled through `validation/ParityContinuation/PortableHost/PortableHost.csproj`. The command records in [caller-runs-initial.json](records/caller-runs-initial.json) and [context-sdk-runs.json](records/context-sdk-runs.json), plus full host receipts, distinguish source fixtures from the actual loaded owners. Original per-entry artifacts remain under `artifacts/main-integration-verify-v3/hosts/`.

[runtime-postguards.json](records/runtime-postguards.json) reports no changes to existing caller, WindowsBase, or PresentationFramework runtime files. Only the two newly built SDK caller DLLs were added to the caller runtime. Selected before/after runtime manifests are retained alongside it.

## Failed attempts and limits

Initial SDK attempts and their retries used two independently preserved stale compiler outputs accepting three arguments, while the current compiler source accepts four. An isolated current-source compiler was built and used without repository edits or suppression. The first context SDK attempt with that compiler exited 1 with no compiler diagnostic and an incomplete log; a separate new-artifact retry passed with zero warnings/errors. The incomplete attempt is not counted as a pass or attributed to a product bug.

The initial enum SDK Control observation requested WindowsBase, returned marker 31 without an application error, but failed the owner's expectation because its actual ordinary SDK binding was RPF.WindowsBase. The corrected expectation replay passed against the exact private RPF.WindowsBase path/hash. Both observations remain retained; the 18 accepted entries include only the successful replay for that SDK Control entry. These setup and expectation failures do not establish product defects.

[records.sha256](records.sha256) hashes the selected compact JSON records and compressed coverage report. Full original logs, TRX, runtimes, and build outputs remain in ignored `artifacts/main-integration-verify-v3/`; no binaries or HTML reports are copied into this documentation. Preparing this receipt performed no build, test, sample execution, source modification, or commit.
