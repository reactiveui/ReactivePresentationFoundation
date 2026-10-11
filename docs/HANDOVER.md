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

## Landed after the first handover

All verified on Linux only (not Windows, not macOS); their inventory entries are NOT yet updated.
The agents' replacement inventory text was kept in a handover notes folder that has since been removed
(recover it from Git history); apply it to `docs/missing-api-by-assembly.md`, then recompute the work-status table (`recount.pl` logic: counts
of the four lists).

- `9fc96e94` imetsf2: Windows TSF text store, IMM32 read-back, macOS input sources (macOS not compiled).
- `b9b2d16f` misc8: MultiBinding child parity, BamlLocalizer system keys, SpellCheck options, native window handle.
- `bc5f0343` flowdocs6: empty list boxes, table spans, sliced flow layout. Not done from that brief:
  BlockUIContainer text position, Floater, Figure, RichTextBox.
- sig1: managed XML signatures for packages. Eight IL2026/IL3050 findings remain in Packaging.
- forwards1 and the `System.Security.Permissions` forwards (`0f2c0471`).

## Unmerged agent work (pushed as `handover/*` branches)

| Branch | Content | Notes |
| --- | --- | --- |
| `handover/xamlns1` | Registered XAML namespace manifests when trimmed or AOT; WindowsBase and System.Xaml reach zero IL findings | Needs an owner decision before merging: it adds one `UnconditionalSuppressMessage("Trimming","IL4000")` on `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled` (the analyzer rejects every other guard shape the agent tried). It also removes the `RPF.XamlSchemaReflectionFallbackEnabled` switch and makes registered-only schema lookup apply wherever the general reflection switch is off, so other Presentation tests that turn it off may need namespace registration; the whole Presentation suite was not run. |
| `handover/imaging5` | `EncryptedPackageEnvelope`, `ColorConvertedBitmapExtension` | INCOMPLETE: nothing was compiled; FtpDownload analyzer fixes were not rebuilt. |

The `handover/imetsf2`, `handover/misc8`, `handover/flowdocs6` and `handover/sig1` branches are
superseded by the commits above and can be deleted.

Merge procedure for the rest: `git merge --no-commit origin/handover/<name>`, resolve conflicts, build
with analyzers on, run the affected suites, update the inventory, commit with a Conventional Commits
message. Other contributors push to `main` too: fetch and merge before pushing.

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

## Next wave (not started)

The weekly limit was reached right after six agents were launched, so none of them produced work. Their
task descriptions were kept in the removed handover notes folder (see Git history): `flowdocs7` (BlockUIContainer, Figure,
Floater, RichTextBox paste, List editing, FlowDocument), `fixeddoc1` (fixed document text model),
`aot2` (Native AOT analyzer pass, including the four Packaging IL2026/IL3050 findings that keep
`RPF.WindowsBase` from importing `build/NativeAotAnalysis.props`), `perf2` (measured fixes of the
perf1 hot spots), `interop1` (DragDrop, AutomationInteropProvider, HwndHost/HwndSource) and `imaging6`
(finish `handover/imaging5`, then decoder metadata). Local worktrees `.claude/worktrees/agent-*`
from that wave hold at most a few lines of work and can be deleted.

The owner approved the IL4000 suppression on `XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled`
(merged with xamlns1). The Packaging findings are a different rule (IL2026/IL3050): fix them in code,
and ask the owner before suppressing them.
