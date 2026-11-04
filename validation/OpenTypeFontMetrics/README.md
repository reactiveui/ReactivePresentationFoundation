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
