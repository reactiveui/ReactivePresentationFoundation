# Style.Setters compatibility validation

This slice makes the actual `Style.Setters` getter return `SetterBaseCollection`, implements the `SetterBase` hierarchy and collection, and seals the real style definition graph on explicit Seal or first consumption. It fixes the genuine precompiled `MissingMethodException` while enforcing observable mutation, validation and dispatcher behavior. It does not establish complete WPF Style compatibility. See the [functional guide](../../style-setters.md) for explicit gaps.

The isolated source baseline is `e9a0ebeab70528954660c48e919d759def790590`. No Microsoft implementation bodies were read. The audit uses PE public/protected declaration metadata and the captured public API documentation. Source and runtime work used C# and shell tooling; there is no Browser or Python change, hosted Action run, or native Windows execution.

## Final gates

The final PresentationFramework DLL is SHA-256 `51df5ad6494822c6d0f03ad299fdd6e1910b700e6a50f99fbdc3456e40b2252f`. Product, complete Presentation test assembly and portable host builds each passed with zero warnings and errors in receipts [041](raw/041-exact-getter-product-build.log), [042](raw/042-exact-getter-test-build.log), and [043](raw/043-exact-getter-host-build.log). Builds used a 512 MiB managed heap cap and one compiler process at a time.

| Gate | Actual final result | Receipt |
| --- | --- | --- |
| Selected public type/base/method flags, signatures and parameter names against actual Microsoft reference metadata | Passed, including all three ordinary nonvirtual IsSealed getters | [045](raw/045-exact-core-comparison.json) |
| Complete Presentation runtime tests | 1,074 passed, zero failed/skipped | [046](raw/046-exact-full-presentation-tests.log) |
| Stronger unchanged Microsoft-reference binary, real compatibility loader | Marker 43; fixture bytes unchanged | [047](raw/047-exact-wpf-and-sdk-runtime.json) |
| Shared XAML/code-behind compiled by the actual portable source SDK | Width 42 → 84 → 42, graph sealed | [017 build](raw/017-source-sdk-portable-build.log), [047 runtime](raw/047-exact-wpf-and-sdk-runtime.json) |
| Same shared XAML/code-behind compiled by WindowsWpf source SDK backend | Build passed, zero warnings/errors; not executed on Windows | [018](raw/018-source-sdk-windows-build.log) |
| Previously frozen exact signature failure binary | Baseline MissingMethodException → final success | [049 before](raw/049-frozen-before.json), [049 after](raw/049-frozen-after.json) |
| Independent read-only review | No remaining blocker; final source, metadata and runtime receipts checked | [final addendum](review/review-final-addendum.md) |

The stronger original fixture SHA-256 is `26799267352ef30db5f527b69e27313e5619afe0a1af9df52ca6827189dcd396`; its [base64 payload](fixtures/StyleSetterCompatibilityFixture.dll.base64.txt) preserves the actually executed binary. It was compiled against the genuine WindowsDesktop reference pack, then run without recompilation or rewriting through the real loader. The older frozen fixture is SHA-256 `abb766f0fe89d3ebe573428c50f58c74c4c6f29f940370cdbfcecaedbf8cd83a`, already preserved under the FrameworkElement.Name validation record. The final before/after replay uses identical managed closures except PresentationFramework, as the [closure diff](raw/054-frozen-closure-diff.txt) records. The fresh baseline Framework build is [025](raw/025-before-framework-build.log).

The ordinary [SDK-switch sample](../../../samples/StyleSetterCard/README.md) uses `Project Sdk="RPF.Sdk"`. The validation project imports the real source SDK and supplies local portable ProjectReferences while removing injected runtime package references. Thus its project wiring is a validation harness; the actual sample XAML and code-behind are identical between both backend builds. The portable runtime test executes the generated Page output. It does not imply the packaged SDK project was resolved unchanged from a feed.

## Semantics exercised

New tests cover explicit and implicit first application, complete graph mutation rejection, shared setters and standalone collections, default/null/UnsetValue/read-only property behavior, cycles and invalid targets, callback identity and reentry guards, failed-validation repair/retry, cross-thread mutable rejection and sealed-style sharing, unfreezable values and object-DP Binding rejection. Existing style layout tests now perform preapplication edits or assign replacement styles instead of relying on incompatible postapplication mutation. The separate lifetime probes exercise released targets while retaining their Style.

Two independent review findings have targeted regressions: inactive named style-trigger setters fail before the graph commits; mutable ControlTemplate setters are checked again at activation so a late Binding cannot be installed literally on an object property. Actual named template targets and their separate lifecycle remain supported. Existing data-trigger, binding, resource, template cleanup and layout tests pass in the complete suite.

The existing FrameworkElement.DataContext getter bypasses styled effective values without a local assignment. The first two new object-value tests exposed that separate wrapper gap in [033](raw/033-final-full-presentation-tests.log). Those tests now use registered object DPs and GetValue to isolate setter behavior; no FrameworkElement source was changed in this slice. EventSetter, per-target Setter Binding/DynamicResource support, unfreezable per-target instantiation, nested Binding immutability, and the remaining markup/resources/namescope/trigger declaration gaps remain explicit in the guide. Structural sealing rollback does not reverse an already successful Freezable freeze.

## Measured allocation and lifetime impact

Two fresh alternating before/after process pairs produced identical counts on .NET 10.0.12 x64. The identical probe binary uses public reflection outside measured loops to tolerate the getter's changed return type. Managed closures differ only in PresentationFramework; see [048 manifests](raw/048-probe-before-closure.sha256) and [054 diff](raw/054-probe-closure-diff.txt). The runtime heap cap was 256 MiB, distinct from the compiler cap. No timing, native allocation, CPU ranking, hardware result or general performance claim is made.

| Operation | Baseline managed bytes/op | Final managed bytes/op |
| --- | ---: | ---: |
| Style constructor | 160 | 64 |
| Setter constructor, including boxed value | 64 | 72 |
| Style plus one setter | 280 | 264 |
| New Border and first style application | 4,088.408 | 4,912.408 |
| Explicit first Seal | API absent | 824 |
| Repeated Seal, 100,000 calls | API absent | 0 |
| Warm effective Width read, 100,000 reads | 0 | 0 |

Constructor/application costs include owned infrastructure; they are not object sizes. The complete allocation totals are retained rather than rounded away in [pair 1 before](raw/050-allocation-1-before.json), [pair 1 after](raw/050-allocation-1-after.json), [pair 2 before](raw/050-allocation-2-before.json), and [pair 2 after](raw/050-allocation-2-after.json). First application pays an additional 824 bytes for real sealing and Setter construction adds eight bytes in this probe. Each run also retained the Style, released its consuming element, forced collection, and observed `retainedElement:false`; this is a bounded weak-retention check.

## Public evidence and provenance

The public [Style docs](https://learn.microsoft.com/dotnet/api/system.windows.style) state: “A style is sealed when another style is based on it or when it is applied for the first time.” Captures in [reference](reference/Style.public-docs.xml) also include Setter, SetterBase and SetterBaseCollection public documentation from `dotnet/dotnet-api-docs`, `xml/PresentationFramework/System.Windows/<Type>.xml`. Capture hashes are [006](raw/006-public-documents.sha256). This slice seals BasedOn ancestors when the consuming graph seals; setting BasedOn alone does not claim an additional undocumented immediate timing rule.

Actual PresentationFramework reference DLLs are audited as reference assemblies at both versions: 10.0.12 SHA-256 `62074ebdad60954ac4cfdbc06c4bb9cdc913d34ad0d6c0c65daac20c12f56eaa` and 10.0.13 SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`. Their selected declaration captures agree; hashes remain distinct. The active SDK selected 10.0.13 for the original fixture. [032](raw/032-reference-pack-inputs.sha256) pins both DLL and public XML inputs. The strict comparator deliberately excludes documented missing interfaces/APIs and custom/nullable annotations; it does not represent full API equivalence.

All earlier failed builds, the 033 two-test failure, prior ad45a47e candidate test passes and the subsequent public-getter metadata correction remain separately labeled in raw/review. In particular 038/039 belong to the prior candidate; only 041–050 establish the final 51df candidate. [052](raw/052-final-executed-inputs.sha256) and [053](raw/053-final-feature-source.sha256) pin executed binaries and final feature source. [Commands](commands.sh.txt) describe reproduction and the local output layout.

The common WindowsBase friend file is SHA-256 `690d95238dd768a6680e44ab46647838191b56d12afae471e45a53bf0337fffb`, enabling the real sealed-style dispatcher detachment. Binding expression work uses the same byte-identical prerequisite; it should be published once. The guarded feature stage checks it as absent or byte-identical and never overwrites a different file.
