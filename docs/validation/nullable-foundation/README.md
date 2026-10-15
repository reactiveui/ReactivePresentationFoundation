# Nullable foundation compatibility evidence

Parent `e6d6bb08bc4c9cd5a0e8641e0771067570da6570` supplies the preserved resource-hook runtime, PF `ac78cdf8f84d030a1307f5b961cd41549666fc81042c54de49e700b8813a6ef8`. The isolated corrected closure rebuilds System.Xaml, RPF.WindowsBase, PresentationCore, WindowsBase facade and PresentationFramework strictly, retaining the exact Core family. Candidate PF is `c199f5b268aa89f7cbf5bc798b250efe88c5eeddeaadcfd14159752e438718aa`. All six DLL/PDB/XML families are guarded. This worker snapshot predates later getter, namescope, binding and other main-branch features; root integration must preserve them and rebuild a coherent current runtime.

## Source and declaration gates

The original physically unchanged source `Shared/Caller.cs` is SHA256 `b1a2305659a7cf245309aeb93f70e68bb56b2cd5701907f0ab6fa85ef5a399f9`. It compiles against genuine WPF 10.0.13 with zero warnings/errors (1.44 s), fails against preserved RPF with eight nullable diagnostics, and compiles against the corrected candidate with zero warnings/errors (12.98 s). The separate derived-slot source was also frozen before edits: genuine compilation passes (1.71 s), preserved RPF reports ten nullable-return override diagnostics, and corrected compilation passes (8.73 s). Both projects include the identical physical source files with nullable analysis and warnings-as-errors enabled. No warning is disabled or suppressed.

The selected metadata inspector reads public/protected declarations through MetadataLoadContext, never Microsoft implementation bodies or target assembly execution-loading. All 17 selected rows differ on baseline nullable states; all 17 match the reference after correction. An inherited candidate slot is allowed and recorded; this is not declared-placement or whole-type certification.

The existing supporting metadata scanner compares all accessible RPF declarations, including candidate-only extensions. Its baseline and candidate snapshots cover 460 types and are byte-identical; nullable custom attributes are intentionally outside that scanner's comparison and are inspected separately above. Exact hashes and guarded input manifests are retained. Its historical summary wording refers to four assemblies despite the expanded reference manifest; no such summary is used as the scope authority here.

The Roslyn body check compares 268 own-source method/accessor bodies and initializer token sequences in 11 edited product files. All match exactly, ignoring trivia and directives. Declaration contexts restore annotations before bodies and never disable warnings. Private/internal annotations and all runtime checks remain intact. This check does not assert byte-identical IL.

## Linux runtime regression gates

The preserved, unchanged test actors run over copies of the entire coherent corrected 18-product closure:

| Actor | Passed | Failed/skipped | Duration |
| --- | ---: | ---: | ---: |
| Presentation | 1,457 | 0 / 0 | 9.400 s |
| WindowsBase | 137 | 0 / 0 | 1.761 s |
| Skia rendering | 159 | 0 / 0 | 2.965 s |
| **Total** | **1,753** | **0 / 0** | |

These are retained actor replays, not freshly compiled or additional unique test cases. The Presentation actor is the exact resource-hook baseline; the WindowsBase and Skia actors come from the previously validated extensibility gates. Actor identities, product manifests and raw logs are retained. The products were rebuilt coherently; only Core's exact unchanged three files are retained. Before/after caller fixtures are fresh strict compilations and test the changed annotation contract directly.

No runtime code or optimization is added. Rendering, allocation/lifetime and thread behavior is guarded by the relevant existing suites and body preservation. No native WPF performance comparison or Windows/macOS runtime certification is claimed. Twenty-nine sealed concrete factory override annotations and broader interface/caller risks remain outside this bounded repair. IValueConverter, RelativeSource, NameScope and browser/Servo are not modified here.

Reproduction: [C# fixtures and inspection tool](../../../validation/NullableFoundationContracts/README.md). User-facing scope: [nullable WPF contracts](../../nullable-wpf-contracts.md).

## Final integrated publication gate

The records above describe the earlier isolated worker snapshot. The [current root integration](root/README.md) is built from main parent `b4a7c07f4d38c0ba2547a74a67a43179566e292f`, preserves subsequent features and the actual AngleSharp 1.8.5 dependency, and passes 1,795 current Linux tests. Its independent review covers 464 current CLR type projections, with the same 17 selected nullable rows and 268 unchanged body/initializer entries. These epochs and their test counts are distinct; historical worker results are not relabeled as current execution.
