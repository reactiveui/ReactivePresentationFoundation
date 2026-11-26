# Glyph outlines of OpenType fonts

`GlyphTypeface.GetGlyphOutline`, the glyph metrics, `GlyphRun.BuildGeometry` and `ComputeSubset` read the outlines of OpenType fonts in managed code. This page says what is read, which rules are RPF's own, and what stays open. It complements [system-fonts.md](system-fonts.md), which describes the installed-font collection.

## Containers and tables

- A face is an SFNT with the TrueType signature `0x00010000`, the Apple signature `true`, or `OTTO`; a face of a collection (`ttcf`, versions 1 and 2) is read the same way. Any other signature is a damaged font (`FileFormatException`).
- The OpenType specification (otff, "Organization of an OpenType Font") requires tables to start on four-byte boundaries. Real fonts do not keep this (three faces of `wqy-zenhei.ttc` on the development machine list tables at offsets such as 8579 and 8575) and every shipping rasterizer loads them, so RPF loads them as well. Offsets must still lie inside the file, outside the directory of the face, and the tables of a face must not overlap.
- A `cmap` of the formats 0 (only for Macintosh Roman records, whose codes are converted to Unicode), 4, 6, 10, 12 and 13 is read. A font without a usable map (no `cmap` table, or only subtables of a format that maps no characters, such as format 14) opens with an empty `CharacterToGlyphMap`.
- OS/2 tables of a version later than 5 are read as version 5. A `post` table of any version is read for its common header. The records of a `name` table of a format other than 0 or 1 are read like those of format 0, as was measured for the version string.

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

The Top DICT entries CharStrings, FDArray, FDSelect (formats 0, 3 and 4), the variation store and the FontMatrix are read; the 32-bit INDEX counts, the Private DICT local subroutines and the variation index are honoured. The default font matrix is 0.001, as the specification says. A charstring has no width and no `endchar`: it ends with its data, and a subroutine returns when its data ends. The operand stack has 513 entries. `vsindex` selects an item variation data table, and `blend` yields the default values of the operands it covers, because every delta has the weight zero at the default instance. The advance of a glyph is the one of the `hmtx` table. Variation of metrics (`HVAR`, `MVAR`), `avar`, `fvar` named instances and other instances than the default are not read.

### Vertical origin

For a CFF or CFF2 face with a `VORG` table, the vertical origin of a glyph (and with it the top and bottom side bearings and the sideways placement of `GlyphRun`) is the table value, the first of the two ways the specification allows. A `VORG` table in a face with TrueType outlines is ignored, as the specification demands.

## Simulations

- **Bold.** `StyleSimulations.BoldSimulation` widens every advance by 1/50 em (the value DirectWrite gave for the one measured glyph) and, RPF's algorithm, emboldens the outline: each vertex of the control polygon of every contour moves along the miter of its two edges away from the ink by 1/100 em (a miter longer than four times that is shortened), and every point then moves right by 1/100 em. A stem so grows by 1/50 em in both directions, the left edge stays and the right edge moves with the advance. Counters shrink because the side of the ink follows the orientation of the whole outline. The side bearings reported by the glyph metrics stay the measured native ones (the advance grows, the outline-derived bearings are those of the regular face).
- **Italic.** `ItalicSimulation` shears the outline by 87/256 (the native shear). `GlyphRun.BuildGeometry` of a sideways run rotates the sheared outline, which is RPF's reading; DirectWrite's result for sideways simulated oblique text is not measured.

## Subsets

`GlyphTypeface.ComputeSubset` keeps glyph indices, drops trailing unused glyphs and leaves every other unused glyph empty. A TrueType face keeps its `glyf` data. A face with CFF or CFF2 outlines becomes a new CID-keyed CFF1 font whose charstrings are written from the outlines of the kept glyphs (a move, lines and cubic curves, with the advance as the width), so no subroutine, hint, accent component or variation data is kept; the character map is an empty Unicode map and the vertical tables are dropped. The result is a valid font, not the byte-identical image that WPF writes.

## Not verified

Everything on this page was verified on Linux only, against the specifications and against fonts installed on the development machine. Nothing was compared with WPF or DirectWrite output on Windows or macOS; the rules named RPF's above (bold outlines, sideways italics, VORG, CFF2 default instance, the host locale of default language IDs) have no native measurement.

Verified on Linux. Not verified on Windows or macOS.
