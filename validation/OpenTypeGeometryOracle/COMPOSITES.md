# Controlled composite outline evidence

This is an internal, unhinted, default-instance outline subset. It does not complete
`GlyphTypeface`, remove inventory entries or claim general DirectWrite, geometry-bounds,
pixel, hinting, variation or cross-platform public parity.
Observed native host: Windows NT 10.0.26300.0 x64, `dwrite.dll` file version
10.0.26100.1; the .NET and Windows Desktop runtimes are pinned to 10.0.13.
The OS DirectWrite implementation is not pinned by that runtime setting.

## Supported integer-transform extension

An additional 540 independently bounded fixtures over the same four units/em and
seven rendering sizes compare **15120 native geometries** directly with the actual
adapter and mathematical assembler. The corpus exhausts all 256 four-coefficient
matrices over `{-2, -1, 0, 1}`, adds 16 compact axis and four compact uniform layouts,
64 nested cases, 180 ordinary-attachment cases, 16 all-off-curve components and four
inclusive signed-word product/transformed-point boundary fixtures. Signed byte and
word arguments, default/unscaled offsets and ignored rounding flags are represented.
Zero and singular matrices are included; the observed native path retains their
degenerate figure commands.

Every accepted coefficient is an exact integer in F2DOT14. Inputs, intermediate
assembled points and translations stay integral, so each native 1/64 product
quantization is exact.
Every individual matrix product and their transformed sum are checked against the
signed-word range **before** translation or attachment alignment, in addition to
the existing cached-node, translation and corrected-root checks. Regressions pin
product overflow hidden by cancellation and transformed overflow hidden by a later
translation, while the unrestricted mathematical assembler keeps succeeding.

Fractional matrices round each coefficient product separately to 1/64 design unit,
with ties away from zero, before summation at each component edge. The rounded
products and their sum must remain in the signed-word domain. Fractional-transform graphs are limited
to 20 component edges per path. `SCALED_COMPONENT_OFFSET` remains rejected
with any nonidentity matrix, including ordinary point attachments where the OpenType
specification ignores that flag. This conservative flag combination has not been
enabled by the corpus. Identity matrices retain their previously verified flags.

An independent native matrix compared 651459 geometry coordinates bit for bit,
including positive and negative ties, nested and attached components, implied
points, absent and zero-contour components, and the smallest accepted scales.
The checked-in oracle also compares both accepted signed-word rounding boundaries.

## Previously verified identity subset

The native oracle compares 104 independently bounded fixtures over four units/em
values (16, 1000, 2048, 16384) and seven rendering sizes: **2912 geometries**. It
compares actual adapter figure counts, starts and ordered line/cubic commands with
genuine WPF 10.0.13, as well as the existing mathematical assembler.

Fixtures cover all exact-identity transform layouts; signed byte/word XY offsets;
default, scaled, unscaled and integer-rounding flags; nested polygon and quadratic
children; every 3-by-3 ordinary parent/child point pair; and six child point indices
across a nested two-contour polygon/curve glyph. Attachment indices refer to real
points before implied quadratic point insertion. Header bounds for these fixtures
are independently computed from their declared control-point placements.

Production support is deliberately restricted:

- Each F2DOT14 coefficient product on assembled real points is rounded separately
  to 1/64 design unit before summation and signed-word range validation.
- XY offsets are integers; ordinary attachment translations must also stay in the
  signed-word domain.
- Attachments may reference only previously appended ordinary parent points and
  ordinary child points. Future/current-component and phantom references are rejected.
- In a verified `USE_MY_METRICS` graph, the last flagged component at each level
  selects the next metric source; selection stops at the current glyph when none
  is flagged. Its declared x minimum minus its raw left side bearing supplies the
  origin; placement offsets do not. These graphs allow at most three component
  edges per path and two children per glyph, support XY and ordinary real-point
  placement, and require identity transforms on flagged components. Singleton
  contours retain their attachment points, and present zero-contour leaves clear
  the outline after validation.
  Other metric-inheritance combinations,
  conflicting offset flags and nonidentity matrices with the scaled-offset flag
  remain unsupported.
- Present zero-contour component leaves clear the outline; absent component records
  supply one on-curve origin point for placement and attachment in graphs bounded to
  three component edges per path and two children per glyph. Singleton contours retain their real points
  for attachments and emit no figures. Composite graphs containing singleton
  contours, absent components, inherited metrics or fractional transforms must declare sufficient simple and composite point and contour limits
  and component depth. Declarations above 65526 simple or composite points,
  or 65531 component elements, are outside the verified subset. Actual flattened
  outlines above 32758 points with absent components, metric flags or fractional transforms, or 32767
  points with singleton contours alone, remain conservatively unsupported.
- Raw and every cached/placed intermediate point must remain in -32768..32767 on
  both axes. The final horizontally corrected root points must remain in that range.

An opt-in `OpenTypeGlyphOutline.CreateWithSignedWordRange` checks each node before
it enters the assembly cache and checks attachment translations before copying.
The existing mathematical `Create` keeps its previous finite-double behavior.
Negative tests demonstrate a nested child leaving the domain and returning in range
in the root, and an attachment translation of 64000 whose final points remain in range.
Both are explicitly rejected by the rendering subset while mathematical assembly
continues to succeed.

Independent expansion budgets count aggregate cached storage, not just unique raw
points. A shared-child DAG pins the exact boundary: 21 stored points, seven stored
contours, four emitted quadratic segments, four component operations and depth two.
Reducing any dimension by one fails before a geometry is returned.

## Broader observations, not production support

`CompositeGoldens.txt` contains **41 fixed native design-space path observations**.
Tests compare every point at em sizes 1, 13 and 1000. These are controlled probes with
independently declared header bounds; some intentionally exercise invalid/conflicting
flags, non-prior point references or unresolved phantom semantics. Their observed
acceptance does not make those domains part of the production contract.

The probes establish distinctions that the mathematical affine assembler does not emulate:

- Component products are quantized separately to 1/64 design unit before summing.
  With raw point `(51, 1)` and all matrix coefficients `1/128`, the observed result
  is `27/64` on each axis; rounding the combined exact sum would give `26/64`.
  Positive/negative product ties round away from zero. Nesting repeats quantization.
- For observed scaled offsets, magnitudes are the maxima of absolute coefficients
  in each matrix column. They do not apply a full affine rotation/shear to the offset.
  Reflection, rotation, dominant-cross and equal-cross probes distinguish the policies.
- `ROUND_XY_TO_GRID` then rounds offsets to integer design units with ties toward
  positive infinity: `0.5 -> 1`, `1.5 -> 2`, `-0.5 -> 0`, `-1.5 -> -1`.
  This differs from the 1/64 product/offset tie rule and remains the same across the
  tested rendering sizes.
- `USE_MY_METRICS` uses the transformed child metric origin without XY translation.
  A third-scale metric origin retains its 1/64 fraction. The last flagged component
  wins in the two-flagged-component probe; public WPF raw side-bearing/advance access
  does not expose that effective outline origin.
- Child horizontal phantom attachments reflect the child side bearing and advance.
  With explicit vertical metrics, observed vertical phantom x is half the advance
  width and vertical positions reflect top bearing/advance height.
- Numeric parent indices after the final real-point range expose component-buffer
  phantom state in these probes. They are not explained by a verified general root
  phantom model. Current-component point indices also differ from prior-parent indices.
- A present zero-contour component clears the entire native composite in the tested
  positions, nested combinations and ordinary real-point attachments. The bounded
  adapter supports these cases while still validating the whole graph and its limits.
  An absent glyph record behaves differently in point numbering and can depend on
  the font's maxp limits; the bounded adapter supports it under the limits above.

These are empirical observations, not an exhaustive native scaler specification.
Remaining work includes generalized
effective metric/phantom propagation, nested phantom attachments, remaining
singleton-component cases, variable instances and non-TrueType formats.

Primary contracts: [OpenType composite glyph format](https://learn.microsoft.com/en-us/typography/opentype/spec/glyf),
[horizontal metrics and phantom origins](https://learn.microsoft.com/en-us/typography/opentype/spec/hmtx),
and [DirectWrite outline API](https://learn.microsoft.com/en-us/windows/win32/api/dwrite/nf-dwrite-idwritefontface-getglyphrunoutline).
The pinned WPF geometry sink widens native float points; it does not specify the
native component arithmetic described above.
