# Handover

State of the WPF 11.0.0 parity work when the previous agent stopped. Read `AGENTS.md` first; this
file adds what changed since and what is in flight. The single list of work is
`docs/missing-api-by-assembly.md`, including its "Work status of the remaining entries" section
(open code work: 39 entries / 122 items; needs a Windows or macOS host: 25; awaiting verification
only: 47, as of commit `85ad04cc`; the forwards commit below also takes WindowsBase and System.Xaml
to 0 differences).

## Goal in force

Complete WPF API parity for RPF with Native AOT C# where possible, cross platform (Windows, Linux,
macOS), optimised, with reactive properties and events. Commit to `main` after each feature.

## Landed on main this session

`bind3`, `flow5`, `bench1`, `fixedtext3`, `shell7`, `perf1`, the work-status split, members1/2
corrections, `docs/shell-integration.md`, `imaging4` (`85ad04cc`), and forwards1 (`0f2c0471`, nine
`System.Security.Permissions` type forwards).

forwards1 was verified on Linux with its own tests (4/4) and the API check (`differences=0`). The
whole-suite run (`WindowsBase.Tests`, `Sdk.Tests`, `Presentation.Tests`, then net10.0 source builds)
was still running and has not been read. Re-run it, and build `tools/InspectPackages.cs`, which was
edited but never compiled.

## Unmerged agent work (pushed as `handover/*` branches)

Each branch holds one commit, "wip: unverified work in progress", on top of an older main. Nothing on
these branches was verified end to end. Merge with `git merge --no-commit origin/handover/<name>` or
cherry-pick, resolve conflicts, build with analyzers on, run the affected suites, update the
inventory in the same commit, then commit with a Conventional Commits message.

| Branch | Content | Notes |
| --- | --- | --- |
| `handover/imetsf2` | Windows TSF text store and IME read-back (re-applies a parked patch) | Agent report: builds clean with analyzers on (net11.0 and net10.0); focused Platform, Windows, Linux and Presentation IME tests pass against fakes; never run on Windows, macOS code not compiled. Whole suites not run. Check the pre-existing `EventHandler<T>` SuppressMessage pair in `InputMethod.cs`. The owner approved a justified `SuppressMessage` for SST1472 on the two text-input thunks only. No other suppression. |
| `handover/sig1` | Managed AOT-safe XMLDSig for `System.IO.Packaging` | Replaces the `SignatureXmlSupport` guard. The owner chose AOT-safe signing. |
| `handover/xamlns1` | Registered XAML namespace manifests when trimmed or AOT, five IL4000 findings, leftover System.Xaml/WindowsBase AOT findings | Owner chose "require manifests when trimmed". Import `build/NativeAotAnalysis.props` only where findings are clear. |
| `handover/misc8` | MultiBinding, DataGrid, InkCanvas, BamlLocalizer, SpellCheck, AutomationInteropProvider, InputMethod leftovers | The agent had reported waiting on background work. |
| `handover/flowdocs6` | List, Table, FlowDocument, Floater, Figure, BlockUIContainer, RichTextBox leftovers | Based on `daf8cce1`. |
| `handover/imaging5` | `EncryptedPackageEnvelope`, `ColorConvertedBitmapExtension` | INCOMPLETE: nothing was compiled; FtpDownload analyzer fixes were not rebuilt. |

## Remaining open code work (not assigned)

BitmapDecoder decoder-level metadata, thumbnails and WMP contexts; `WmpBitmapEncoder` (the JPEG XR
spec could not be obtained); DragDrop leftovers; TextFormatter, FormattedText and GlyphRun
leftovers; HwndHost and HwndSource; DocumentReference and the FixedDocument model
(`FixedPageStructure` and related); remaining Fonts/GlyphTypeface items; PageContent ICC
approximation. `OpenFolderDialog` is excluded: the file and folder dialog files are off limits.
Entries listed as needing a Windows or macOS host cannot be finished on Linux.

## Owner decisions already made

- Inventory: the table is split into open code work, needs a host, awaiting verification, owner decision.
- SST1472: suppress on the two TSF text-input thunks only, with a justification.
- TaskbarItemInfo and JumpList: documented no-ops on Linux and macOS, no extra surface (see `docs/shell-integration.md`).
- Package signing under AOT: replace with AOT-safe managed signing.
- XAML namespaces: require manifests when trimmed.

## Later passes

1. Verification and optimisation per `AGENTS.md`: BenchmarkDotNet on net10.0 and net11.0 against a
   baseline (`--inProcess`, since BenchmarkDotNet 0.15.8 has no net11.0 moniker; one parameter
   combination per process for `ThemeModeKeyFilterBenchmarks`), and EventPipe GcVerbose allocation
   audits. Hot spots perf1 found and left unfixed: MultiBinding child `TryCollectErrors` list and
   per-child closure; `ResourceStyleSelectionCache` unsized list and per-`InheritanceContextChanged`
   binding re-creation in FindAncestor re-resolve; ColorConvertedBitmap ICC profile re-parse per
   conversion; HTML text tree `ValuePublicationPhase` and certificate per element; the 0-element
   theme switch (670-730 us, 270 KB).
2. Native AOT pass: clear the remaining trim/AOT analyzer findings (362 at last count), then set
   `IsAotCompatible`.

## Working rules that bit before

- Environment: `export PATH=/root/.dotnet-sdk-ga:$PATH DOTNET_ROOT=/root/.dotnet-sdk-ga DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1`.
- Run one build or test job at a time. Build `-f net11.0 -c Release`, run the test dll directly, and delete `bin/obj` of test projects afterwards (disk).
- Commit messages: Conventional Commits, lines of 72 characters or fewer, no AI attribution, no trailers, no session links. State which platforms were verified.
- Analyzer rules that cost cycles: SST1442 (10 branches), SST1443, SST1523 (60 lines), SST1471, SST1498, SST1521 (200 chars), PSH1117, SST1215, SST1440, SST2202, SST1197, PAS0001/PAS0003 (PublicAPI baselines), IL4000, SST1472. Fix in code; do not suppress without asking.
- No LINQ or regex in production code, TUnit assertions only, composition over inheritance, no Python or Node.
- Inventory edits: replace one entry at a time; a `grep` pattern starting with `- ` needs `grep -F -e`. Recount the work-status table in the same commit.

## Known failures on main (not regressions)

Presentation `StreamsAndSaveProbesDoNotTruncateUntilOpenFile`; Wpf.Skia
`FormattingAndWrappedHitTestingAgree` and `ReferencedAssemblyLoadsAndHonorsVersions`; flakes
`UnprocessedQueueDoesNotRetainClientsAndPrunesOnlyOnOwner(True/False)`,
`HttpSettingsAreStoredAndTheBodyIsRefused`, Ribbon `TheKeyTipUsesTheSystemColorsUnderHighContrast`.

Last whole-suite counts (net11.0, Linux): Presentation 19,989 (131 skipped); Media 4,575; Wpf.Skia
1,346; Themes 232; Ribbon 808; Wayland 255; Platform.Linux 133.
