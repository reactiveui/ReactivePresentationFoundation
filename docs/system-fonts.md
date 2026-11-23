# System fonts

`Fonts.SystemFontFamilies`, `Fonts.SystemTypefaces`, `new FontFamily("Name")`, `new Typeface("Name")` and `Typeface.TryGetGlyphTypeface` resolve through one collection of the fonts installed on the machine. The collection is managed C#, reads font files directly (no DirectWrite, fontconfig or Core Text) and behaves the same on Windows, Linux and macOS.

Verified on Linux. Not verified on Windows or macOS.

## How the collection is built

- The collection is created once, on first use, and is thread-safe (`Lazy` with publication under a lock). All later queries are dictionary lookups.
- Directories read, in this order: the Windows fonts folder and `%LOCALAPPDATA%\Microsoft\Windows\Fonts`; `/usr/share/fonts`, `/usr/local/share/fonts`; `/System/Library/Fonts`, `/Library/Fonts`; `~/.fonts`, `~/.local/share/fonts`, `~/Library/Fonts`; and on Linux and macOS `$XDG_DATA_HOME/fonts` and `<dir>/fonts` for every entry of `$XDG_DATA_DIRS`. Directories are read recursively. Files within a directory are read in ordinal path order, so the result does not depend on the file system enumeration order.
- Files with the extensions `.ttf`, `.otf`, `.ttc` and `.otc` are read. Other formats (`.woff`, Type 1, `.dfont`, bitmap fonts) are ignored.
- Only the headers are read: the SFNT table directory and the `name`, `OS/2` and `head` tables (`name` up to 4 MiB, `OS/2` and `head` their first bytes). Outlines, character maps and metrics are not parsed until a face is used. The three tables are copied into a small synthetic font image and given to the same name and trait parsers that `GlyphTypeface` uses, so names and traits are identical in both places.
- Tests do not depend on the installed fonts: the internal `SystemFontCatalog.UseDirectories` replaces the platform directories with temporary ones holding generated fixture fonts.
- Every face of a `.ttc`/`.otc` collection is read, with its face index (the glyph typeface of face N opens the file with the fragment `#N`). The renderer (Skia) reports the face index of the face it chose in `RPF.Media.ShapedTextRun.FaceIndex`, so the text formatter and the XPS writer open that face of the file.
- A face that cannot be read (truncated file, no `name` or `head` table, unknown signature such as `true`, a name table the reader rejects, no usable family name) is skipped; enumeration never throws for it. A face the header reader accepts can still be refused later by the strict `GlyphTypeface` loader (for example an unsupported cmap or outline profile). `Typeface.TryGetGlyphTypeface` then tries the next nearest face of the family, and when no face of the family opens it behaves like a composite typeface (it returns false).
- Measured on the development machine (Linux, 27 families in 108 faces, one of the files a 3-face collection): the first access to `Fonts.SystemFontFamilies` in a fresh process takes 21 ms including JIT compilation, and reading `/usr/share/fonts` again takes 2 to 3 ms. 400 generated font files are enumerated in 5 ms once warm (the test asserts 5 s at most, so that a slow disk does not fail it).

## Names

- A face's family name is, per language of the `name` table: the weight-width-slope family (ID 21) if present, otherwise the typographic family (ID 16), otherwise the legacy family (ID 1). Its face name comes from IDs 22, 17, 2 in the same order, falling back to the next one that exists.
- Faces are grouped into a family by the English name (`en-us`), or by the first name when there is no English name. A family is listed under its primary name; the family lookup also finds it under every localized name.
- Identical faces (same weight, stretch and style) of one family are listed once; the face from the file that sorts first by ordinal path is kept.
- The Windows locale of a record is taken from its language ID. A record whose locale depends on the host settings (a user-default language ID) is ignored for that name ID, as `GlyphTypeface.FamilyNames` rejects such a font.

## Family lookup

`FontFamily("A, B")` tries the references in order. For each name the collection (a port of `FamilyCollection.LookupFamily`):

1. returns the system composite font when the name is `Global User Interface`, `Global Monospace`, `Global Sans Serif` or `Global Serif`;
2. returns the family with that name in any language, compared ignoring case;
3. otherwise removes trailing words one by one until a family is found, and reads the removed words as a face name (`Arial Bold`, `Segoe UI Semibold`, `Rpf Typo Light`): the face with that name in any language, or a shorter leading part of the words, replaces the requested style, weight and stretch.

If no listed family exists, `Typeface` uses its fallback family (`#GLOBAL USER INTERFACE` by default), then WPF's null family `Arial`. When Arial is not installed (every non-Windows machine) the null family is the Global User Interface composite font.

`FontFamily.FamilyNames`, `GetTypefaces()` and `FamilyTypefaces` describe the first family that resolved. `Baseline` and `LineSpacing` come from the face nearest to normal weight, stretch and style: line spacing is (ascent + descent + line gap) / em and the baseline is (ascent + line gap / 2) / em. Ascent and descent follow `GlyphTypeface.Baseline`/`Height`; the line gap is the typographic gap when the face sets USE_TYPO_METRICS, otherwise the `hhea` gap. Composite families report their own explicit baseline (0.9) and line spacing (1.2).

`GetTypefaces()` lists the faces the font files contain, ordered by stretch, weight and style. Simulated faces are not listed.

## Font locations

`Fonts.GetFontFamilies(location)` and `Fonts.GetTypefaces(location)` read a directory (not recursively, as WPF does) with several fonts, or a file that is a collection with several faces, through the same header reader; unreadable files are skipped. Locations that hold exactly one single-face font keep the strict reader for explicit font locations (bounded profile, unambiguous names, NotSupportedException for anything else), unchanged. A family listed from a multi-font location resolves its faces from that location (`Source` is `<location>#<name>`). `.compositefont` files in a directory, and a `.compositefont` file named as the location, are read as composite fonts (see Composite font files); a location that holds one is served by the collection, not by the strict single-font reader.

## Composite font files

`CompositeFontParser` (internal, `Media/CompositeFontParser*.cs`) reads a `.compositefont` file with `XmlReader`, without reflection or the XAML stack, following the WPF parser: a `FontFamily` element (or a `FontFamilyCollection` whose first `FontFamily` has a known `OS` attribute; RPF presents the newest system, so any known name matches) with `Baseline`, `LineSpacing`, `FontFamily.FamilyNames` (string elements keyed by `x:Key` language), `FontFamily.FamilyTypefaces` (`FamilyTypeface` with `Style`, `Weight`, `Stretch`, the underline, strikethrough, caps height and x-height metrics, `DeviceFontName` and `DeviceFontCharacterMetrics`) and `FontFamily.FamilyMaps` (`FontFamilyMap` with `Unicode`, `Target`, `Scale`, `Language`). Mapping processing instructions that map a namespace to `System`, `clr-namespace:System` namespaces, `mc:Ignorable` namespaces and the `{}` escape of attribute values are honored. A document that is not well formed, has an unknown element or attribute, an invalid value, a missing name or map, a duplicate name or typeface, or a metric that is NaN, negative (baseline) or not positive (line spacing, scale) throws `FileFormatException` (the location is the file URI); metrics above 100 em are clamped. Messages are English only (WPF localizes them).

The collection of a location lists the composite fonts after the physical families (`Fonts.GetFontFamilies`, `Fonts.GetTypefaces`); `new FontFamily(baseUri, "./#Name")` finds a composite font by any of its family names, ignoring case. Its `FamilyNames`, `FamilyTypefaces`, `GetTypefaces()`, `Baseline` and `LineSpacing` come from the file; a baseline or line spacing of zero in the file is taken from the family of the first map. A malformed file in an explicit location is reported with its exception; in the platform font directories it is skipped. `Typeface.TryGetGlyphTypeface` is false for such a typeface, as for the system composite fonts, and its metrics come from the typeface definition nearest to the requested traits.

The maps drive character fallback: for a typeface whose family is a composite font file, or an anonymous family with maps, the text formatter shows a character the first face lacks through `SystemFontCatalog.TryResolveFallbackFace` with the maps of that family (the same ordered substitution as for Global User Interface, which stays the default), and the face of such a typeface for the space is the face its maps give the space. Maps of an anonymous family can change: every change of `FontFamilyMapCollection` bumps an internal version, and the family discards the first mapped family and the baseline and line spacing it derived from it (assigned values stay). WPF keeps the first resolved family after a change; RPF recomputes it so that the metrics follow the maps. An anonymous family without a map is described by Arial, or Global User Interface when Arial is not installed, as in WPF (it threw `NotSupportedException` before).

The four system composite fonts use the same model (`SystemCompositeFont` holds names, metrics, typefaces and maps; the map lookup is shared in `FamilyMapLookup`); their definitions stay in the compact line format of `SystemCompositeFontData`, which is smaller than the XML.

Verified on Linux. Not verified on Windows or macOS.

## Matching and simulations

The nearest face is chosen with `MatchingStyle`, a port of the WPF distance function (stretch scale 11, style scale 7, weight scale 5; then projection on the request, then the larger stretch, style and weight). WPF itself leaves this to DirectWrite (`GetFirstMatchingFont`); the port is the documented behaviour.

The typeface keeps the requested `Weight`, `Style` and `Stretch`. The glyph typeface reports `StyleSimulations`:

- `BoldSimulation` when the requested weight is at least 600 and the chosen face is lighter than 600;
- `ItalicSimulation` when the request is italic or oblique and the chosen face is upright.

`Typeface.IsBoldSimulated` and `IsObliqueSimulated` report these. A glyph typeface with `ItalicSimulation` reports `Style == Oblique`; one with `BoldSimulation` reports `Weight == Bold`.

## Fallback

When no family exists or a character is missing, WPF maps characters through the composite fonts. The four definitions are ported as data from `GlobalUserInterface.CompositeFont` (the newest OS block, `Windows10RS5`), `GlobalMonospace`, `GlobalSansSerif` and `GlobalSerif` (`SystemCompositeFontData.*.cs`: baseline, line spacing, typefaces and every family map with its Unicode ranges, language, scale and target families). Language matching follows `CompositeFontInfo`: the most specific language of the text that a map names selects the maps whose language includes it, plus the maps without a language, in file order.

For a character the collection resolves the map's target families through the installed families. The Windows families are normally not installed on Linux and macOS, so the substitution rule is, in order:

1. the families the map names, in order, when installed and covering the character;
2. the families of a short ordered list for the script of the character (Latin and others: Arial, Helvetica Neue, Helvetica, Liberation Sans, DejaVu Sans, Noto Sans, Cantarell, Ubuntu; right-to-left, symbols/emoji, Simplified and Traditional Chinese, Japanese and Korean have their own lists in `SystemFontFallback`), the first installed one that covers the character;
3. otherwise the first installed family, in name order, that covers the character.

Coverage is checked for the requested character, not the first character of the range, and for the face nearest to normal weight. The result is cached per composite font, character and language. Coverage is read from the character map of each candidate font once and kept as a short list of code point ranges (a few kilobytes for each face); the candidate font itself is closed again, so only the faces that were chosen for a character stay open. The text formatter uses this fallback for the characters its typeface lacks (see `text-formatter-lines.md`).

`Typeface.TryGetGlyphTypeface` for a family that does not exist does not throw and returns false, exactly as WPF does: the typeface resolves to the composite family, whose typefaces carry fixed metrics (`XHeight` 0.3, `CapsHeight` 0.5, underline and strikethrough values from the composite definition). Rendering code obtains the physical face for a character from the collection (`SystemFontCatalog.TryResolveFallbackFace`, internal). `FontFamily.FamilyMaps` stays empty for named families; user-defined composite families keep their own maps.

## Deviations from WPF and DirectWrite

- DirectWrite's internal matching, grouping and simulation rules are not available as source; the rules above (bold threshold 600, `MatchingStyle`, grouping by English family name) are this implementation's and may differ for unusual fonts.
- Simulated faces are not listed by `GetTypefaces()`/`SystemTypefaces`. Bold simulation reports `StyleSimulations` and `Weight == Bold` and widens every advance width by 1/50 em, the one value DirectWrite gave for the test fixture of `validation/GlyphTypefaceOracle/GlyphTypefaceNativeTests.cs` (advance 0.6 em becomes 0.62 em, side bearings unchanged); that value was measured for one glyph of one font, so it is not verified for other fonts or glyphs. Outlines are not emboldened (the emboldening is native DirectWrite code, not part of the WPF sources), and the right side bearing of a bold italic face differs from the native value (-0.123 here, -0.13 native). Italic simulation is complete, as for explicit font files. The public `GlyphTypeface(Uri, StyleSimulations)` constructor accepts `BoldSimulation`, as in WPF.
- Duplicate faces are collapsed (see Names).
- Application-package `.compositefont` parts, application-package fonts in lists of names and the legacy Arabic font substitution of Windows Vista are not part of the lookup. A `.compositefont` file resolves its map targets against the installed fonts, not against its own location.
- Faces are read from files only; fonts embedded in the application or installed through other APIs are not part of the collection.
- Only the `Windows10RS5` block of the Global User Interface definition is used; the older OS blocks are not.

## Glyph runs from installed faces

`GlyphRun` and `GlyphRunDrawing` need no change for installed fonts: the glyph typeface of an installed face is an ordinary `GlyphTypeface`, so `ComputeInkBoundingBox()` and `BuildGeometry()` work for the faces the managed outline reader accepts (TrueType outlines, faces of collections and CFF1 faces within the supported profile). A face with `ItalicSimulation` draws the sheared outline; a face with `BoldSimulation` draws the regular outline with the widened advance (see Deviations).

What the managed reader refuses among the fonts installed on the development machine (Linux, `/usr/share/fonts`; 108 faces, three of them in one collection file), by reason, for the glyph of "A" at 12 em:

| Faces | Reason |
| ---: | --- |
| 101 | opened; outline, ink bounds and geometry produced (this includes the 40 faces of Inter, Inter Display and Loma, whose FontMatrix is the reciprocal of 2048 units per em written with 5 to 6 significant digits; they were refused before) |
| 3 | `FileFormatException`: the strict loader rejects all three faces of `wqy-zenhei.ttc` as an invalid file format: the table directory of every face lists tables whose offsets are not multiples of four (for example `FFTM` at 8579 and `cvt` at 8575), which the OpenType specification forbids (table data must begin on four-byte boundaries) and `OpenTypeFontMetrics.IsTableRangeValid` rejects. The file does not conform to the specification, so the reader is not changed. |
| 4 | opened, but the face has no glyph for "A" (symbol and ornament fonts) |

Such faces are listed by the collection and are skipped by `Typeface.TryGetGlyphTypeface` only when they cannot be opened at all (the three above); every other face opens and produces outlines or has no glyph for the character.
