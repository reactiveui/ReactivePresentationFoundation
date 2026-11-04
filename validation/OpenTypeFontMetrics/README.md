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

Supported locations are filesystem URIs and parts in a package already
registered in `PackageStore`. Filesystem handling follows WPF's `Uri.IsFile`
behavior, including Windows UNC paths; these paths can access network file
shares. The loader does not issue HTTP/FTP requests or discover application
resources. An unsupported location fails explicitly.

The source captures `XpsLoadingContext.ActivePackageUri` at construction and
checks it before opening either a filesystem resource or package part. This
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
