# Independent composed-root serialization-hook review

This review covers feature A integrated over `fe63318e72c59567834f63af573b08ed98bb6785`, after the descriptor, named-argument, nullable foundation, NameScope and shared binding changes. It uses the actual composed root eighteen-product closure, including RPF.WindowsBase `5ebeb9d80ea2a2caa08297035eeff6978d68c717087832c5f1ad0c3fb822625a` and PresentationFramework `ab743f7e2827483d61cb050819b85d9840309dc9410ae86ef9a61869b69f2743`. The earlier isolated worker products and its 156 WindowsBase / 1,484 retained Presentation / four focused cases remain historical evidence.

## Source and canonical declaration

The new protected-internal virtual `ShouldSerializeProperty(DependencyProperty dp)` reads retained local origins without evaluating effective values, converters, coercion or resource lookups. It includes explicit null/default assignments, rejects UnsetValue and lower value layers, and recognizes current unresolved local bindings/resources through a field-free internal framework hook. Template bindings/resources and detached bindings do not become local serialization origins. Existing binding reservation/admission and cleanup remain authoritative; no instance fields or subscriptions are added.

Root narrows the worker's nullable directives to annotation-only disable/restore around the public declaration, retaining warnings and implementation-body analysis. The actual metadata matches the pinned WPF 10.0.13 reference: `FamORAssem, Virtual, HideBySig, VtableLayoutMask`, Boolean return, `DependencyProperty dp` and nullable-oblivious input. The Boolean value-type return is NotNull. The caller's external protected override and nullable forwarding compile unchanged.

## Selected semantic attributes

A second, narrowly scoped C# metadata probe inspects noncompiler custom attributes through MetadataLoadContext without instantiating attribute constructors or reading/executing Microsoft implementation bodies. Its fourteen selected records include the new hook; planned IsSealed property/getter; the published descriptor class, accessible members and instance getter; and both new metadata overloads.

The pinned public references declare **no semantic custom attributes** on these selected declarations, return values or parameters: no Browsable, DesignerSerializationVisibility, EditorBrowsable, Obsolete or other declared semantic attribute gaps were found. Existing current declarations match after compiler/tooling attributes and nullable encoding are separated. The planned IsSealed record is currently absent and is excluded only from the current-implementation comparison; this review does not claim feature B is implemented.

Raw records and normalized comparisons are included. Compiler-generated/nullable metadata is not compared through raw assembly-owner bytes; the new hook's per-position nullable states are checked separately, and the descriptor's eleven nullable rows are recorded in its published independent review. These checks concern declared metadata, not dynamic TypeDescriptor behavior or every WPF attribute.

## Genuine and actual source-SDK execution

The original genuine WPF-reference DLL remains `2a17e2f57b3f5df57f53daca03069982c2b5d4dac9946bf3398b3a5003717a74`. Its physical shared source remains `39c67cc462d27791b62d22baa85b830aa05df7bef6c6d19e3a072928e0e072ff`. The root orchestrator freshly builds the actual portable RPF SDK project strictly with zero warnings/errors in 3.34 seconds; its actual binary is `04e868c0f4d1be94e91bf4de0ec72ed7d7b9bdf41b2542dbf8fc892d3c5936ec`. Its six selected root reference paths are retained.

Both binaries return **31** with process exit **0** for each unchanged entry:

- ExistingLocalSnapshot
- BaseLocalSerialization
- OverrideDispatch
- BindingOrigins
- DynamicResourceOrigin

All ten fresh private-context probes explicitly confirm the actual FrameworkElement → DependencyObject implementation owner and record private loaded WB/PF paths and hashes. Caller bytes remain unchanged. The SDK source was not modified to make these checks pass.

## Allocation and current regressions

The original frozen C# observer `3037f6c002f37f3c1ef7fffa1fbf9e64e581579a9d2d69039972c6d59bd8d01f` executes the same original genuine binary over the root runtime:

| Warmed observation | Bytes per operation |
| --- | ---: |
| Ordinary DependencyObject construction | 120 |
| GetValue | 0 |
| One-entry local enumeration | 40 |
| Stored-local serialization query | 0 |
| Escaping allocation positive control | 4,120 |

Each uses 128 warmups and 4,096 measured operations, with same-thread and live-sink checks true and process exit zero. The ordinary observations agree with the historical worker values; this is not a fresh paired timing comparison. The observer does not report GC collection counts. Elapsed ticks do not establish CPU ranking or native WPF performance.

Root separately freshly compiles and passes **162 WindowsBase** and **1,488 Presentation** cases and replays **159 retained Skia** cases over the current closure: **1,809**, zero failures/skips. A new test override inherited the older RPF parameter name; integration changes its two bound identifiers to `dp` to match the current base API, preserving its body/assertions. The initial SST1318 diagnostic is retained in the parent records; the exact mechanical test migration is included here. These parent-run suites are not additional independent cases in this bundle.

## Guards and limits

Final checks pass all **18** product files, **517** frozen producer inputs, **68** original runtime/observer files and **66** SDK runtime files. Fixture, observer and caller-source guards also pass. Full metadata inputs, compact probe JSON, numeric exits, selected semantic attributes, build/reference records and before/after ledgers are curated here; runtime binaries and duplicate test reports remain in ignored `artifacts/dependency-property-serialization-independent`.

See the [C# fixtures and instructions](../../../../validation/DependencyObjectSerialization/README.md) for reproduction. Original absolute paths identify execution inputs; `files.sha256` hashes every curated payload except itself. Validation is local Linux managed execution, without native Windows/macOS certification or a full WPF API/behavior completion claim. No browser or Rust source changes and no GitHub Actions runs are part of this review.
