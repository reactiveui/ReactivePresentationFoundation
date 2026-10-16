# Current WPF API declaration baseline — 16 October 2026

Fresh public metadata inspection of six RPF core/facade Release .NET 10 products, captured against source revision `c14f8309`. The reference scope is the same 22 Microsoft Windows Desktop 10.0.13 assemblies used by the historical `f71c` snapshot; all reference hashes match. This measures declarations, not functional WPF parity.

## Current counts

| Measure | Matched/present | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 420 | 2,428 | 2,008 absent |
| Declared SDK-key rows | 5,706 | 37,100 | 31,394 unmatched |
| Strict declaration rows | 5,439 | 37,100 | 31,661 unmatched |

The 420 present types account for 9,714 reference rows: 4,008 SDK-key and 4,275 strict rows remain unmatched within those types. Rows include methods plus property/event accessor rows; they are not unique APIs. Names present in the four core reference assemblies total 420/1,928; the other 18 selected reference assemblies contribute 0/500. The six-product candidate scope does not inventory every RPF platform package.

## Trend with unchanged reference inputs

| Measure | Historical `f71c` | Current | Change |
| --- | ---: | ---: | ---: |
| Present type names | 380 | 420 | +40 |
| SDK-key row matches | 5,227 | 5,706 | +479 |
| Strict row matches | 4,928 | 5,439 | +511 |
| Absent type names | 2,048 | 2,008 | −40 |

These compare frozen snapshots, rather than attributing every difference to one implementation batch. The separately retained `08f8fb24` snapshot had 5,431 strict matches; eight verified parameter-name corrections account for the final increase to 5,439.

## Largest verified declaration gaps on present types

| Type | Missing SDK rows | Missing strict rows |
| --- | ---: | ---: |
| `UIElement` | 580 | 587 |
| `ContentElement` | 522 | 522 |
| `IInputElement` | 153 | 153 |
| `FrameworkElement` | 117 | 120 |
| `FrameworkContentElement` | 116 | 119 |
| `FlowDocument` | 113 | 113 |

These are verified metadata differences requiring inheritance and genuine-caller triage, not independently confirmed failure counts. Examples of missing dispatcher declarations include `Invoke(Action)`, `FromThread(Thread)` and `DisableProcessing()`; the synchronization context lacks its declared handle-wait override. The largest absent types by row count include `UIElement3D` (537), `SystemParameters` (505) and `DataGrid` (351). The new dependency queue verifies all 1,557 graph edges; base and service prerequisites should guide implementation ahead of those large leaves.

## Scope limits and evidence

SDK keys compare kind/name, staticness, return/parameter types and generic arity. Strict keys additionally retain encoded declaration details, names, flags and constants. Neither comparison covers all custom attributes, nullable annotations, binary routing, rendering or behavior. Private accessor and inherited-placement artifacts can create debt; the remaining `PropertyMetadata.IsSealed` strict difference is one such private-setter artifact. RPF assembly aliases also make the scanner's logical owner flag weaker than proof of every physical facade forwarder.

Point, Size, Rect, Vector, Matrix, DispatcherFrame, Reference and IXamlNameResolver now have zero SDK/strict missing rows in this scan. Complete custom-attribute compatibility, additive APIs and behavior still require separate assessment.

See the [full current queue](api-parity-worklist-2026-10-16-current.json), [machine-readable totals and ranked gaps](api-parity-baseline-2026-10-16-current.json), [exact input/build provenance](validation/api-parity-baseline-2026-10-16-current/README.md), and [reproduction instructions](../validation/ApiBaseline/README.md). Historical JSON files were preserved unchanged.
