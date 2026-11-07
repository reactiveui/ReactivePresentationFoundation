# Bounded TrueType glyph geometry

`OpenTypeGlyphGeometry` is an internal integration of the validated SFNT metrics
and raw glyph readers with real `StreamGeometry`. It supports absent glyph data,
zero-contour glyphs, simple line/quadratic contours, and a verified composite subset
whose individual transform products are integral.
Raw x/y and horizontally corrected x must all remain in **-32768..32767**, inclusive;
values outside this verified range fail with `NotSupportedException` before output.
For composites this restriction applies to every cached intermediate glyph,
every matrix product, transformed point, attachment translation and final origin-corrected root, so an overflowing
child cannot escape validation by returning in range in a parent.
It produces frozen, closed, filled figures with nonzero winding and emits positive
zero for zero-valued glyph coordinates; singleton contours
are omitted, matching the native observation. Two-point contours are retained. Explicit raw
glyph budgets also bound intermediate storage and output. The five-argument reader
accepts independent raw decoding and expansion limits. Expansion budgets charge
all cached flattened point/contour copies, output segments, component operations
and depth; reused children do not bypass them. The four-argument convenience reader
uses raw-budget values as its aggregate expansion caps. No public API or inventory
entry is completed by this work.

The adapter reads metrics and glyphs from the same complete font bytes. It uses
the declared glyph `xMin` minus its horizontal left side bearing as the x-origin
correction. It casts the rendering em size to `float`, divides by 65536 and then
units per em, and multiplies by 65536 in single precision before scaling coordinates.
It multiplies the corrected design coordinates in single precision,
inverts y about the baseline, then widens the coordinates to `double`. Exact
design-space implied points are computed before scaling. Range validation uses widened
arithmetic before output, so extreme accumulated raw coordinates cannot bypass
the signed-word restriction by integer wrapping.

Composites support F2DOT14 coefficients whose individual products with assembled
real-point coordinates are exact integers, signed byte/word integer XY offsets and byte/word ordinary real-point attachments to
previously appended parent points. Default, scaled and unscaled offsets are
equivalent for identity matrices; integer rounding flags do not change placement.
Present zero-contour components clear the result with XY offsets and ordinary real-point
attachments; the graph and expansion limits are still validated. Singleton component
contours retain their attachment points and emit no figures. In a bounded composite,
an absent glyph record supplies one on-curve point at the origin for placement and
attachment and emits no figure. Graphs containing absent components allow at most
three component edges per path and two children per glyph. In a verified metric-bearing
graph, the last flagged component is followed at each level to choose the horizontal
origin. These graphs allow at most three component edges per path and two children per
glyph, support XY and ordinary real-point placement, and require identity transforms
on flagged components. Singleton contours retain their attachment points in these
graphs; present zero-contour leaves clear the outline after validation.
These composites and those containing singleton
contours, absent components or fractional transforms require sufficient declared point, contour and depth limits; declarations above
65526 simple or composite points or 65531 component elements are unsupported.
Actual flattened outlines above 32758 points with absent components, metric flags or fractional transforms,
or 32767 points with singleton contours alone, remain conservatively unsupported.
Fractional-transform graphs are limited to 20 component edges per path.
Nonintegral transform products, nonidentity matrices with the
scaled-offset flag, other metric-inheritance combinations, conflicting flags and nonordinary
attachments fail explicitly. The nonidentity scaled flag remains rejected even on
point attachments, where the specification ignores it, as an explicit unverified combination.
See [composite oracle evidence](COMPOSITES.md) for supported and unresolved policies.

Outside that subset, composite
`ROUND_XY_TO_GRID` rounds offsets in design units in the observed WPF outline path;
`USE_MY_METRICS` can change the outline origin without changing WPF's public raw
left side bearing. The verified identity subset applies this origin in the geometry
adapter, while the mathematical contour assembler remains unchanged. Instructions, variation instances, phantom points, simulations,
font discovery and public `GlyphTypeface` behavior remain outside this adapter.

Nonpositive/nonfinite rendering sizes, sizes that overflow a float, and sizes
whose float em scale is zero are rejected. A drawn scaled coordinate that overflows a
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
would differ. Primary WPF source does not specify the conversion/rounding order;
the bounded simple-curve implementation is justified by controlled native observations.
The [pinned managed entry point](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GlyphTypeface.cs)
also leaves `hintingEmSize` unused for `GetGlyphOutline`.

An expanded empirical oracle now checks 79 independently declared/deterministic
contours across four units/em values and seven rendering sizes (2212 native
geometries), plus three mixed multi-contour arrangements over the same matrix
(84 more). For the tested cases, cubic controls match separately rounded float
products `endpoint * third + control * complement`, with `third = 1F / 3` and
`complement = 1F - third`; using `2F / 3` differs. Implied points are formed in
design space before float scaling. This is observed DirectWrite behavior, not a
Microsoft-specified rounding contract. Within the supported range, every actual
production adapter figure and ordered line/cubic command is also compared directly
with native output; cases outside the range assert explicit rejection. Mixed-contour
cases include glyph-wide minima in omitted singleton contours and multiple curve figures.
Fixed native coordinate goldens additionally exercise the portable RPF geometry path.
This establishes the documented internal subset, not universal DirectWrite precision,
public outline, geometry-bounds, hinting or rendered-pixel parity.

Extrema also reveal native signed-word wrapping after horizontal origin correction.
An ordinary polygon with LSB 32767 wraps its next corrected x 33167 to -32369
before scaling. Dedicated off/off cases expose different overflow behavior for the
initial implied start and intermediate implied endpoints. These observations are
pinned separately; the production adapter rejects the entire overflowing domain
rather than silently returning different coordinates or extrapolating a universal
native-wrap policy. Inclusive boundaries and just-outside raw x/y/corrected-x
regressions pin that restriction.

## Verification

Run the genuine Windows oracle and the shared adapter cases:

```powershell
dotnet run --project validation/OpenTypeGeometryOracle/Genuine/Genuine.csproj -c Release
```

Run the shared cases with RPF geometry after building PresentationCore Release:

```powershell
dotnet run --project validation/OpenTypeGeometryOracle/Portable/Portable.csproj -c Release -p:BuildProjectReferences=false
```

The shared cases check stored float-rounded coordinates, closure/fill/freeze,
empty geometry, explicit unsupported outlines and sizes, coordinate overflow,
malformed input, invalid glyph IDs, resource-limit propagation, and accumulated
integer-coordinate range rejection. The latter uses an explicitly inconsistent-bounds
raw stress glyph, not a native-valid outline fixture. The projects
source-link the internal adapter and readers so tests exercise the same code
against genuine and RPF geometry without adding public surface or friend assemblies.
Coverage settings include the source-linked adapter in `Portable.dll`.

Windows verification: genuine Release **131/131**, RPF portable **84/84**;
the existing mathematical font suite passes **300/300** with its previous behavior.
The new main/validation adapter and opt-in signed-word policy files have 100% line
and branch coverage via TUnit/MTP Cobertura and the TUnit MCP coverage query.
PresentationCore Release net10.0 and net11.0 build with zero warnings/errors.
Linux verification: the same portable Release executable passes **84/84** on
Fedora 45 x64 under WSL, using `/opt/rpf/dotnet/dotnet`. This verifies execution
against RPF geometry on Linux; it is not a Linux source-build claim. No macOS
host was available; this batch makes no platform-wide parity or Native AOT
support claim.
