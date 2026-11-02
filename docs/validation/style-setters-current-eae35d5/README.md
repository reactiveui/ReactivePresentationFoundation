# Current Style composition gate

The frozen standalone Style slice was composed into a fresh clone after pulling actual main `eae35d586d120205ac0cf36ec972e745582985f3`. This includes Headered controls, Alignment, Menu, Viewport lifetime fixes and the published integer-returning UIElementCollection.Add change. The subsequent `96209e461ec86728ff9cdd4d40dc141cc710ecb2` publication changes only documentation; 026 records an empty product/build-input diff. The final staged README preserves that publication's supporting-API inventory paragraph.

The original stage manifest remains unchanged: SHA-256 `196549219c37c717edb8ae1af2a271674381b4231ca955b6bc4cf163c6a20e17`. [Standalone evidence](../style-setters/README.md), including failed033, prior ad45 candidate and final51df gates, is preserved separately. The final current Framework DLL is **`93981cb15a3dfd16efb8e64cf060638cedf9bed382dee0b501ab30e49fdc8fa4`**. None of the older binary receipts is relabeled as this current composition.

## Actual current gates

| Gate | Result | Receipt |
| --- | --- | --- |
| WindowsBase with actual signed Framework friend | Strict build, zero warnings/errors | 010 |
| Current PresentationFramework and complete Presentation test assembly | Both strict builds, zero warnings/errors | 011, 012 |
| Complete Presentation runtime suite | **1,141 passed, zero failed/skipped** | 013 |
| Current Skia library and test assembly | Both strict builds, zero warnings/errors | 014, 015 |
| Complete Skia runtime suite | **153 passed, zero failed/skipped** | 016 |
| Actual current Alignment source/XAML fixture | Build and runtime pass | 018, 019 |
| Current compiler, facade and compatibility loader | All strict builds, zero warnings/errors | 017, 020, 021 |
| Same shared Style XAML and code-behind, portable and WindowsWpf source-SDK backends | Both builds pass with zero warnings/errors | 022, 023 |
| Current portable SDK host and unchanged stronger Microsoft-reference fixture | Build/runtime pass, marker43, width42 →84 →42, sealed graph | 024, 025 |
| Selected exact WPF public declarations, including method flags and parameter names | Passed against actual pinned10.0.13 reference metadata | 029 |
| Existing UIAdd Roslyn semantic tool on current Presentation test source | Zero ignored eligible Add calls, 316 other bound calls, zero unresolved calls | 034 |
| Previously frozen exact Style getter binary on current closure | Success, propertyResult0 | 035 |

The stronger fixture remained SHA-256 `26799267352ef30db5f527b69e27313e5619afe0a1af9df52ca6827189dcd396`, decoded from the preserved standalone payload rather than recompiled. The exact signature probe remained `abb766f0fe89d3ebe573428c50f58c74c4c6f29f940370cdbfcecaedbf8cd83a`. Only its small unchanged host executable/configuration and fixture were copied into the existing current host directory; current managed runtime DLLs were used. 035 provenance and executed closure retain those identities. No runtime method-body rewriting or native Windows execution is claimed.

The source-SDK harness retains its documented local ProjectReference/package-removal wiring. The actual sample XAML and code-behind are identical across backend builds; the separate ordinary sample uses Project Sdk="RPF.Sdk". WindowsWpf execution was not performed.

## Composition and runtime coherence

The tracked Style patch was applied with Git three-way merging, preserving the published caller changes rather than overwriting old whole files. Its only conflict was DefaultControlStyle: the resolution retains the current null-foreground guard and both content-alignment theme setters, then seals the completed definition before global publication. 006 records that resolution. Four additional Alignment test constructor expressions now explicitly name Setter, because the collection element type is abstract SetterBase; 006 caller cleanup records all four.

No inherited explicit-discard or Children.Add line was changed by the composed tracked patch. The focused semantic audit uses the actual current Framework DLL, includes the new Style tests and changed Alignment tests, and found no new ignored eligible calls, so the diagnostic/semantic fixer was unnecessary. This is not a rerun of the earlier full67-project caller audit. The published303 caller discards remain preserved by the three-way patch, and the complete current Presentation and Skia tests execute against their freshly rebuilt consumers.

The completed UIAdd runtime supplied Core, PresentationCore and System.Xaml prerequisites only after **282 source, project, build/configuration, schema and generator hashes matched** the current checkout; 007 records every comparison. 004 pins89 bootstrap output/ref files. WindowsBase was then rebuilt for the actual new friend. No unpublished Clipboard ownership, Key forward or PC/PF compile-membership change was mixed into this stage. A broadened531-input comparison initially stopped at deliberately modified Framework source; that partial attempt is retained as005 and is not presented as a successful prerequisite comparison.

The product and every executed Presentation, Skia, Alignment and SDK host consumer have byte-identical current Framework/WindowsBase/Core/PresentationCore/System.Xaml DLLs, verified by cmp and the 036 identity manifests. Runtime manifests were checked after execution. Product source guard009 covers1,363 source/build files before compilation and still passed afterward; the separate metadata-helper source/binary pins are031.

All compiler commands ran sequentially with a512MiB managed heap cap and `CopyLocalRuntimeTargetAssets=false`. Runtime tests and the focused Roslyn audit used256MiB caps; small metadata readers used64MiB. Memory-before/after and exact commands are recorded per gate. Only required existing Linux native files were linked, after the completed parent's manifest, current bytes and cmp agreed; 009 native ledger records them. No foreign-RID native payload was copied. The source drivers retain the actual commands and guard setup.

## Limits and cost

This composition adds no optimization and makes no new allocation or timing claim. The standalone paired allocation observations remain scoped to their own recorded binaries: first sealing adds824B in that probe and Setter construction adds8B; repeated sealing and warm reads measured0B. See the [original cost table](../style-setters/README.md#measured-allocation-and-lifetime-impact). EventSetter, per-target Setter expressions/unfreezable value creation, nested Binding immutability, broader Style/trigger declarations and the existing DataContext wrapper gap remain documented in the [guide](../../style-setters.md).

The selected MemberRef audit compares current declaration profiles rather than predicting runtime member resolution. An old void-returning UIElementCollection.Add MemberRef can resolve an inherited Collection<UIElement>.Add; its declared signature alone does not prove incompatibility. The removed Style getter returning Collection<Setter> has no such inherited bridge, and its actual MissingMethodException→success fixture result is preserved separately. Raw032/033 retain the first reader's historical `obsolete` field names; interpret those as exact-current-signature differences, not a blanket runtime-invalid classification. The baseline control's two actual differences are the Style and TriggerBase setter getters, as the raw method owners and returns show. The transparent jq transformation gives the current profile and baseline control accurate profile labels; 037 hashes pin both inputs, transformation and outputs. The current seven-assembly selection has nine unique selected MemberRefs and zero profile differences. This comparison is a declaration fact; fixture execution supplies the callable-behavior proof.
