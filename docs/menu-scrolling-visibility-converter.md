# MenuScrollingVisibilityConverter

`System.Windows.Controls.MenuScrollingVisibilityConverter` implements the scalar `System.Windows.Data.IMultiValueConverter` contract for menu scroll-button visibility. This does not implement a MultiBinding engine or establish menu integration, layout, rendering or native Windows WPF execution.

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

var converter = new MenuScrollingVisibilityConverter();
var visibility = (Visibility)converter.Convert(
    new object[] { Visibility.Visible, 0.0, 200.0, 100.0 },
    typeof(Visibility), "0", CultureInfo.InvariantCulture);
// Collapsed: the offset is at the requested zero-percent boundary.
```

`Convert` requires exactly four operands: a `Visibility`, then three boxed `double` values for vertical offset, extent height and viewport height. A null parameter or invalid operand shape/type returns the exact `DependencyProperty.UnsetValue` sentinel. The parameter must be a boxed `double` or string. Validation precedes parsing. `targetType` and `culture` are ignored.

Any first operand other than `Visibility.Visible` returns `Collapsed` without parsing the string parameter. For visible input, string parsing uses invariant number formatting and preserves parsing exceptions, even when extent and viewport are equal. Equal extent and viewport returns `Visible`. Otherwise the offset percentage is clamped to `[0, 100]` and compared with the parameter using WPF's relative double tolerance: exact equality first, then strict bounds with `(abs(percent) + abs(target) + 10) * 2.2204460492503131e-16`. A match returns `Collapsed`; other results return `Visible`. Floating-point NaN and infinity follow that arithmetic and branch order.

`ConvertBack` ignores every argument and returns a new one-element array containing the exact `Binding.DoNothing` sentinel on each call.

The [validation record](validation/menu-scrolling-visibility-converter-2026-10-17/README.md) records genuine WindowsDesktop 10.0.13 raw metadata agreement for the converter and interface, independent metadata mutation controls, focused execution and whole-converter coverage. The interface has no executable body and therefore has no executable coverage denominator.
