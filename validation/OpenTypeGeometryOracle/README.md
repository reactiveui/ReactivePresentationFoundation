# Bounded TrueType polygon geometry

`OpenTypePolygonGeometry` is an internal integration of the validated SFNT metrics
and raw glyph readers with real `StreamGeometry`. It supports absent glyph data,
zero-contour glyphs and simple contours whose stored points are all on-curve.
It produces frozen, closed, filled figures with nonzero winding; singleton contours
are omitted, matching the native observation. Two-point contours are retained. Explicit raw
glyph budgets also bound output commands: each stored point contributes at most
one begin/line command. No public API or inventory entry is completed by this work.

The adapter reads metrics and glyphs from the same complete font bytes. It uses
the declared glyph `xMin` minus its horizontal left side bearing as the x-origin
correction. It casts the rendering em size to `float`, divides by units per em in
single precision, multiplies the corrected design coordinates in single precision,
inverts y about the baseline, then widens the coordinates to `double`. Integer
origin subtraction and negation widen to `long` before conversion to `float`, so
extreme accumulated raw coordinates cannot wrap before finite-coordinate checks.

Curves and every composite glyph fail with `NotSupportedException`. Composite
`ROUND_XY_TO_GRID` rounds offsets in design units in the observed WPF outline path;
`USE_MY_METRICS` can change the outline origin without changing WPF's public raw
left side bearing. Neither policy is substituted with the existing mathematical
contour assembler. Instructions, variation instances, phantom points, simulations,
font discovery and public `GlyphTypeface` behavior remain outside this adapter.

Nonpositive/nonfinite rendering sizes, sizes that overflow a float, and sizes
whose float em scale is zero are rejected. A scaled coordinate that overflows a
float is rejected. These are explicit bounded-adapter restrictions: genuine WPF
returns empty geometry for some nonfinite/oversized sizes. They are not public
WPF argument-parity claims.

## Native evidence

`Fixtures/ControlledTrueTypeFont.cs` builds self-authored complete standalone TTFs
with head, hhea, maxp, hmtx, cmap, name, OS/2, post, loca and glyf tables, sorted
directories, per-table checksums and whole-font checksum adjustment. No third-party
font bytes are included. Independent polygon translation and bearing values expose
the origin correction rather than accidentally relying on `xMin == LSB`.

The genuine harness pins Microsoft.WindowsDesktop.App and Microsoft.NETCore.App
to **10.0.13**, with runtime roll-forward disabled. The native cases cover units per
em 16/1000/2048/16384, negative and positive coordinates and bearings, fractional
sizes, and the float integer boundary at 16777217. Separate observations pin a
quadratic's native cubic controls, composite fractional offsets, offset rounding,
inherited metrics, and an empty loca interval.
Zero-contour headers, singleton/two-point contours and two-contour polygons are
also pinned. Each oracle font has a separate temporary directory: WPF caches font
collections by directory, so adding a font later to an already inspected temporary
directory can make native font lookup fail. Sources remain until assembly-end cleanup.

The pinned [WPF glyph geometry sink](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/GlyphRunGeometrySink.cpp)
copies DirectWrite's float line/cubic coordinates into double geometry points;
it does not define quadratic conversion. For a quadratic control `(251, 501)`
between `(50, 0)` and `(451, 0)`, at em size 1000 the observed first native cubic
control is `(184, -333.999969482421875)`. An exact managed quadratic conversion
would differ. The conversion/rounding order belongs to DirectWrite and has not been
reproduced reliably from primary source. The adapter therefore rejects curves.
The [pinned managed entry point](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GlyphTypeface.cs)
also leaves `hintingEmSize` unused for `GetGlyphOutline`.

## Verification

Run the genuine Windows oracle and the shared adapter cases:

```powershell
dotnet run --project validation/OpenTypeGeometryOracle/Genuine/Genuine.csproj
```

Run the shared cases with RPF geometry after building PresentationCore Release:

```powershell
dotnet run --project validation/OpenTypeGeometryOracle/Portable/Portable.csproj -c Release -p:BuildProjectReferences=false
```

The shared cases check stored float-rounded coordinates, closure/fill/freeze,
empty geometry, explicit unsupported outlines and sizes, coordinate overflow,
malformed input, invalid glyph IDs, resource-limit propagation, and accumulated
integer-coordinate overflow. The latter uses an explicitly inconsistent-bounds
raw stress glyph, not a native-valid outline fixture. The projects
source-link the internal adapter and readers so tests exercise the same code
against genuine and RPF geometry without adding public surface or friend assemblies.
Coverage settings include the source-linked adapter in `Portable.dll`.

Windows verification: genuine 49/49, RPF portable 30/30; new adapter 100% line and
branch coverage via TUnit/MTP Cobertura and the TUnit MCP coverage query.
PresentationCore Release net10.0 and net11.0 build with zero warnings/errors.
Linux verification: the same portable Release executable passes 30/30 on
Fedora 45 x64 under WSL, using `/opt/rpf/dotnet/dotnet`. This verifies execution
against RPF geometry on Linux; it is not a Linux source-build claim. No macOS
host was available; this batch makes no platform-wide parity or Native AOT
support claim.
