# Markup return-type attribute: current source composition

This batch executes on published `8fa14263973aead73d0dbd211cb20c4aa8db8cc9` after
a successful locked anonymous fast-forward-only pull. It adds one product source:
`System.Windows.Markup.MarkupExtensionReturnTypeAttribute` in System.Xaml. The
exact refined implementation is unchanged from the [historical feature](../markup-extension-return-type/README.md),
whose 69 proof payloads remain byte-identical. This is a separate current-closure
composition, not a relabel of the old resource-collection/36fbd epoch.

The attribute is legitimately sealed like WPF. Its base, inherited/class-only/
single-use AttributeUsage, three constructors, two getter-only properties,
oblivious reference contracts and exact warning-only obsolete messages are
verified. Two readonly private Type? fields accurately describe unset state while
public headers remain oblivious and nullable warnings remain enabled. Obsolete
is applied to the legacy constructor/property, not the getter. Public declaration
metadata/custom-attribute records match the pinned 10.0.13 reference after removing
only path and assembly hash labels. Genuine binary admission and strict source
compilation additionally verify actual constructor/getter binding.

| Gate on this 8fa14263 composition | Result |
| --- | --- |
| Normal strict System.Xaml / PC / facade / PF builds | 0 warnings/errors; 2.77 / 30.43 / 8.11 / 40.83 s |
| Original genuine `fe3a7afe…` before | Expected TypeLoadException, exit 2, actual private baseline SX |
| Same genuine after | Marker 31, exit 0, private SX `28ace9a7…` |
| Frozen explicit-reference source binary `4007ba4a…` | Marker 31, exit 0 on new SX |
| Actual RPF SDK, same physical shared caller | Before: four CS0246; after: 0 warnings/errors, 4.58 s |
| Actual SDK binary `951c0dce…` | Marker 31, exit 0, actual private new SX |
| Existing genuine NameScope dictionary control | Marker 31 before and after |
| Existing public/protected declarations across all six own families | All 7,242 raw rows unchanged; exactly eight new attribute rows |
| Retained WindowsBase / Presentation / Skia actors | 317 / 1,539 / 159 passed; zero failures/skips |

The three complete actors are unchanged binaries, not newly compiled tests. Their
252 current combined WB/PF source files match the execution parent; all staged
runtime bytes, including retained native dependencies, are guarded. This proves
2,015 current-epoch regression cases, without adding those counts to the older
historical runs or claiming native Windows/macOS execution.

`SourceFixture` is plain Microsoft.NET.Sdk plus an explicit System.Xaml reference.
It is not actual RPF SDK admission. The new `SourceSdk` project imports RPF SDK
props/targets, links the same physical Calls.cs, supplies six exact closure DLLs
and pins the complete compiler DLL path. Before/after resolved reference lists
are retained; all six product references point to the intended coherent closure.
No Browser option or global obsolete-warning suppression was introduced.

The original invalid-usage source fails identically with CS0579/CS0592 on genuine
WPF references and the actual RPF SDK. Legacy source produces the same two exact
CS0618 messages on both, plus the same CA1024 fixture-helper analyzer diagnostic
(three total errors, zero warnings). All diagnostics are compared; the initial
CS-only normalization omitted that shared analyzer message, whose raw logs were
always retained. No frozen source was rewritten or warning suppressed to hide it.
These intentionally failing builds exit 1; their diagnostic comparisons exit 0.

The first whole-public-row reader attempt supplied product files without
ReactiveUI.Primitives and aborted with exit 134. The next shell lacked the
activated dotnet PATH and exited 127. Both failures remain. The corrected reader
uses the same unchanged products plus guarded managed dependency closures;
its generic unchanged-surface exit 1 is expected because it records exactly eight
additions and no changed rows. The explicit addition-only assertion passes.
The metadata tool reads public Microsoft references; only own RPF runtime code is
executed. No Microsoft implementation bodies are inspected.

Null/default/legacy stored values remain a documented cleanroom interpretation,
not a native Windows oracle result. Reflection inheritance, replacement and
TypeDescriptor lookup are exercised; this does not certify arbitrary XAML-parser
behavior or add return-type annotations to every existing extension. It supplies
a prerequisite for the separate RelativeSource feature.

Publication has moved beyond this execution parent. Root will perform the final
composition after the nonvirtual property-method repair: retain that repair's
PC/PF/WB/facade and overlay **only** this additive System.Xaml product trio. The
older attribute PC/PF outputs must not replace those newer assemblies. Root's
required actual-SDK/genuine/private-SX/metadata and regression gate is **pending** here;
the planned count is 330 WB + 1,541 PF + 159 Skia = **2,030**, not this record's
2,015. A later root receipt must establish that final coherent closure before
publication; no later callback/nonvirtual execution is inferred from this batch.

`guard-results.jsonl` binds explicit passing counts: 541 producer inputs, 252
retained test sources, 13 fixture inputs, six caller/shared inputs, four compiler/
SDK/reference inputs, five reused hosts, both 18-product manifests, three actor
identities, complete 122/126/143-file test runtimes, both 45-file metadata runtimes
and all 69 historical proof payloads. Only fixture README instructions changed
after execution; the twelve code/project inputs remained byte-identical. Large
TRXs/public-row snapshots stay local with hashes and complete numeric counters.
Build/run scripts and small authoritative receipts accompany this record.

See the [user guide](../../markup-extension-return-type.md) and
[portable C# fixtures](../../../validation/MarkupReturnType/README.md).
`files.sha256` covers every payload except itself.
