# Text collapsed range

`System.Windows.Media.TextFormatting.TextCollapsedRange` describes the first source character, character count and original total width of a collapsed text range. The PresentationCore contract is a public sealed class with three getter-only properties. The [dated validation record](validation/text-collapsed-range-2026-10-18/README.md) records actual-product tests, complete public/protected metadata comparison, a bounded genuine-reference consumer and whole new-file coverage.

| Property | Type | Meaning |
| --- | --- | --- |
| `TextSourceCharacterIndex` | `int` | Source index of the first collapsed character |
| `Length` | `int` | Number of collapsed characters |
| `Width` | `double` | Original total width of the collapsed characters |

The canonical constructor is internal: `TextCollapsedRange(int cp, int length, double width)`. There is no public constructor, public factory or public populated-result producer in this slice. Application code can name this type in signatures and read an instance supplied by a future producer; it cannot create a populated instance through this public API. The properties have no setters. This is a reference type with inherited object identity equality and hashing, without custom equality members or operators.

Pinned WPF 10.0.13 source assigns the three arguments directly, without validation, clamping, normalization or a relationship check between index and length. Both integers accept the full signed range, including negative values and endpoints. Width accepts every `double`, including negative values, positive and negative zero, subnormals, finite extremes, infinities and NaNs. Direct storage preserves supplied width bits, including signed zero and NaN payloads. Actual-product tests exercise 25 index/length combinations and twelve representative width encodings; they sample these categories rather than enumerate every encoding. The character-related meanings do not impose nonnegative-value validation.

The behavioral fixture constructs populated instances through reflection on the internal constructor. The frozen SDK caller performs twelve bounded public-shape and nullable-reference checks; its compiled public-getter helper executes only the null path. Populated SDK getter dispatch is unclaimed.

This contract supplies the result payload only. Line collapsing, `TextLine.GetTextCollapsedRanges`, text measurement, shaping, layout, rendering and `TextFormatter`/native formatter integration remain future work. Reflection used by a validation fixture does not add a public creation API. Static genuine runtime metadata and portable candidate replay do not establish execution of Windows WPF or whole-WPF parity.
