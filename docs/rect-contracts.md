# Rectangle contracts

`System.Windows.Rect` provides mutable value semantics and inclusive axis-aligned
bounds. Constructors normalize endpoint order; negative dimensions are rejected.
An edge or corner belongs to the rectangle, and rectangles touching at an edge
have a zero-width or zero-height intersection.

`Rect.Empty` uses positive-infinite location and negative-infinite dimensions.
It contains no points or rectangles. Union with empty bounds returns the other
operand; a disjoint intersection returns empty bounds. Assigning `Size.Empty`
clears a rectangle. Other setters, offsets and inflation reject empty bounds.
Scaling empty bounds preserves emptiness. Contraction beyond either dimension
also produces empty bounds, as does inflation that produces a NaN dimension.

Instance operations mutate a struct copy. Static `Intersect`, `Union`, `Offset`
and `Inflate` return the result without modifying their arguments. Negative
scale factors reflect bounds about the origin and keep dimensions nonnegative.
Equality operators use numeric equality; `Equals` treats corresponding NaNs as
equal. `Parse` reads invariant numeric text or `Empty`; `ToString` respects the
requested culture and uses semicolons where the decimal separator is a comma.

TypeConverter metadata reads invariant input and formats culture-aware output.
ValueSerializer metadata provides invariant XAML serialization. Malformed token
sequences fail with `InvalidOperationException`; invalid numeric tokens fail with
`FormatException`. These behaviors were checked against the official runtime.

The former RPF `Deconstruct` remains available for source compatibility.
Both `Transform(Matrix)` overloads enclose the affine image in axis-aligned bounds.
They follow the matrix's retained classification for specialized and general
arithmetic, including nonfinite inputs and signed zero. See [matrix contracts](matrix-contracts.md)
and the published WPF [`Rect`](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Rect.cs)
and [`MatrixUtil`](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/MatrixUtil.cs) implementations.
Focused coverage lives in `tests/RPF.WindowsBase.Tests/RectContractsTests.cs` and
`MatrixContractsTests.cs`.

On 19 November 2026, the full WindowsBase `net10.0` test suite passed 2,840 of
2,840 tests with no skips on Fedora 45 under headless Weston, from a fresh source
build. This does not establish Windows runtime coverage for the latest rectangle
changes, native visual parity, or full WPF compatibility.
