# Managed SFNT metrics foundation

`System.Windows.Media.OpenTypeFontMetrics` is an internal, standalone SFNT reader.
It copies validated default-instance character mappings and horizontal metrics;
it does not retain the input buffer or invoke native font libraries.

Supported input is standalone TrueType or OpenType SFNT with `head`, `maxp`,
`hhea`, `hmtx`, and a Unicode `cmap` in format 4 or 12. Full-repertoire maps take
precedence over BMP maps; equal-ranked records use the first record consistently.
Character lookup returns glyph zero for missing characters and invalid Unicode
scalars. Advances and signed left side bearings remain in font design units.

The reader checks directory ranges, table overlap, required table lengths,
metric counts, mapping ranges, and glyph IDs before publishing data. Format-4
maps occupy at most 65,536 entries. Format-12 group allocation is bounded by
both the subtable size and the maximum number of disjoint Unicode groups.

This is not a complete font validator. It does not verify checksums or outlines,
decode collections/WOFF, perform shaping, or apply variable-font adjustments.
It adds no public WPF API and establishes no Glyphs/GlyphTypeface parity claim.

## URI loading

`OpenTypeFontSource` adds a bounded URI-to-snapshot path composed with the metric
reader. Its constructor accepts an absolute URI without a font-face fragment
and requires an explicit positive byte budget. Relative URI resolution and
collection face selection belong to the eventual caller.

Supported locations are filesystem URIs, parts in a package already
registered in `PackageStore`, and simple entry-assembly generated application
font resources when no package is registered. Filesystem handling follows WPF's
`Uri.IsFile` behavior, including Windows UNC paths; these paths can access network
file shares. Unregistered application content files, component-assembly resources,
and HTTP/FTP requests remain unsupported.

The source captures `XpsLoadingContext.ActivePackageUri` at construction and
checks it before opening a filesystem resource, package part or application resource. This
preserves containment for deferred loads after the ambient XPS context ends.
The existing XPS boundary compatibility switch continues to apply.

For a package part whose content type is exactly
`application/vnd.ms-package.obfuscated-opentype`, the loader decodes the first
32 bytes with the reverse canonical GUID byte order from its dashed GUID
filename. Selection uses the content type, rather than the `.odttf` extension.
The behavior follows pinned WPF v10.0.13
[FontSource](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontSource.cs)
and
[DeobfuscatingStream](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/IO/Packaging/DeobfuscatingStream.cs).

`OpenTypeFontData` owns the decoded source bytes, validated metric data, and
resolved source URI. Each `OpenRead()` call returns a separate read-only stream
over the retained source snapshot. Source streams are disposed by the loader;
the registered package remains owned by the registering caller. The bounded
read helper leaves caller-supplied streams open, supports fragmented/nonseekable
input, and detects over-budget input with at most one lookahead byte.

## Raw face metadata

`OpenTypeFontData.ReadMetadata()` inspects the owned snapshot through
`OpenTypeFontMetadata`. It reuses the SFNT directory validation and reads raw
`head` revision/style/scale fields and `hhea` line metrics. `OS/2` and `post`
remain explicitly absent when their tables are missing. Metadata inspection is
separate from font loading, so malformed optional metadata does not change the
existing metric-only loader's behavior.

The reader supports `OS/2` versions 0 through 5 with version-specific minimum
lengths. The legacy 68-byte version-0 layout is accepted without its missing
typographic/Windows metric tail; partial tails of 69 through 77 bytes are
rejected. Letter heights appear only for version 2 or later, and optical sizes
only for version 5. Extra bytes in an older layout never make newer fields
appear. Weight, width, embedding and selection flags remain uninterpreted raw
values, including historically reserved bits. Decoration and line metrics stay
in design units, optical sizes in TWIPs, and fixed-point fields remain signed
16.16 integers.

For `post` versions 1, 2, 2.5 and 3, only the common 32-byte header is consumed.
The reader does not validate or decode version-specific glyph-name payloads.
Unknown `OS/2` or `post` versions fail explicitly. This is not full font
validation, WPF metric normalization, localized naming, or a public
`GlyphTypeface` implementation. WPF fallback selection, outlines, subsetting,
collections, style simulation and variable-instance adjustments remain work.

Layouts follow the OpenType
[OS/2](https://learn.microsoft.com/en-us/typography/opentype/spec/os2),
[post](https://learn.microsoft.com/en-us/typography/opentype/spec/post),
[head](https://learn.microsoft.com/en-us/typography/opentype/spec/head), and
[hhea](https://learn.microsoft.com/en-us/typography/opentype/spec/hhea) tables.

## Raw naming records

`OpenTypeFontData.ReadNames(maximumDecodedCharacters)` reads a bounded immutable
name-table snapshot. Name formats 0 and 1 are supported. Record and language-tag
arrays, storage boundaries, every string range and format-1 language-tag
reference are checked before use. An invalid tag reference retains the raw record
with `HasValidLanguageReference == false` and null text; it does not invalidate
neighboring records or silently select another language. Missing tables are distinguished
from present empty tables by a nullable `Format` property.

Unicode-platform encodings 0 through 4 and Windows-platform encodings 0 through 6
and 10 are decoded as strict UTF-16BE. Malformed surrogate sequences and odd Unicode
byte lengths fail explicitly. Source-backed `ReadNames` also decodes Macintosh Roman
records using the .NET code page, while direct `OpenTypeFontNames.Parse` calls leave
that decoding disabled by default. Other encodings retain their record identifiers,
source order, byte lengths and storage-relative offsets, with `Text == null`.
Unsupported records do not discard adjacent supported records; the complete font source
remains available from the owning snapshot for future decoder extensions.

The caller supplies a positive total decoded UTF-16 code-unit budget. Language
tags and every decoded repeated record consume that budget, even when records share
encoded storage. This prevents overlapping record ranges from multiplying
decoded allocations without a bound. Empty supported text is preserved as an
empty string, distinct from unsupported encoding or an invalid tag reference. Unusable
records are not decoded or charged to the text budget. Decoded values and collection
contents remain immutable and independent of the parser input buffer.

Language IDs, language-tag spelling and name IDs remain raw. This slice does not
validate BCP 47 syntax or registration, project LCIDs into `CultureInfo`, select
preferred family/face IDs, or implement WPF localization/fallback dictionaries.
Layouts follow the OpenType
[name table](https://learn.microsoft.com/en-us/typography/opentype/spec/name).

## Raw vertical metrics

`OpenTypeFontData.ReadVerticalMetrics()` reads the optional `vhea`/`vmtx` pair.
When both are absent it returns null; an orphaned table is malformed. The
reader validates supported `maxp` layouts and a nonzero glyph count, the full
36-byte `vhea` header, zero reserved/metric-format fields, long-metric counts,
and the complete required metric arrays. Standalone metadata fixtures need
only `maxp`, `vhea` and `vmtx`; no outline or horizontal tables are consumed.

Both `vhea` 1.0 (`0x00010000`) and 1.1 (`0x00011000`) are supported. Version 1.0
has a reserved zero line-gap field; version 1.1 exposes its signed typographic
line gap. Header line fields and declared extrema remain raw. Extrema are not
verified against glyph outlines.

Advance heights remain unsigned design units and top side bearings signed
design units. For glyphs beyond the long-metric array, the last advance is
repeated and bearings come from the trailing short array. The immutable
expanded arrays are bounded by the 16-bit glyph count, including the maximum
65,535-glyph case. Accessors reject out-of-range indices; input bytes are not
retained.

This slice does not synthesize absent vertical metrics, evaluate `VORG` or CFF
vertical origins, derive bottom bearings from glyph boxes, apply variations,
or implement public `GlyphTypeface` APIs. Layouts follow OpenType
[vhea](https://learn.microsoft.com/en-us/typography/opentype/spec/vhea) and
[vmtx](https://learn.microsoft.com/en-us/typography/opentype/spec/vmtx).

## Raw TrueType glyph graphs

`OpenTypeFontData.ReadGlyphGraph(glyphId, limits)` decodes one requested glyph
and its reachable component graph. It accepts standalone TrueType SFNT with
`head`, a complete version-1.0 `maxp`, `loca` and `glyf`. Both short (stored
offsets multiplied by two) and long `loca` forms are validated, including the
extra final entry, monotonicity and bounds against the complete glyph table.
Collections, compressed fonts, CFF/CFF2 outline containers, alternate location
formats and nonzero `glyphDataFormat` fail explicitly.

An empty `loca` interval has no header or bounds. It differs from a present
zero-contour header, which can retain instructions. Simple glyphs expose their
strictly increasing contour endpoints, expanded logical flags and exact signed
delta coordinates. Flag-repeat counts mean additional entries; the storage-only
repeat bit is cleared in the expanded flags. On/off-curve points are retained
without adding implied midpoint points or closing curves.

Composite nodes retain source-order component records, signed byte/word XY
arguments or unsigned point-number arguments, raw signed F2DOT14 coefficients,
and all nonreserved placement/metric/overlap flags. The first component requires
XY arguments, child glyph IDs are checked, and transform-layout flags must be
mutually exclusive. Any negative contour count selects the composite layout;
minus one is recommended by OpenType rather than required. An instruction flag
on any component causes instructions to be read after the final component.
Instructions are copied and bounded, never executed.

Traversal is iterative and memoized, with active-path cycle detection. Every
call requires limits for unique glyph nodes, decoded simple points, component
records, copied instruction bytes and component-edge path depth. Cache hits also
check completed subtree height, so a subtree first reached by a shorter path
cannot bypass a later deeper-path limit. Limits are charged before allocating
their corresponding data. The complete location/state indexes are independently
bounded by the font's 16-bit glyph count. `maxp` declared maxima are not trusted
as allocation or traversal limits.

All returned collections are read-only snapshots independent of the input.
Only reachable glyph payloads are decoded; unrelated glyph bodies are outside
that call's validation. Header bounds are retained, not recomputed from points.
This is a raw binary/graph decoder rather than a full semantic font validator.
Point-attachment target indices and phantom points are not resolved. Transform
application, offset-policy interpretation (including conflicting scaled/unscaled
flags), metric inheritance, hinting, variation deltas, contour/path generation,
subsetting and public `GlyphTypeface` outline parity remain separate work.
Budgets count unique decoded graph data, not a hypothetical flattened expansion;
any future flattening consumer needs its own expanded-instance/point limits.

Fixtures exercise both location widths; signed byte/word/zero deltas; repeated
flags; empty/zero-contour distinctions; unsigned attachment arguments; all raw
matrix layouts; earlier-component instruction flags; shared DAGs; cycles;
cached-depth checks; every resource bound; malformed records/indexes and all
nonempty truncations of simple/composite samples. Layouts follow OpenType
[glyf](https://learn.microsoft.com/en-us/typography/opentype/spec/glyf),
[loca](https://learn.microsoft.com/en-us/typography/opentype/spec/loca) and
[maxp](https://learn.microsoft.com/en-us/typography/opentype/spec/maxp).

## Unhinted design-space contour assembly

`OpenTypeFontData.ReadGlyphOutline(glyphId, readLimits, expansionLimits)` composes
the raw decoder with `OpenTypeGlyphOutline`. The result is immutable closed
contour commands: a start point followed by exact line or quadratic segments,
interpreted using nonzero winding. It is independent of dispatcher objects and
does not yet construct WPF `Geometry` instances. Coordinates remain font design
units with positive y upwards; em scaling, baseline-origin policy and y inversion
belong to the later rendering adapter.

Composite assembly applies the OpenType F2DOT14 coefficient order to child
points. Explicit scaled offsets are transformed; explicit unscaled offsets,
absent offset-policy flags and conflicting scaled/unscaled flags use the
recommended Microsoft/Apple unscaled default. For ordinary point attachments,
the child point is transformed first, then translated to the already appended
parent point. Component contour order and winding are retained. Pixel-grid
rounding flags do not round this explicitly unhinted design-space output.

Attachments in a glyph's four phantom-point slots throw `NotSupportedException`.
Indices beyond both real and phantom points are malformed. This distinction
avoids inventing effective font metrics, missing-vertical-metric fallbacks or
`USE_MY_METRICS` phantom positions. Hinting, metric inheritance, style simulation
and variation adjustments are not applied.

Simple contour conversion handles first-on-curve, last-on-curve and all-off-curve
starts. Consecutive off-curve controls create implied on-curve midpoints, and
final off-curve controls close with a quadratic to the start. Singleton contours
retain their degenerate mathematical form; empty glyph data remains empty.
Quadratics are not approximated by line flattening. Midpoint calculation avoids
overflowing a finite result and preserves equal subnormal operands.

Assembly is iterative and memoized, including subtree-height checks on cache
reuse. Independent limits bound the sum of all cached assembled point slots,
cached contour endpoint slots, emitted segments, actual component operations
and component-edge depth. Cached child reuse still charges all point/contour
copies made in each assembled parent. Buffers are planned and charged before
allocation; nonfinite transforms or translations fail before output publication.
These expansion limits are separate from the raw decoder's unique-data limits.

Tests pin affine rotation/reflection/shear, offset policies, transformed point
alignment, nested placement, all contour closure cases, phantom/invalid indices,
doubling-DAG expansion costs, cached depth, exact/exhausted limits, immutable
source-backed access and deep finite/overflow/subnormal arithmetic. This is an
internal mathematical contour stage, with no public `GlyphTypeface` outline
parity claim. WPF 10.0.13 oracle verification of logical origin, pixel policy and
native precision remains necessary before wiring a public outline API.

The focused TUnit executable source-links the production reader, so the
synthetic fixtures test the actual implementation without exposing internals.
Fixtures contain only the five tables read by this foundation; they are not
renderable fonts. They independently specify format-4 direct and indexed maps,
format-12 supplementary mappings, and compressed horizontal metrics.

Run from the repository root, using an absolute settings path because MTP's
test-host working directory can differ from the launching shell:

```powershell
dotnet run --project validation/OpenTypeFontMetrics/FocusedTests/FocusedTests.csproj -- --coverage --coverage-settings C:\Projects\GitHub\ReactiveUI\RPF\validation\OpenTypeFontMetrics\coverage.config --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory C:\Projects\GitHub\ReactiveUI\RPF\validation\OpenTypeFontMetrics\results
```

The coverage configuration includes the focused test assembly because it
contains the source-linked production reader. Query the resulting Cobertura
report with Mtpunittestmcp's `get_class_coverage` for
`System.Windows.Media.OpenTypeFontMetrics`.

Binary layouts follow the OpenType specification:
[SFNT organization](https://learn.microsoft.com/en-us/typography/opentype/spec/otff),
[cmap](https://learn.microsoft.com/en-us/typography/opentype/spec/cmap), and
[horizontal metrics](https://learn.microsoft.com/en-us/typography/opentype/spec/hmtx).
