# ResourceDictionaryInfo validation — 18 October 2026

Status: **ACCEPTED — scoped root PASS**.

This dossier covers only `System.Windows.Diagnostics.ResourceDictionaryInfo` in physical `PresentationFramework`. The [consumer guide](../../resource-dictionary-info.md) describes the bounded contract. [ROOT-RESULTS.md](ROOT-RESULTS.md) records the executed gates, [PINS.md](PINS.md) binds the inputs, and [`Evidence/root-v3824`](Evidence/root-v3824/) retains 149 manifest-listed files. `MANIFEST.sha256` has SHA-256 `728c2722b8f26516f3af08dec2783c1c244a43a6b72b8c996c3af61ad570e5f7` and passed independent `sha256sum -c` verification.

Root accepted the scoped evidence after confirming that the independent review found no product or test defect. Broader reproducibility enhancements requested by that review were expressly waived as disproportionate to this passive 57-line carrier. This disposition does not turn the focused result into a generalized validation framework or broaden the behavior claimed here.

`ResourceDictionaryLoadedEventArgs`, `ResourceDictionaryUnloadedEventArgs`, `ResourceDictionaryDiagnostics`, and every producer API remain outside this cohort.

## Contract

| Element | Bound contract |
| --- | --- |
| Owner and namespace | Namespace `System.Windows.Diagnostics`; physical signed `PresentationFramework, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`; package owner `RPF.PresentationFramework`. |
| Class | Public, unsealed, nonabstract, nongeneric `BeforeFieldInit` class; no interface, event, nested type, type initializer, or public/protected constructor. |
| Base | Directly `System.Object`. |
| Public surface | Four properties plus four public nonvirtual getters: exactly eight declaration rows. |
| Implementation constructor | One internal `(Assembly assembly, Assembly resourceDictionaryAssembly, ResourceDictionary resourceDictionary, Uri sourceUri)` constructor. |
| Storage | Public getter/private setter auto-properties; exact reference and null retention; nullable-oblivious metadata. |
| Private fields | Four mutable private canonical backing fields, each with only `CompilerGeneratedAttribute`; no selected field has `DebuggerBrowsableAttribute`. |
| Type attribute | Exact debugger display: `Assembly = {Assembly?.GetName()?.Name}, ResourceDictionary SourceUri = {SourceUri?.AbsoluteUri}`. |
| Bodies | Base constructor followed only by matching assignments; accessors touch only their matching field. |

The official REF's internal parameterless constructor is a reference-compilation placeholder. The implementation has the four-parameter constructor above.

## Integrated inputs

Phase A added ten files: one product, one focused test, seven noncompiled guidance files, and tracked `validation/ResourceDictionaryInfoParityV3824/changed-lines.json`. It also patched the package README before packing.

The final product is 57 lines and 3,746 bytes, SHA-256 `df1622b9ffb22bae440a0a1582ceb351ff56deb2c1041ffd3012c9754adbd06f`. The final test is 233 lines and 14,148 bytes, SHA-256 `74e28b1eb30945d4682371522b7db3599c378008b62b7de557901cb2e70bd25d`. The coverage selector is 8 lines and 139 bytes, SHA-256 `605e82153121db0665d3664bfe81a23c7f5dedc40f41a9508f990fc6d10eed3a`.

The package README is 36 lines and 3,460 bytes after its Phase A patch, SHA-256 `57e2a322e382767b370ccee839948f44b05e1fbbc28170e876c2cbe720d6d92e`, with 12 consumer-documentation links and the target link once.

## Verification result

- Strict Release builds passed with zero warnings and zero errors on `net8.0`, `net9.0`, `net10.0`, and `net11.0`.
- Focused tests passed 3/3 on each target, 12/12 total, with no failure or skip. The retained runtimes are .NET 8.0.31, 9.0.20, 10.0.13, and 11.0.0-rc.2.26504.105.
- The existing complete PresentationFramework suite was intentionally not repeated under the user's hourly repeat policy. This execution makes no new complete-suite claim; its test evidence is the strict owner/test builds and focused new-code matrix.
- Coverage recorded 10/10 executable lines (100%) and 0/0 branches (N/A) for the complete product file. The final negative control cleared all 20 duplicated target line nodes, recorded the selected type at 0/10, and exited 1 under the 98% gate. Its recomputed root aggregate is 5/42,520.
- The selected metadata, IL, and raw attribute blobs emitted for the pinned runtime and all four candidates match after the assembly/MVID header. The REF profile preserves the expected parameterless placeholder and public getter-only surface.
- Separate source mutants were not compiled. The retained controls are the exact runtime/candidate profile comparisons, the reflected shape and behavior cases, and the rejected coverage-loss control.
- A caller build and run using the official WPF 10.0.13 reference assemblies and candidate `net10.0` closure passed and preserved all four references.
- Scoped API accounting records one absent-to-present public type and eight public declaration rows. The event payloads and `ResourceDictionaryDiagnostics` are excluded; the retained collision output is empty.
- The inspected package contains four intended assets with empty runtime-profile diffs, exact README equality, the repository license, the retained WPF source/license record, and no test or validation entry.

## Evaluated project and dependency boundary

Each owner-target evaluation records `AssemblyName=PresentationFramework`, `PackageId=RPF.PresentationFramework`, warnings as errors, the product compile item exactly once, and no guidance compile item. Each test-target evaluation records the focused test compile item and owner project reference exactly once, warnings as errors, and no guidance compile item. The corresponding project and package-reference sets are stable across the four targets. This cohort adds no dependency.

`ResourceDictionary` is already owned by the same PresentationFramework assembly; the other signature types are platform types. The package dependency groups contain `RPF.PresentationCore` `0.1.0-preview.0.820`, `AngleSharp` `1.8.5`, and `ReactiveUI.Primitives` `9.0.0` on each target.

The result covers passive managed reference storage, exact declared shape, the recorded target builds, focused new-code behavior, and the inspected package assets. It does not establish event payloads or producers, resource loading/unloading/lookup, dictionary lifecycle, BAML or URI resolution, assembly loading, dispatcher/application/theme/style/template/rendering behavior, native integration, genuine Windows UI execution, or whole-WPF parity.
