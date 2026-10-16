# API parity continuation: 16 October 2026

This checkpoint covers the dispatcher frames, XAML references, geometry and
content-element name slices integrated after the earlier
[continuation checkpoint](../parity-continuation-2026-10-16/README.md).
The [current API baseline](../../api-parity-baseline-2026-10-16-current.md)
measures public declaration coverage separately from behavior.

## Implemented contracts

- [Managed dispatcher frames](../../dispatcher-frames.md), including nested loops,
  exit requests and priority-first invocation. The previously blocked frozen
  reference-compiled dispatcher caller now completes with marker `31`.
- [Reference markup extension](../../reference-extension.md), with resolver
  lookup and deferred fixups.
- Canonical [Point](../../point-contracts.md), [Rect](../../rect-contracts.md),
  [Size](../../size-contracts.md), [Vector](../../vector-contracts.md) and
  [Matrix](../../matrix-contracts.md), including converters and value serializers.
- [FrameworkContentElement name dependency property](../../framework-content-element-name.md)
  and the [sealed PasswordBox contract](../../desktop-interaction-controls.md).
- [Canonical equality argument names](../../guides/canonical-equality-calls.md)
  and Rect method metadata for source and reflection compatibility.

## Later scoped guides

Later documentation covers [dispatcher synchronization contexts](../../dispatcher-synchronization-context.md), [attachable member identifiers](../../attachable-member-identifier.md), [attached-property services](../../attached-property-services.md), [XAML node types](../../xaml-node-type.md), [object event arguments](../../xaml-object-event-args.md), the [XAML exception family](../../xaml-exception-family.md), and [writer settings](../../xaml-writer-settings.md). Conversion and layout contracts include [Visibility](../../visibility-enum.md), [ValueConversionAttribute](../../value-conversion-attribute.md), [GridLength](../../grid-length.md), [GridLengthConverter](../../grid-length-converter.md), [BooleanToVisibilityConverter](../../boolean-to-visibility-converter.md), [AlternationConverter](../../alternation-converter.md), and [ExpressionConverter](../../expression-converter.md).

Additional guides cover [font size](../../font-size-converter.md), [font style](../../font-style-converter.md), [font weight](../../font-weight-converter.md) and [font stretch converters](../../font-stretch-converter.md), [XML-writer settings](../../xaml-xml-writer-settings.md), [FigureLength](../../figure-length.md) and [LengthConverter](../../length-converter.md).

The [current declaration aliases](../../api-parity-baseline-2026-10-16-current.md) point to the independently verified [18:51 snapshot](../../api-parity-baseline-2026-10-16-1851.md): 472 of 2,428 present type names, 6,171 SDK-key matches and 5,915 strict matches against 37,100 reference rows. This metadata capture predates later producer changes and measures declarations, not functional parity.

The [18:45 hourly report](../hourly-regression-2026-10-16-1845/report.md) retains 2,821 passing tests and one failure, two successful headless samples, and a separately verified focused correction. No full-suite rerun after that correction is claimed; the report and the earlier composed receipts below retain separate binary scopes.

These guides retain separate validation scopes and receipts. They do not extend the composed suite receipts below or revise the frozen [17:40 declaration baseline](../../api-parity-baseline-2026-10-16-1740.md): 453 present type names, 6,057 SDK-key matches and 5,794 strict declaration matches.

## Verification

Five Release `net10.0` suites passed with no failures or skips:

| Suite | Passed |
| --- | ---: |
| WindowsBase | 708 |
| Presentation | 1,887 |
| WPF Skia | 175 |
| Core | 34 |
| Low-level Skia rendering | 4 |
| **Total** | **2,808** |

WindowsBase, Presentation and WPF Skia reran with the final metadata-adjusted
WindowsBase and PresentationCore products. Rendering tests passed after
adapting their private geometry helpers and diagnostic formatting. Core and low-level rendering used their
existing, unchanged Release actors. These are scoped suite receipts, not a full
solution/platform certification. The WindowsBase and PresentationCore final
product builds passed with zero warnings or errors.

The frozen genuine-reference geometry caller matches all **422 ordered WPF
observations** exactly. Custom formatter output and callback traces also match.
[Committed oracle records](../../../validation/GeometryContracts/README.md)
preserve the initial discrepancy and the independently probed arithmetic fix,
plus a separate repeat after the metadata cleanup.

Detailed local build logs, TRX and actor hashes are retained under
`artifacts/dispatcher-frames-2026-10-16/composed-windowsbase`,
`artifacts/framework-content-element-name-2026-10-16/reports/header-followup`
and `artifacts/api-parity-continuation-2026-10-16`. Historical records retain
their original source and binary scope; capture HEAD does not imply every
producer was compiled at that commit.

## Remaining scope

Broad WPF surface coverage, native Windows/macOS comparison, native dispatcher
message pumping, full XAML reader/writer services and template ownership remain
open. The baseline worklist distinguishes missing types, declaration differences
and dependency edges; declaration counts do not measure functional parity.

The next content-template slice needs real `FrameworkTemplate.VisualTree` and
`FrameworkElementFactory` construction provenance before adding
`FrameworkContentElement.TemplatedParent`. Its owner comes from template
creation, not logical ancestry. Admission and retirement must distinguish
created objects from borrowed content, preserve newer reentrant owners and
release retired owners. A getter without that ownership path would inflate
the declaration count without delivering the contract.

No Python was used. Disposable geometry staging directories were removed after
preserving their records; shared SDK and dependency caches were retained.
