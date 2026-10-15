# Scoped assembly-owner compatibility

The [published Style/UIElementCollection integration supplement](current-parent/README.md) records the fresh current-parent ownership gate. The original ddc0752 results and snapshots below remain historical, with their original scope and hashes.

The unchanged genuine-WPF-reference fixture now passes all **11 assembly-owner probes** and **9 existing-member probes**. Its remaining `UsePropertyPath` probe reports `MissingMethodException` for `.ctor(string, object[])`, replacing its baseline `TypeLoadException`. The identical baseline RPF-compiled control binary passes all **21** cases against the repaired closure. These results cover the exercised type loads and members, not complete type or behavioral compatibility.

Five clipboard/data types now compile into their canonical **PresentationCore** assembly. The six existing source files, including the additive `IClipboardBackend` extension, remain byte-identical at their existing paths: PresentationCore links them as compile inputs and PresentationFramework excludes them. PresentationFramework forwards all six types back to PresentationCore to preserve older RPF binary references. This avoids the PresentationCore-to-PresentationFramework project cycle that a forward alone would create.

PresentationFramework also forwards `Thickness`, `CornerRadius` and `PropertyPath` to RPF.WindowsBase and the open generic routed-property event args/handler to PresentationCore. The WindowsBase facade forwards `Key` to PresentationCore and references that project. The existing compatibility test retains exact facade-surface equality, with canonical Key added to its expected set.

| Strict fresh managed gate | Passed | Failed / skipped |
| --- | ---: | ---: |
| Presentation | 1,118 | 0 / 0 |
| WindowsBase | 117 | 0 / 0 |
| Binary compatibility | 10 | 0 / 0 |
| SDK/compiler | 289 | 0 / 0 |

All successful builds report zero warnings/errors with repository analyzers intact. Product dependencies were rebuilt coherently from source based on `ddc07526f7a73263c346ac664e1a8f1bca56da24`; no old managed product binaries were substituted. Five final closure audits confirm the readonly `DependencyProperty.UnsetValue` field and zero `get_UnsetValue` references.

The metadata-only audit confirms all eleven original WPF owner scopes resolve through definitions or explicit forwards. All 443 accessible candidate declaration records become byte-identical to the sealed baseline after removing assembly-owner labels; signatures, bases, interfaces and type shapes remain unchanged within the decoder's recorded scope. Assembly identities, TypeRef scopes, source/assembly hashes and forwards accompany the proof. No Microsoft implementation bodies were examined.

Large proof files and both original fixture binaries are retained as lossless gzip/base64 text archives. `archives.json` records encoded and original SHA-256/byte counts; the [published C# restore helper](../../wpf-supporting-api-inventory/RestoreInventory.cs) restored all ten archives with exact original hashes. Raw originals remain in the frozen local artifact. The baseline and current declaration projection is `jq -s 'map(del(.assembly,.rawAssembly)) | sort_by(.fullName)'` over the respective candidate declaration JSONL snapshots; their exact equal hashes are recorded in `declaration-preservation.sha256`.

To control memory, the SDK build used the official `CopyLocalRuntimeTargetAssets=false` property. After the last build, five Linux-x64 third-party native assets totaling 18,330,749 bytes were copied from the pinned NuGet packages into the SDK runtime paths, verified by SHA-256 and `cmp`, and made read-only. They are separate files, with no writable aliases to package caches or historical closures. Source and destination hashes/modes remained unchanged after execution. No foreign-RID bundle was copied and no Rust/native engine build or native clipboard transport execution is claimed.

Known limits remain explicit. `PropertyPath(string, object[])` is absent; forwarding does not supply it. Thickness and CornerRadius still have init-only setters rather than the ordinary WPF setters. Clipboard/data APIs retain their existing member/behavior gaps; loading Clipboard in this fixture performs no OS clipboard operation. Linux-x64 .NET 10 is the executed platform.

The source slice is five product paths plus one existing test, with exact preimages, source hashes and forward/inverse proofs in the source manifest. Original baselines and failed attempts remain retained. The first mistaken clipboard destination proposal failed five CS0234 errors; the corrected compilation then required ordinary analyzer name-shortening. The compatibility test initially rejected the additional Key forward until its exact expected set was corrected. One SDK run was stopped with 143 after a native asset path-join setup error; the corrected read-only native closure passed all 289 tests.

The original inventory baseline remains independent. This guide's first README insertion targeted published parent `96209e461ec86728ff9cdd4d40dc141cc710ecb2`; the current publication preserves the later Style, UIAdd and supporting-inventory text. The table above remains scoped to ddc0752. Read-only intersection found no product-path conflicts: Style's PC/PF projects and the six clipboard source files match these preimages. Style adds a WindowsBase IVT prerequisite. Publishing ownership changes the PC compile inputs and invalidates Style's earlier PC-reuse proof; the linked supplement therefore rebuilds the complete current managed product chain freshly.
