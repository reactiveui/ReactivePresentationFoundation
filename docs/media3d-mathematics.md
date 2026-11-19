# Media3D mathematics

RPF provides independently authored `System.Windows.Media.Media3D` value types:
`Point3D`, `Point4D`, `Vector3D`, `Size3D`, `Rect3D`, `Quaternion` and `Matrix3D`,
with their public constructors, arithmetic, conversions, parsing, formatting
and `TypeConverter` classes checked against installed WPF public reference metadata.
This mathematical foundation does not itself provide Viewport3D rendering.

The [Media3D scene foundation](media3d-scenes.md) builds transforms, cameras,
model/material graphs and typed collections on these value types. Native viewport
rendering has separate integration and validation gates.

## Coordinates and composition

Components use `double`. Matrices use row vectors: translation is `OffsetX`,
`OffsetY` and `OffsetZ` in the fourth row. `Append(B)` changes `A` to `A * B`,
so a point encounters A before B; `Prepend(B)` changes it to `B * A`.
`Translate`, `Scale` and `Rotate` append, while their `Prepend` variants prepend.
Centered scale and rotation preserve the specified center before any subsequent
translation. Quaternion axis-angle constructors and `Angle` use degrees.

```csharp
using System.Windows.Media.Media3D;

var transform = Matrix3D.Identity;
transform.ScaleAt(new Vector3D(2, 2, 2), new Point3D(1, 0, 0));
transform.Translate(new Vector3D(10, 0, 0));
Point3D result = transform.Transform(new Point3D(2, 0, 0)); // (13, 0, 0)
```

A default `Matrix3D` or `Quaternion` is identity. An explicitly constructed
all-zero matrix or quaternion remains an all-zero value. Point transforms
include translation; vector transforms use the upper-left three-by-three
matrix and exclude translation. Array overloads transform existing arrays in
place.

`Invert` computes a general four-by-four inverse, including projective matrices.
It throws `InvalidOperationException` for singular matrices, nonfinite inputs
or nonfinite resulting inverses, and preserves the original matrix on failure.
`HasInverse` uses that inversion decision, including finite tiny scales for
which a direct double determinant may underflow.

`Transform(Point3D)` requires an affine matrix and throws for a nonaffine matrix,
following the installed public XML documentation. Use `Point4D` to retain
homogeneous W for projection; its transform does not perform perspective division.
The Windows oracle described below must resolve whether the WPF Point3D XML
contract differs from current runtime behavior.

## Bounds, equality and text

`Size3D` represents nonnegative extents or `Empty`. `Rect3D` represents inclusive
axis-aligned bounds or `Empty`; a zero-sized rectangle is a valid point, distinct
from empty bounds. Union, intersection, containment and offsets preserve that
distinction. Component mutation of empty sizes or bounds is rejected.

Equality operators compare components exactly, with NaN unequal to itself.
Value `Equals` uses `Double.Equals`, so matching NaN components compare equally.
Component hashes follow value equality. These are mutable value structs: store
copies when a stable value is required. They contain no shared mutable arrays or
native resource handles.

`Parse` accepts invariant numeric text separated by commas or whitespace.
`ToString(provider)` uses the selected culture, with semicolons separating
components in decimal-comma cultures. The `Point3DConverter` parses invariant
input even when a different culture is supplied; its string output uses the
supplied culture. `Identity` and `Empty` are
reserved representations for the relevant types.

```csharp
Point3D point = Point3D.Parse("1.5,2.5,3.5");
string french = point.ToString(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
// "1,5;2,5;3,5"
```

## Verification and compatibility limits

Point containment in `Rect3D` compares each coordinate to the computed upper
edge, matching the [published WPF 10 implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Rect3D.cs).
On 18 November 2026, two focused RPF tests passed on Fedora 45 for infinite edges,
NaN and a large finite rounding case. The showcase's infinite-edge example passed
its Weston smoke test. The expanded WPF oracle cross-built, but these cases have
not been executed on Windows WPF or RPF.

`Rect3D.Union` also calculates its extents from the rounded endpoints, as the
same WPF source does. A width of one at `1e16`, for example, can round to zero
when unioned with identical bounds. Two focused union tests and the showcase
smoke test passed on Fedora 45 on 18 November 2026. The expanded WPF oracle
cross-built, but the union case has not been run on Windows.

The point overload constructs bounds from two identical endpoints. For an
infinite point coordinate, subtracting the endpoints yields a NaN extent. Three
union tests and the showcase smoke test passed on Fedora 45 on 18 November 2026;
the WPF oracle cross-built but has not run on Windows for this case.

`Rect3D.Intersect` preserves negative-zero extents produced by endpoint
subtraction, following the same published WPF source. Two focused intersection
tests and the showcase smoke test passed on Fedora 45 on 18 November 2026. The
WPF oracle cross-built; Windows runtime comparison remains pending.

`Vector3D` division and the final normalization step use reciprocal
multiplication as in the [published WPF 10 source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Vector3D.cs).
That can overflow the reciprocal of a subnormal divisor and can round
differently from direct component division. On 19 November 2026, two focused
tests, twelve existing 3D math tests, and the showcase smoke test passed on
Fedora 45. The WPF showcase and expanded oracle cross-built; Windows runtime
comparison remains pending.

`Vector3D.AngleBetween` uses the half-angle calculation in the same WPF source,
including for nearly parallel and antiparallel directions. On 19 November 2026,
two focused tests, twelve existing 3D math tests, five showcase math tests and
the Weston smoke test passed on Fedora 45. The WPF showcase and oracle
cross-built; Windows runtime comparison remains pending.

The `Quaternion` axis-angle constructor uses ordinary axis length and reciprocal
division, following the [published WPF 10 source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Quaternion.cs).
An axis whose squared length underflows is rejected; an axis whose length
overflows can produce zero vector components. On 19 November 2026, two focused
tests, twelve existing 3D math tests, five showcase math tests and the Weston
smoke test passed on Fedora 45. The WPF showcase and oracle cross-built;
Windows runtime comparison remains pending.

`Quaternion.Angle` likewise follows the published WPF source's ordinary-first
vector magnitude and overflow fallback. On 19 November 2026, two focused tests,
twelve existing 3D math tests, five showcase math tests and the Weston smoke
test passed on Fedora 45. The WPF showcase and oracle cross-built; Windows
runtime comparison remains pending.

`Quaternion.Normalize` uses the ordinary squared magnitude first and scales
only after overflow, as in the same WPF source. A tiny nonzero magnitude can
therefore underflow and produce infinities and NaNs. Two focused tests, twelve
existing 3D math tests, five showcase math tests and the Weston smoke test passed
on Fedora 45 on 19 November 2026. The WPF showcase and oracle cross-built;
Windows runtime comparison remains pending.

`Quaternion.Invert` conjugates and divides by the ordinary squared magnitude,
as in the published WPF source, including underflow and overflow behavior. On
19 November 2026, two focused tests, twelve existing 3D math tests, five
showcase math tests and the Weston smoke test passed on Fedora 45. The WPF
showcase and oracle cross-built; Windows runtime and visual comparison remain
pending.

`Quaternion.Multiply` returns the other operand for a distinguished identity
and evaluates finite products in WPF's component order. On 19 November 2026,
two focused tests, twelve existing 3D math tests, five showcase math tests and
the Weston smoke test passed on Fedora 45. The WPF showcase and oracle
cross-built; Windows runtime and visual comparison remain pending.

Quaternion addition, subtraction and conjugation retain WPF's distinguished
identity behavior, including signed zeros and subsequent multiplication. On
19 November 2026, three focused tests, twelve existing 3D math tests, five
showcase math tests and the Weston smoke test passed on Fedora 45. The WPF
showcase and oracle cross-built; Windows runtime and visual comparison remain
pending.

`Quaternion.IsNormalized` excludes the exact tolerance boundary, as in WPF's
`DoubleUtil.IsOne`. On 19 November 2026, one focused test, twelve existing 3D
math tests, five showcase math tests and the Weston smoke test passed on Fedora
45. The WPF showcase and oracle cross-built; Windows runtime and visual
comparison remain pending.

The seven 3D math value types expose serializable metadata, as in WPF's
generated sources. On 19 November 2026, seven focused cases, twelve existing
3D math tests, five showcase math tests and the Weston smoke test passed on
Fedora 45. The WPF showcase and oracle cross-built. Windows runtime, visual
comparison and serialized-format compatibility remain unverified.

The strict Release build passed with zero warnings and errors. The full
Presentation suite passed **755 of 755 tests for each of net8.0, net9.0,
net10.0 and net11.0 on Linux**, including the eleven mathematical scenarios.
Compiled IL inspection confirmed that the eight readonly-reference matrix
comparers introduce no `ldobj` defensive matrix copies.

These results do not establish Windows or macOS runtime coverage, complete WPF
parity, or performance measurements. WPF `ValueSerializer` types and attributes
are not implemented. Exact empty/NaN edge behavior, converter culture acceptance,
nonunit quaternion rotation and interpolation, antipodal interpolation, normalized
tolerance, and nonfinite numerical behavior still require public WPF runtime
comparison. Finite ordinary affine transforms and the independently checked
homogeneous/inverse fixtures are the verified path.

[`validation/Media3DWpfMathOracle`](../validation/Media3DWpfMathOracle) contains a Windows-only program that records those
public WPF behaviors as JSON. It uses Microsoft's public WPF APIs and does not
inspect implementation code. A standalone copy cross-compiled against the public
Windows WPF references on Linux with zero warnings/errors. It has not executed
on Windows; record the Windows/runtime versions with its output before using
it to tighten compatibility claims.
