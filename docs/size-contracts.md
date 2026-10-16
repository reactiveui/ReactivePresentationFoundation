# Two-dimensional sizes

`System.Windows.Size` stores mutable width and height dimensions. Both dimensions must be nonnegative. NaN and positive infinity are accepted, matching the WPF value contract.

```csharp
var size = new Size(320, 200);
size.Width = 640;
var (width, height) = size;
```

`Size.Empty` is a separate sentinel with negative infinite dimensions. `IsEmpty` identifies it; assigning either dimension throws `InvalidOperationException`. Its text representation is `Empty` and its hash code is zero. A default size has zero dimensions and is not empty.

Explicit conversions to `Point` and `Vector` preserve the dimensions. `Equals` treats corresponding NaN values as equal; `==` follows IEEE equality. `Parse` accepts invariant numeric pairs or the case-sensitive `Empty` token. Formatting and `SizeConverter` output support culture-specific numeric text; converter parsing remains invariant regardless of its culture argument. `SizeValueSerializer` is registered through the canonical attribute and uses invariant text for XAML serialization.

## API coverage and validation

The public members, interfaces, attributes and parameter names follow .NET 10 WPF reference metadata. `IFormattable` supplies numeric formatting explicitly. RPF retains `Deconstruct(out double, out double)` for source compatibility with earlier RPF releases.

`SizeContractsTests` covers mutation, deconstruction, conversions, the empty sentinel, dimension validation, NaN equality, culture conversion and serializer discovery. The [public API oracle](../validation/GeometryContracts/README.md) verifies the official managed runtime's empty sentinel, validation errors, converter behavior and serialization null handling. Its portable managed paths run on Linux; this does not establish native Windows rendering parity.
