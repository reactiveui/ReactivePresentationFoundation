# Independent composed-root IsSealed review

This review covers feature B integrated over `45a514ca12f2056af776cbd9776a2cf9fc61fcf8`, after serialization feature A, descriptors and the other foundation corrections. It uses the actual eighteen-product root closure, including RPF.WindowsBase `af37ceb9b39164c2409798309de5eede07cf10e37913b330a98aeefcecc74b2c` and PresentationFramework `77ecc60f2db48d8fbb761193e025a18605079037a0ae0340d0e3312bdc6b812f`. Historical isolated worker results over 159 WindowsBase cases and earlier serialization 156/four-case actors are kept separate.

## Declaration, fields and source bodies

The actual property matches the pinned WPF 10.0.13 public reference declaration: readable, not writable, public nonvirtual `System.Boolean get_IsSealed()`, with no parameters. Its property/getter/return declarations have no semantic custom attributes in the pinned reference. The selected fourteen-record semantic audit, including the already-published serialization/descriptor declarations, now matches completely after separating compiler/tooling attributes and nullable encoding. Raw records remain available; this does not claim dynamic TypeDescriptor behavior or every WPF attribute.

The current baseline comparison uses the actual preceding root serialization products and source extracted from the baseline Git commit. All **12 declared DependencyObject instance fields** are unchanged. All **170 existing DependencyObject** and **64 existing Freezable** method/accessor body and initializer token entries match after excluding only the new IsSealed/IsSealedCore property expressions. The worker's historical 169 DependencyObject entries are not relabeled as the current result. This is a bounded own-source token comparison, not byte-identical generated IL.

The public getter delegates to a field-free internal core: ordinary DependencyObject returns false, and Freezable forwards to its existing IsFrozen query. That query uses the existing volatile publication token and completion flag. Thus it reports completed per-node state without adding a second flag, changing freeze/clone bodies or granting mutable writes on foreign threads. Source review confirms the descriptor getter and previous serialization/named-argument contracts remain present.

## Genuine and actual SDK callers

The original WPF-reference binary is frozen as `26842e809b7c163c4942ea9f0573a1795bb44201e5b59cb6ae71db89972b99b5`. The physical shared source remains `599b2ef21db9832e51d117e37aa1ba585a506dd7746ae9d1793a7e09af89c7a3`. Root freshly compiles that same source through the actual portable RPF SDK with zero warnings/errors in **7.52 seconds**. The actual new SDK DLL is `55e362f7ae538fb4b5037665073ed57579c0497edc4d54a3dc3d4af8f98670f3`; its six selected root references are recorded.

Both binaries return **31**, with process exit **0**, for each entry:

- ExistingFreeze
- OrdinaryAndFrozenState
- CloneStates
- FailedFreezeState
- ForeignFrozenState

These ten fresh-process probes use private candidate load contexts and explicitly confirm the actual FrameworkElement → DependencyObject implementation owner. Loaded WB/PF locations and hashes and fixture before/after hashes are recorded. They exercise completed freezing, mutable/frozen clone variants, feasibility refusal and a distinct-thread frozen query. Native Microsoft implementation assemblies are not executed.

Root separately freshly compiles/runs the seven added WindowsBase cases. They exercise all four frozen writer rules, mutable foreign-thread write rejection, reentrant preparation, child-before-parent publication and parent failure after a child has published. Current parent-run totals are **169 WindowsBase**, **1,488 retained Presentation** and **159 retained Skia** cases: **1,816**, zero failures/skips. These suites are not additional independent cases in this bundle.

## Allocation observations

The original frozen C# observer is `c7eaef70a835636ebb4374a26e9a7f23658991b6c11780e98ebe19bf48b93478`. It measures the unchanged genuine binary over the actual root closure:

| Warmed observation | Bytes per operation |
| --- | ---: |
| Ordinary DependencyObject construction | 120 |
| GetValue | 0 |
| Mutable IsSealed read | 0 |
| Frozen IsSealed read | 0 |
| Escaping allocation positive control | 4,120 |

Each case uses 128 warmups and 4,096 measured operations; same-thread and live-sink checks are true, and all process exits are zero. The ordinary observations agree with historical values, rather than constituting a fresh paired CPU comparison. The observer does not report GC collection counts. Elapsed ticks do not establish a performance ranking or native WPF equivalence.

## Guards and scope

Final checks pass all **18** product files, **517** frozen producer inputs, **69** original runtime/observer files and **67** SDK runtime files. Original caller/observer bytes, the actual SDK caller and shared source also pass guards. Metadata inspections use public reference declarations without reading Microsoft implementation bodies; the source-body comparison reads only own RPF source.

The [C# fixtures and tools](../../../../validation/DependencyObjectSealing/README.md) describe reproduction. The semantic inspector source is retained in the preceding [serialization review](../../dependency-property-serialization/root-independent/SemanticAttributeAudit.cs.txt). Full runtime copies and large reports stay in ignored `artifacts/dependency-object-sealing-independent`; original absolute receipt paths identify their inputs. `files.sha256` hashes every curated payload here except itself.

This is local Linux managed validation, without Windows/macOS runtime certification or a complete WPF parity claim. No browser/Rust source edits or GitHub Actions runs are part of this review.
