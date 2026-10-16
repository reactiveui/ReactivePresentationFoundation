# Two-dimensional vectors

`System.Windows.Vector` represents a mutable displacement. Use `Point` for a location and `Vector` for the difference or translation between locations.

```csharp
var displacement = new Vector(3, 4);
var destination = displacement + new Point(10, 20); // (13, 24)
var length = displacement.Length;                  // 5
var projection = displacement * new Vector(1, 0);  // dot product: 3
```

The baseline covers component mutation, arithmetic operators and matching static methods, signed angles in degrees, determinants and cross products, normalization, point and absolute-size conversions, equality, parsing, formatting, and `VectorConverter`.

`Normalize()` uses WPF reciprocal scaling, including its floating-point rounding. Zero vectors and extremely small subnormal vectors can produce NaN components. `Equals` treats corresponding NaN components as equal; `==` follows IEEE equality and treats NaN as unequal.

`Parse` uses invariant numeric text, accepting comma or whitespace separators. `ToString(provider)` and converter formatting use the supplied culture, choosing a semicolon when the decimal separator is a comma. Converter parsing uses invariant culture regardless of the supplied culture. Formatting through `IFormattable` also accepts a numeric format string. Missing or extra components and repeated or trailing separators are rejected.

## API coverage and limits

The contract was checked against .NET 10 WPF public reference metadata and `WindowsBase.xml` documentation. `VectorValueSerializer` supplies invariant XAML serialization and is registered through the canonical attribute. Matrix multiplication applies the linear components and ignores translation, as required for displacements.

The [public API oracle](../validation/GeometryContracts/README.md) runs one unchanged reference-compiled actor against the official managed WindowsBase runtime and RPF. Its official observations establish reciprocal normalization rounding, subnormal NaN behavior, invariant converter input and numeric token exception types. These managed Linux observations do not establish native Windows rendering parity.

`VectorContractsTests` exercises arithmetic, signed orientation, extreme finite normalization, NaN equality, conversion, cultural round trips, and malformed input exception contracts. Canonical assembly forwarding is maintained in the WindowsBase facade.
