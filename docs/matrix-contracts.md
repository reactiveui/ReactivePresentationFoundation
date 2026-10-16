# Two-dimensional affine transformations

`System.Windows.Media.Matrix` transforms points using:

```text
x' = x × M11 + y × M21 + OffsetX
y' = x × M12 + y × M22 + OffsetY
```

Vectors use the same linear coefficients and omit translation. Point and vector
array overloads replace each element in place; null arrays are accepted.
General point transforms add the displacement before the second axis product,
preserving the official runtime's observable floating-point rounding order.
`default(Matrix)` is the identity transformation. Setting any coefficient on a
default value first preserves the remaining identity coefficients. Copies mutate
independently.

`first * second`, `Multiply(first, second)`, and `first.Append(second)` apply
`first` and then `second`. `Prepend` reverses this order. Rotation and skew angles
are in degrees. Centered scale and rotation keep their center fixed.

`HasInverse` uses WPF's absolute near-zero determinant threshold. `Invert`
rejects singular or near-singular matrices and leaves the original value intact
on failure. Exact operators and NaN-aware value equality follow the same
conventions as the other geometry value types.

Parsing and converter input use invariant coefficients or the `Identity` token.
Formatting respects the requested culture; cultures using decimal commas get
semicolon-separated coefficients. The value serializer always uses invariant
text. Empty or incomplete token sequences fail with `InvalidOperationException`;
invalid numeric tokens fail with `FormatException`.

`Rect.Transform` returns or mutates the smallest axis-aligned rectangle enclosing
the transformed corners. Empty rectangles remain empty. Axis-aligned scale and
translation preserve the rectangle's direct dimension arithmetic.

The contract is independently implemented using affine algebra. Public member
coverage comes from the .NET 10 WindowsDesktop reference pack; focused tests are
in `tests/RPF.WindowsBase.Tests/MatrixContractsTests.cs`. Public runtime observations
of identity and near-singular inversion are recorded with the geometry oracle in
`validation/GeometryContracts/records/official.json`.
