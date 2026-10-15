# Dispatcher allocation optimization: current integration

This private implementation change follows the separately committed canonical
Dispatcher API. It makes the registration gate lazy when a token cannot cancel.
The gate is published before registration can invoke cancellation synchronously;
cancellable operations retain synchronized registration and terminal cleanup.
No public declarations or instance fields are added.

The fixed C# workload saves **40 bytes per default-token operation**: cached
Action208→168 B and cached Func&lt;int&gt;240→200 B. The
[independent allocation/metadata/caller bundle](../dispatcher-optimization-root-independent/README.md)
retains the exact before/after implementations, actor hashes, totals, exits and
limits. Its c2/B002 evidence remains frozen; it is not relabeled as execution
against the later Application changes. No native WPF speed ranking is claimed.

## Final source epoch

Final003 integrates over parent
`849136e1f68f0d449ba5ef2bf0a0d914881d6fa2`, preserving the coauthor's
Application activation changes, DispatcherLifetime facade forwarder and Build/SDK
test fixes. Its only product-source change is the published `optimization.patch`.
PresentationFramework and its affected test actor are rebuilt normally with
zero warnings/errors; retained WindowsBase/facade builds also have zero
warnings/errors. Core, System.Xaml and PresentationCore remain unchanged.

| Final product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `9279d7fca2cb6013604deb4bfc7d3bd0d5cd76ebd9887f142c2954c613473e63` |
| WindowsBase.dll facade | `44cb4809867e6558f623040a9b4a304b1ecd08ac025c6f966f76dde6e1d025eb` |
| PresentationFramework.dll | `f3aebe8773cb8be6430698d507e612a1ae844864a6d71776300f180bedad8b7a` |

WindowsBase and facade bytes match the frozen B002 implementation. Therefore the
valid implementation-specific allocation and public metadata comparisons are
retained, rather than described as new measurements. The new
[application integration observer](../dispatcher-optimization-application-integration/README.md)
checks unchanged callers against the final003 closure separately.

## Linux regression results

| Actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase, retained identical actor | 203 | 0 / 0 |
| Presentation, freshly rebuilt at849 | 1,488 | 0 / 0 |
| Skia, retained identical actor | 159 | 0 / 0 |
| **Total** | **1,850** | **0 / 0** |

Each process exits0. Tests run with maximum parallelism2. Logs, raw TRX hashes
and counters, exact actor hashes, 18 DLL/PDB/XML hashes and selected producer
hashes accompany this record. Complete local runtime ledgers verify all runtime
files after execution; candidate products are copied independently of hardlinked
dependencies. The ledgers' hashes are published, while the full reports and
runtimes remain local artifacts.

The selected producer ledger covers519 managed source/project inputs and three
schema/generator/target inputs. It is not a claim that templates are included in
those522 entries: all12 tracked schema/template files are pinned separately and
compared byte-for-byte with parent849 after the build. No template changed in
this section. Source and product guard checks pass; the source guard includes
all three changed Application producers. The two separate coauthor Build/SDK
files are also pinned.

`final003.sh.txt` records the actual build/staging/test commands for these frozen
local paths. `files.sha256` covers payloads relative to this directory, excluding
itself. The earlier203/1488/159 c2/B002 regression results remain separate local
artifacts referenced by the independent bundle; they are not added again to the
final003 total.

This does not complete Dispatcher APIs or certify WPF functional parity.
Native Windows/macOS execution, native wait/lifecycle edge policies and native
WPF performance comparison remain pending. Browser and native/Rust sources are
unchanged.

Before publication, main advanced to release-packaging revision `6827b1c`.
That change was pulled and preserved, including its README updates. All522
selected managed producer hashes still match the tested final003 inputs; no
six-family product source or schema/template changed in that pull. Its new
release tools and browser packaging are outside this feature's validation scope.
The final source-continuity check and publication-parent record accompany this
record; the849 and c2 runtime epochs above remain explicitly unchanged.
