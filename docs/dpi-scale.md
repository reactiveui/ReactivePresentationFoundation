# DPI scale

`System.Windows.DpiScale` is a public struct in PresentationCore that stores two caller-supplied DPI scale factors. `new DpiScale(dpiScaleX, dpiScaleY)` preserves both `double` inputs directly, without validation, normalization, or a query for the machine's DPI. X and Y can differ. A scale of 1 corresponds to 96 pixels per inch.

Its five getter-only properties expose the stored values and simple derived values:

| Property | Value |
| --- | --- |
| `DpiScaleX` | The original X scale |
| `DpiScaleY` | The original Y scale |
| `PixelsPerDip` | The original Y scale |
| `PixelsPerInchX` | `96.0 * dpiScaleX` |
| `PixelsPerInchY` | `96.0 * dpiScaleY` |

```csharp
using System.Windows;

var scale = new DpiScale(1.25, 1.5);
double textScale = scale.PixelsPerDip; // 1.5
double horizontalPpi = scale.PixelsPerInchX; // 120
double verticalPpi = scale.PixelsPerInchY; // 144
```

`default(DpiScale)` has zero for all five properties. Negative values, signed zeros, NaNs, infinities, and subnormal values are accepted. The scale properties and `PixelsPerDip` return the stored values; the pixels-per-inch properties use ordinary `double` multiplication, including overflow to infinity.

The type is a mutable struct in CLR metadata, rather than a `readonly struct`, even though its two fields are readonly and its public properties have no setters. The getters also retain non-readonly member metadata. Assigning a new `DpiScale` to a variable does not change existing value copies, boxed values, or array elements. The type declares no public equality methods, equality operators, or equality/formatting interfaces; inherited value-type members remain available. Its internal equality helper compares both axes with `double` `==`.

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/DpiScaleParityV1482/Guidance/DpiScale.cs.txt), with the [retained MIT license](../validation/DpiScaleParityV1482/Guidance/LICENSE.TXT). The local `96.0` multiplier corresponds to upstream `DpiUtil.DefaultPixelsPerInch`.

This scope covers the standalone value contract. Visual DPI propagation, monitor discovery, rendering, layout, text integration, and Windows-runtime replay remain outside this validation.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 7/7 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `DpiScale`: 243. Selected whole-source executable coverage passed at 9/9 lines (100%); branches 2/2 (100%). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).

The seven focused cases cover physical closure, metadata shape, default values, raw values, value/boxed/array copies, culture independence, and internal equality short-circuit outcomes. The raw-value case checks 400 cross-axis pairs by raw double bits; those loop iterations are not separate tests.
