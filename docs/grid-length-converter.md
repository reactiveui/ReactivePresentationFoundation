# GridLengthConverter

`System.Windows.GridLengthConverter` is a public, inheritable `TypeConverter` in `PresentationFramework`. `GridLength` carries `[TypeConverter(typeof(GridLengthConverter))]`, so `TypeDescriptor.GetConverter(typeof(GridLength))` discovers it. Its public constructor and four conversion overrides match the canonical reference metadata, including parameter names and annotations.

## Input and culture

String input is trimmed first. `Auto` is case insensitive. A trailing `*` selects proportional sizing: `*` means one star and `2.5*` means a weight of 2.5 in invariant culture. Otherwise the value is absolute, with these optional, case insensitive suffixes:

| Suffix | Scale to device independent pixels |
| --- | --- |
| none or `px` | 1 |
| `in` | 96 |
| `cm` | 96 / 2.54 |
| `pt` | 96 / 72 |

The numeric portion uses `double.Parse` with the supplied culture. A null culture uses the current culture. Thus `1,5*` parses as a weight of 1.5 with `fr-FR`. Numeric whitespace, signs, exponent notation and group separators follow the framework parser; there is no separate unit grammar for `mm`, `pc`, `em`, or `dip`. Empty input, malformed numbers and unsupported suffixes produce `FormatException`. Ordinary numeric whitespace can separate a number and suffix (`1 in`, `2 *`); nonbreaking whitespace is subject to the numeric parser and culture.

`CanConvertFrom` advertises strings and types whose `TypeCode` lies from `Int16` through `Decimal`, including enums with such underlying types. It returns false for null, byte, sbyte, bool, char, object, `DateTime`, `DBNull`, `GridLength` and `InstanceDescriptor`. Direct `ConvertFrom` calls have a broader path: non-string, non-null input is cast to `IConvertible` and its `ToDouble` receives the supplied culture unchanged, including null. Consequently byte, sbyte, bool and compatible custom convertibles can succeed even when capability discovery returns false. A nonconvertible object or an unsupported `ToDouble` conversion produces `InvalidCastException`; null input produces `NotSupportedException`.

Numeric NaN maps to `GridLength.Auto`. String `NaN` and `NaN*` instead reach the `GridLength` constructor and throw `ArgumentException`. Infinity, including parse or unit-scale overflow to infinity, also throws `ArgumentException`. Finite negative values and negative zero are retained; very small magnitudes can underflow to zero. These constructor outcomes depend on the separately validated [GridLength value contract](../validation/GridLengthValueParity).

## Output and descriptors

`CanConvertTo` advertises only `string` and `InstanceDescriptor`. String conversion emits `Auto`, a culture-formatted absolute number without a suffix, or a culture-formatted star weight followed by `*`. A star weight is abbreviated to `*` only when `Math.Abs(value - 1) < 2.2204460492503131e-15`; the boundary is exclusive. For example, invariant `1.000000000000002` becomes `*`, while `1.0000000000000022` remains `1.0000000000000022*`. Formatting does not alter the stored value. A null culture uses the current culture for numeric output; `GridLength.ToString()` has its own invariant formatting contract.

An `InstanceDescriptor` is complete and targets `GridLength(double, GridUnitType)`, with the public `Value` and `GridUnitType` as its two arguments. Invoking it reconstructs the length, including Auto, whose public value is one. A null destination throws `ArgumentNullException` with parameter `destinationType` before inspecting the value. Other destinations, null values and non-`GridLength` values produce `NotSupportedException`. The converter does not access the supplied `ITypeDescriptorContext`.

## Validation boundary

The [retained validation evidence](../validation/GridLengthConverter/README.md) compares 798 public behavior rows against genuine managed WPF, compares public metadata against the canonical reference, exercises converter discovery, and runs an unchanged caller compiled against that reference. Both agent and root focused runs pass 1/1 tests, with whole-converter coverage of 37/37 executable lines and 38/38 branches. `GridLength` value semantics are owned by the separate value-parity validation; converter discovery and its constructor integration are exercised here.
