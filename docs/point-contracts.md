# Mutable Point coordinates

`System.Windows.Point` now supplies the canonical mutable WPF coordinate
contract. `X` and `Y` have ordinary setters; `Offset` changes a point in place,
while arithmetic and matrix transformations return values. Coordinates accept
negative, infinite and NaN values.

```csharp
var location = new Point(x: 12, y: 24);
location.Offset(offsetX: 3, offsetY: -2);
Point translated = location + new Vector(5, 1);
Vector difference = translated - location;
```

Point-to-vector conversion preserves the two components. Point-to-size
conversion uses their absolute values. `==` and `!=` use IEEE comparisons, so NaN
coordinates compare unequal; `Equals` treats corresponding NaN coordinates as
equal. Hashing follows value equality. Matrix multiplication delegates to the
affine Matrix transformation path, including its identity handling.

`Point.Parse` and `PointConverter.ConvertFrom` use invariant numeric text.
`ToString`, `IFormattable` and converter output use the requested culture,
selecting a semicolon when the decimal separator begins with a comma. The
composite formatting path honors `ICustomFormatter` for both numeric coordinates
and the separator character, preserving the provider's observable callback order.
The converter supports base component-model conversions such as input
`InstanceDescriptor` values. `PointValueSerializer` writes and reads invariant
XAML text. Null serializer input throws `NotSupportedException`, while missing
parse components and malformed separators throw `InvalidOperationException`.

## Compatibility and validation

The implementation replaces RPF's earlier readonly record with the canonical
mutable struct and lowercase constructor argument names `x`/`y`. The existing
coordinate `Deconstruct` method remains as an additive RPF convenience. Earlier
RPF binaries or sources relying on record-generated interfaces, init-only setter
metadata, uppercase named constructor arguments or record-formatted text need
rebuilding and, where applicable, source updates. Struct `with` expressions and
ordinary coordinate deconstruction remain supported by C#.

The eight [focused tests](../tests/RPF.WindowsBase.Tests/PointContractsTests.cs) cover
mutation/copying, displacement algebra, affine transformation, NaN equality,
formatting, component-model descriptors, metadata discovery and serializer/error
behavior. The shared [geometry public API probe](../validation/GeometryContracts/Program.cs)
compares the same genuine-reference compiled caller against official managed WPF
and RPF. All eight focused Point tests pass; the containing product and test
projects build with zero warnings or errors. All 422 ordered shared geometry
records match byte for byte, including 85 Point-labelled observations; the
separate custom-formatting actor also matches output and callback traces.

After building the WindowsBase test project, rerun the Point tests with:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet tests/RPF.WindowsBase.Tests/bin/Release/net10.0/RPF.WindowsBase.Tests.dll \
  --treenode-filter '/*/*/PointContractsTests/*'
```

These managed Linux checks do not establish native Windows/macOS
rendering parity or complete framework compatibility.
