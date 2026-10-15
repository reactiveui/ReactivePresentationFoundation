# DependencyObject call annotations: independent root checks

This compares the frozen current callback root products with the new root build
at parent `e0397636f1ecd22e484179ab8d319c31369ca318`. It applies 16 narrow
annotation boundaries in six files to existing DependencyObject calls and the
Freezable, FrameworkElement, FrameworkContentElement and TextElement overrides.
Warnings and body/private nullable analysis remain enabled. The
[isolated worker's 849/950 evidence](../dependency-object-nullable-calls/README.md)
is historical; its full baseline is not substituted for these current products.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase | `778a45b549a47dfca7e9f60a5e97b042479038f16ae57d17e6137af5bf8a96ab` |
| WindowsBase facade | `02d9f5640dcc053deb8aaf3f1e7f5f077d1f8898f8924c2484aff1f86e68c8f6` |
| PresentationCore | `783a988fd2686bf6cbb9c930c7adad69bda30a83f18cdd9c7d530cd2ef6445d4` |
| PresentationFramework | `3f7c00abbe0ce23322698573970635daea9f51687aed8066c8726fe4478271ef` |

The actual before products are the published callback closure: WindowsBase
`e00f9947…`, facade `4ed09fa1…`, PresentationCore `6ff3730a…` and
PresentationFramework `ff3282be…`. Both complete 18-file DLL/PDB/XML manifests
are checked. Core and System.Xaml remain unchanged.

The immutable genuine WPF-reference caller is
`f577450b65d5ad6f00b4f1509f0c228ad8ddc911992b584450d5c5157156baf6`.
Its real `Observe()` returns true before and after. The fresh actual RPF SDK
caller is `40fc1876a0690859ab652d2f40a6354cd0a0a39d44fb1764c6ce5e1d4a941ca7`;
it returns true after the repair. The shared physical source remains
`ce709fd12f021d1885209af60c64db88962ef84860ce7e0322c1f7fcc7cf7c06`.
Its strict SDK build passes with zero warnings/errors in 3.67 seconds, using the
real SDK imports and six explicit CandidateRuntimeDirectory references.

The original unchanged bool observer is retained for these three runs. A small
new BCL-only bool/owner host supplements it, building with zero warnings/errors
in 3.18 seconds. It invokes the same actual `Observe()` rather than inventing a
marker, records unchanged caller bytes and every loaded actor path/hash/private
context, and verifies the actual FrameworkElement-to-DependencyObject owner and
facade forwarding. Actual WindowsBase, PresentationCore and
PresentationFramework owners are recorded for both current callers. All three
supplemental contexts pass; all original and supplemental process exits are 0.

The runtime observation uses valid identifiers, real local values/defaults,
wrappers and descriptor/sealing/enumeration/serialization controls. Nullable
identifier forwarding and literal-null fixture methods are compile-admission
probes, not assertions that null identifiers are valid at runtime. WPF's
oblivious annotations do not promise a nonnull returned value or permit an
invalid identifier. Runtime validation remains unchanged.

The fresh [metadata and preservation results](results/) are explicitly checked:

| Current independent gate | Result |
| --- | --- |
| Nullable states across eight static target types | 192 positions: 104 mismatches before, 0 after |
| Resolved before/after type/method CLR shape and semantic attributes | 96 method views across eight types unchanged |
| Own source bodies/initializers across six files | 336 entries unchanged, no additions |
| Own complete field declaration tokens in those source files | 65 unchanged |
| Own emitted IL on five affected declaring types | 439 methods/constructors unchanged, no additions |

Inherited positions/views are deliberately repeated. These are not counts of
192 distinct public APIs. The shape gate removes only Nullable/NullableContext
compiler carriers and the separately compared effective nullable states; names,
types, slots, implementation flags and nonnullable semantic attributes remain
included. It preserves existing RPF virtual-slot differences from WPF rather
than claiming those differences are canonical. The raw metadata remains present.
The diagnostic Compare tool itself exits 0 when reporting mismatches, so the
[explicit count assertions](assert-counts.sh.txt) inspect its JSON, including
the intentional before count of 104.

The emitted-IL reader examines only these five own RPF types, resolving metadata
operands symbolically and retaining locals, maximum stack and exception regions.
It does not inspect Microsoft bodies or certify every assembly method. Source
proofs include fields of all accessibilities; 65 is a declaration count, not
65 per-instance fields. Source preimages came from the committed e039 parent;
post-edit source and all producer inputs are hash-recorded. No runtime algorithm,
new field, caller assertion, test source or execution optimization is introduced.
No microbenchmark is needed or reported for this annotation-only repair.

[Guards](guards/) pass before/after for all 18 current products, 534 selected
managed/schema/template producer inputs, both entire 66-file private runtimes,
two callers, 48 diagnostic tool/source files, five SDK/source inputs and the
new host's four source/five output files. Runtime copies have distinct inodes.
Four prior source controls separately preserve DispatcherOperation and the
canonical CoerceValueCallback, PropertyChangedCallback and ValidateValueCallback
files. Their changed containing assembly hashes are expected; the controls
are source comparisons, not claims of unchanged complete DLL bytes.

The orchestrator separately replays the unchanged 203 WindowsBase, 1,488
Presentation and 159 Skia actors over these products: all 1,850 pass, zero
failures/skips, each process exits 0 at parallelism 2. Those are
[current root regression records](../dependency-object-nullable-root/README.md),
not repeated or added to the independent case count. The historical worker's
25 compiler errors/fresh serial suites remain separate evidence. No current
before-SDK recompilation is claimed here; current before metadata and genuine
runtime observations use the actual callback baseline.

The [existing published fixture/observer](../../../validation/DependencyObjectNullableCalls/README.md)
remains the reusable source-admission check. The additional [tool sources](tools/)
are included as text because their diagnostic implementations were previously
only hash-referenced in ignored worker artifacts. Restore ordinary source/project
names in isolated directories. Reference-pack and Roslyn/MetadataLoadContext
paths identify the recorded toolchain and can be adjusted to the same installed
public inputs. Diagnostic tool analyzer settings are separate from the strict
application/product settings. The existing original observer is linked rather
than duplicated. All reused executables are guarded; no product or large tool
build was performed by this reviewer.

`run-current.sh.txt` documents the actual historical staging and committed parent
used for preimages. The summary, raw outputs and explicit assertions distinguish
source compilation from runtime null-argument behavior. Native Windows/macOS,
full WPF parity, CPU optimization and browser behavior remain outside this
bounded Linux result. Signing Python and Rust are unchanged. `files.sha256`
covers every payload relative to this directory, excluding itself; runtime
binaries and multi-megabyte test reports are not redistributed.
