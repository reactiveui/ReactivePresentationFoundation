# Glyph outlines of OpenType fonts

`GlyphTypeface.GetGlyphOutline`, the glyph metrics, `GlyphRun.BuildGeometry` and `ComputeSubset` read the outlines of OpenType fonts in managed code. This page says what is read, which rules are RPF's own, and what stays open. It complements [system-fonts.md](system-fonts.md), which describes the installed-font collection.

## Containers and tables

- A face is an SFNT with the TrueType signature `0x00010000`, the Apple signature `true`, or `OTTO`; a face of a collection (`ttcf`, versions 1 and 2) is read the same way. Any other signature is a damaged font (`FileFormatException`).
- The OpenType specification (otff, "Organization of an OpenType Font") requires tables to start on four-byte boundaries. Real fonts do not keep this (three faces of `wqy-zenhei.ttc` on the development machine list tables at offsets such as 8579 and 8575) and every shipping rasterizer loads them, so RPF loads them as well. Offsets must still lie inside the file, outside the directory of the face, and the tables of a face must not overlap.
- A `cmap` of the formats 0, 2, 4, 6, 10, 12 and 13 is read, and the Unicode variation sequences of a format 14 subtable (see Character maps below). A font without a usable map (no `cmap` table, or no record that this reader selects) opens with an empty `CharacterToGlyphMap`.
- OS/2 tables of a version later than 5 are read as version 5. A `post` table of any version is read for its common header. The records of a `name` table of a format other than 0 or 1 are read like those of format 0, as was measured for the version string.

## Character maps

The record of the map is chosen in this order (the first four are the earlier rule, the last two are RPF's): a Windows symbol map when the directory only has symbol records, the full-repertoire Unicode records (format 12, 10 or 13), the BMP Unicode records (format 4 or 6), a Macintosh Roman record (platform 1, encoding 0), and then the first record of a legacy code page in directory order.

- **Legacy code pages (RPF's rule).** The codes of a Macintosh Roman record (formats 0, 4, 6 and 2) and of the records of the legacy encodings are converted to Unicode with the code page of the record, through `System.Text.Encoding.CodePages`, which the framework already references: Windows 2 (Shift-JIS, 932), 3 (GBK, 936), 4 (Big5, 950), 5 (Wansung, 949), 6 (Johab, 1361) and the Macintosh scripts 0 (Roman), 1 (Japanese), 2 (Traditional Chinese), 3 (Korean), 4 (Arabic), 5 (Hebrew), 6 (Greek), 7 (Cyrillic), 21 (Thai), 25 (Simplified Chinese) and 29 (Central European). Other Macintosh scripts have no code page on the host and their records are not used. A code of at most 255 is one byte, a larger one two bytes with the lead byte first; a code the code page does not define, or that stands for more than one UTF-16 unit, is not mapped, and when several codes stand for one character the lowest code wins. The map is expanded once, when the face opens, into a table of the BMP.
- **Format 2 (high-byte mapping).** The sub-header keys must be multiples of eight and the glyph array must lie inside the subtable, otherwise the font is damaged; a byte whose key is zero is a one-byte character mapped by the first sub-header, any other lead byte selects the sub-header of its two-byte characters. The glyph is `glyphIdArray[...]` plus `idDelta` modulo 65536 and a glyph outside the font maps to nothing.
- **Format 14 (Unicode variation sequences).** The subtable of the record platform 0, encoding 5 is read into sorted tables (default ranges and non-default mappings for each selector). It is not a character map: `CharacterToGlyphMap` does not list the selectors. A malformed format 14 subtable is ignored, and the face keeps its character map. Text shaping uses it (`FaceRunShaper`): a variation selector (U+FE00 to U+FE0F, U+E0100 to U+E01EF, U+180B to U+180D) after a base character replaces the glyph of the base character when the font lists the pair as a non-default sequence; for a default sequence, and for a pair the font does not list, the base character keeps its glyph; in every case the selector has no glyph and stays in the cluster of its base character, so it is not drawn. A selector without a preceding base character is shaped as before.

## TrueType outlines

Composite glyphs are assembled without a profile restriction: scaled offsets pass through the component matrix (when both offset flags are set the unscaled offset wins), the nesting depth, the number of points and the number of components are bounded only by the resource limits of the reader, and the declarations of the `maxp` table are not enforced. A component attached to a phantom point is a damaged font. A zero-contour component clears the outline of the composite, and absent components become singleton contours, as measured against WPF. Coordinates are not limited to the signed 16-bit range.

## CFF outlines

A face with a `CFF ` table is read as a CFF1 font. A face with only a `CFF2` table is read as a CFF2 font at its default instance. If both tables exist the `CFF ` table is used.

### FontMatrix

The matrix of the Top DICT and the matrix of the Font DICT of a glyph are concatenated, the Font DICT matrix applied first, as the CFF specification says. A font without a matrix has charstring units that are design units. A matrix that is the reciprocal of the units per em, exactly or written with four to nine significant digits (as Inter and Loma write one over 2048), is the identity. Any other diagonal matrix scales the charstring units by the diagonal times the units per em; a matrix with a shear, a translation or two different scales is applied to every point. Charstring coordinates are rounded to 1/65536 design unit after the transform, as the native scaler rounds them. A singular matrix is a damaged font.

Above 13107 units per em the native scaler falls back to the table metrics and empty outlines (this was measured and is kept): this holds for every name-keyed font whose scale is at least one, for every CID-keyed font, and for the general matrix.

### Dictionaries and charstrings

- CID-keyed fonts may have any number of Font DICTs (FDSelect formats 0 and 3) with their own Private DICT, local subroutines and matrix. A CID font with an Encoding entry is read; the entry has no meaning in an OpenType font.
- Operators that the reader has no use for are ignored in the Top, Font and Private DICTs, as the CFF specification asks. `CharstringType` must be 2; Type 1 charstrings in an OpenType font are a damaged font.
- Type 2 charstrings support the path, stem, mask, subroutine, flex, arithmetic, storage and `endchar` composite operators. A reserved operator makes the glyph malformed: its metrics come from the `hmtx` table and its outline is empty, as for the other malformed programs. The budgets of the native scaler stay: 48 operands, ten nested subroutine calls, 96 stems, 65536 tokens, 4096 tokens from subroutines and 16384 segments per glyph.
- Charstrings of a glyph are evaluated without hinting.

### CFF2

The Top DICT entries CharStrings, FDArray, FDSelect (formats 0, 3 and 4), the variation store and the FontMatrix are read; the 32-bit INDEX counts, the Private DICT local subroutines and the variation index are honoured. The default font matrix is 0.001, as the specification says. A charstring has no width and no `endchar`: it ends with its data, and a subroutine returns when its data ends. The operand stack has 513 entries. `vsindex` selects an item variation data table, and `blend` yields the default values of the operands it covers at the default instance, where every delta has the weight zero, and at a named instance the default values plus the deltas of the active regions weighted by the scalars of the instance (see Variable fonts). The advance of a glyph is the one of the `hmtx` table.

### Vertical origin

For a CFF or CFF2 face with a `VORG` table, the vertical origin of a glyph (and with it the top and bottom side bearings and the sideways placement of `GlyphRun`) is the table value, the first of the two ways the specification allows. A `VORG` table in a face with TrueType outlines is ignored, as the specification demands.

## Variable fonts

A font with an `fvar` table opens at its default instance through the URI of the font, as before. A named instance is a face of the font: the face index of a font location (the fragment `#N` of the URI, which is the zero-based face of a collection) carries the instance in its upper 16 bits, `N = ((instance + 1) << 16) | face`, the convention of FreeType and Skia. `SystemFontFace` and the font lists use it (see [system-fonts.md](system-fonts.md)); an instance the font does not have raises `ArgumentOutOfRangeException`, a font without `fvar` raises `FileFormatException`. This use of the fragment is RPF's; `GetFontStream` still returns the whole font file.

An instance is made by writing the static font of the instance (`OpenTypeVariationInstancer`) and reading that font with the readers of the other sections, so every consumer (metrics, bounds, letter heights, subsets, simulations) sees the instance:

- **Coordinates.** The user coordinates of the named instance are clamped to the axis range, normalized with the default and the ends of the axis, and moved through the `avar` segment maps (version 1 maps; the extension of `avar` version 2 is not read).
- **TrueType outlines.** The tuple variations of `gvar` are applied to every glyph: embedded and shared peak tuples, intermediate regions, private and shared point numbers, packed deltas, and the interpolation of the untouched points of a contour (IUP) by the original coordinates, as the specification describes it. The component offsets of a composite glyph and the four phantom points vary as points. The new `glyf` and `loca` tables have 16-bit coordinates **rounded to design units** (halves away from zero), no instructions, and recomputed bounding boxes (a composite glyph from the transformed boxes of its components); hinting data such as `cvt ` is kept but not used, and `cvar` is not applied.
- **CFF2 outlines.** `blend` adds the deltas of the active regions of the item variation data selected by `vsindex`, weighted by the region scalars of the instance, to the default values; the result is rounded as every charstring coordinate is (to a 65536th of a design unit).
- **Advances and bearings.** `HVAR` gives the advance and, when it has a side bearing mapping, the left side bearing (an index map, or the glyph index, selects the delta set); without `HVAR` the advance of a TrueType glyph follows its phantom points. Without a side bearing mapping the bearing of a TrueType glyph is the left edge of its instance outline. `VVAR` changes the advance heights and top side bearings of `vmtx`; `VORG` and the vertical phantom points are not varied.
- **Font-wide metrics.** `MVAR` changes the typographic ascender, descender and line gap (`hasc`, `hdsc`, `hlgp`, which RPF also applies to the `hhea` fields), the Windows ascent and descent (`hcla`, `hcld`), `xhgt`, `cpht`, the strikeout size and position, the underline size and position, and the vertical line metrics (`vasc`, `vdsc`, `vlgp`). The caret and subscript tags are ignored.
- **Traits.** The weight class comes from the `wght` coordinate, the width class from the nearest of the nine width classes to the `wdth` percentage, and the italic and oblique style from the `ital` and `slnt` axes; the selection flags, the mac style bits and `post.italicAngle` follow.

The tables `fvar`, `avar`, `gvar`, `cvar`, `HVAR`, `VVAR`, `MVAR`, `STAT` and `DSIG` are not part of the font of an instance.

## Simulations

- **Bold.** `StyleSimulations.BoldSimulation` widens every advance by 1/50 em (the value DirectWrite gave for the one measured glyph) and, RPF's algorithm, emboldens the outline: each vertex of the control polygon of every contour moves along the miter of its two edges away from the ink by 1/100 em (a miter longer than four times that is shortened), and every point then moves right by 1/100 em. A stem so grows by 1/50 em in both directions, the left edge stays and the right edge moves with the advance. Counters shrink because the side of the ink follows the orientation of the whole outline. The side bearings reported by the glyph metrics stay the measured native ones (the advance grows, the outline-derived bearings are those of the regular face).
- **Italic.** `ItalicSimulation` shears the outline by 87/256 (the native shear). `GlyphRun.BuildGeometry` of a sideways run rotates the sheared outline, which is RPF's reading; DirectWrite's result for sideways simulated oblique text is not measured.

## Subsets

`GlyphTypeface.ComputeSubset` keeps glyph indices, drops trailing unused glyphs and leaves every other unused glyph empty. A TrueType face keeps its `glyf` data. A face with CFF or CFF2 outlines becomes a new CID-keyed CFF1 font whose charstrings are written from the outlines of the kept glyphs (a move, lines and cubic curves, with the advance as the width), so no subroutine, hint, accent component or variation data is kept; the character map is an empty Unicode map and the vertical tables are dropped. The result is a valid font, not the byte-identical image that WPF writes.

## Not verified

Everything on this page was verified on Linux only, against the specifications and against fonts installed on the development machine. Nothing was compared with WPF or DirectWrite output on Windows or macOS; the rules named RPF's above (bold outlines, sideways italics, VORG, the rounding of the outlines of a TrueType instance to design units, the face index convention of named instances, `hasc`, `hdsc` and `hlgp` also changing the `hhea` fields, the code page conversion of cmap records, the locale of Macintosh name records, the host locale of default language IDs) have no native measurement. The behavior of `GetGlyphOutline` for an infinite or underflowing size is native code in WPF (`MilGlyphRun_GetGlyphOutline`), is not in the managed sources, and is kept as measured.

Verified on Linux. Not verified on Windows or macOS.
