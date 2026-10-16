# GridLength value contract

`System.Windows.GridLength` represents automatic, fixed, or proportional grid sizing. `GridUnitType` is an `Int32` enum with `Auto = 0`, `Pixel = 1`, and `Star = 2`.

```csharp
var automatic = GridLength.Auto;
var pixels = new GridLength(24);
var proportional = new GridLength(2, GridUnitType.Star);
```

`GridLength` is a public, sequential-layout struct implementing `IEquatable<GridLength>`. Its canonical declaration includes `[TypeConverter(typeof(GridLengthConverter))]`. Public metadata, including parameter names, attributes, signatures, and enum literals, matches the canonical reference declaration. The struct and its public members carry no `IsReadOnlyAttribute`; reference nullability is unspecified, matching the canonical metadata.

| Construction | Observable result |
| --- | --- |
| `default(GridLength)` or `GridLength.Auto` | Auto; `Value == 1`, hash code `0`, text `"Auto"` |
| `new GridLength(value)` | Pixel; preserves the finite value |
| `new GridLength(value, GridUnitType.Auto)` | Auto; normalizes every finite input, including negative values, to observable `Value == 1` |
| Pixel or Star with a finite value | Preserves the value, including negative values and negative zero |

Constructor validation checks NaN first, then either infinity, then an invalid unit value. Each failure is an `ArgumentException` with a null `ParamName`. The messages are respectively `"'value' parameter cannot be NaN."`, `"'value' parameter cannot be Infinity."`, and `"'type' parameter is not valid. Valid values are GridUnitType.Auto, GridUnitType.Pixel, or GridUnitType.Star."`. Nonfinite values therefore take precedence over invalid units, including for Auto.

Typed equality, object equality, and `==` compare the observable numeric value and unit; `!=` is the inverse. All Auto values compare equal. Positive and negative zero compare equal, while Pixel and Star remain distinct. The hash uses the canonical unchecked integer conversion and addition, `unchecked((int)storedValue + (int)unit)`, with Auto storing zero.

`ToString()` uses invariant culture: Auto produces `"Auto"`, Pixel produces the numeric value, and Star appends `"*"`. A Star value whose distance from one is strictly less than `2.2204460492503131e-15` formats as `"*"`. This formatting tolerance does not change equality: nearby, distinct weights still compare unequal. Negative zero remains observable in `Value` bits and formats using the runtime's invariant double formatting.

The [validation fixture](../validation/GridLengthValueParity/README.md) retains exact public metadata comparisons and 2,688 public behavior cases against the genuine oracle, including signed finite values, constructor failures and precedence, equality, hashes, culture independence, and the near-one formatting boundary. Six focused tests pass against the composed product assembly; whole-file `GridLength.cs` coverage is 27/27 lines and 24/24 branches (100%). These are focused value-contract results, not a claim that the full presentation suite passed.

String parsing and canonical converter integration are covered separately in the [GridLengthConverter guide](grid-length-converter.md). `RowDefinition.Height` and `ColumnDefinition.Width` now register callbacks requiring `GridLength.Value >= 0`: negative Pixel and Star assignments fail, while negative zero and normalized Auto values are accepted. Their assignment paths and evidence limits are documented in the [grid definition length validation guide](grid-definition-length-validation.md).
