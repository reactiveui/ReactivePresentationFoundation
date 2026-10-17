# Dashboard external report triage V1510

## Evidence reviewed

- Report ref: `refs/remotes/origin/CP_dashboard-runtime-reports` at `9bb6fe8c42a4ee9d4bb6a78129ae37e5b9ddc794`.
- Report: `docs/runtime-issues/LiveTestingErrors.md`, read directly from that ref.
- Latest report's frozen source: `8ca5b2130fb2fb8ab3fc66691769a30bd55aa296` (distinct from the report commit).
- Windows run: `upstream-20261017-8ca5b213-win`; Linux run: `upstream-20261017-8ca5b213-linux`.
- Local HEAD during the initial comparison: `e48d4809ee2912bc5429901d81834f87b95a852c`.

The report identifies 56 distinct analyzer errors: 10 in CollectionRegisteringEventArgsTests, 15 in GroupDescriptionSelectorCallbackTests, 15 in UpdateSourceExceptionFilterCallbackTests, and 16 in DependencyPropertyNameRegistryTests. Linux repeats these across four target frameworks (224 errors). Windows reports 104 analyzer events plus three missing pinned-reference input events (107 errors). These are external report results, not fresh local verification.

## Source disposition

`f8a42ce8d2139b7622c40f08eff301db1ce8d45b` (`test(data): fix contract test analyzer failures`) already changes the three reported Presentation test files. Their worktree content at comparison matched that commit, so this task does not edit them. That commit also changes FilterEventHandlerTests, which is outside the report's four-file failure list. The focused WindowsBase verification below does not locally verify those Presentation files.

`tests/RPF.WindowsBase.Tests/DependencyPropertyNameRegistryTests.cs` was unchanged between the frozen source and the initial local HEAD. Its final repair:

- Exposes its eight documented nested owner fixtures so type-only use does not trigger CA1812; this preserves the lazy-initialization test without constructing its owner types.
- Retains six explicit discard assignments on registration/owner calls. Their initial removal produced SST2221 diagnostics, so all six were restored.
- Defines five string constants for repeated registration names and the derived initialization marker, addressing SST1486.
- Marks four noncapturing assertion lambdas `static`, addressing PSH1000.
- Uses target-typed PropertyMetadata creation.
- Moves the deliberately thrown initializer exception to a helper called by the static constructor, preserving the observed TypeInitializationException contract.

No analyzer suppression or assertion removal is introduced.

## Local verification evidence

Root verification in the recovery checkout retained the [first build log](records/windowsbase-tests-first.log): 15 diagnostics (six SST2221, five SST1486, and four PSH1000). These describe the intermediate repair, not the final source.

After restoring the discards and adding the constants and static lambdas, the Release `net10.0` WindowsBase test-project build passed with zero warnings and zero errors in 41.87 seconds; see the [second build log](records/windowsbase-tests-second.log). The log records SDK `11.0.100-rc.2.26504.105` and the preview-SDK informational message.

The focused registry launcher then ran the `net10.0` test assembly on actual .NET `10.0.13`: total 5, succeeded 5, failed 0, skipped 0. This includes the lazy-initialization and initializer-failure assertions. See the [test output](records/registry-focused-launcher/stdout.log), [stderr](records/registry-focused-launcher/stderr.log), and [launcher receipt](records/registry-focused-launcher/receipt.json); the receipt records exit code 0 and no timeout. Retained plain logs, JSON receipts, and hash pins provide the evidence without a large archive.

## Verification remaining

This focused local success does not resolve the full external compilation report. Enforced-analyzer Release builds across all reported target frameworks and local verification of the three upstream Presentation test files remain open, as does a full solution test run.

Windows additionally needs its pinned `Microsoft.WindowsDesktop.App.Ref` inputs for versions `8.0.32` and `10.0.13`, followed by a complete fresh SDK pack and dashboard probe. The older Windows clipboard failure remains open in the report and was not reached by its latest Windows run. The latest Linux dashboard smoke probe passed externally despite the failed full solution build; that does not establish a passing full solution test suite.
