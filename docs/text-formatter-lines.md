# Text formatter lines

`TextFormatter.Create().FormatLine(...)` produces real `TextLine` objects for text. The formatter is fully managed
and Native-AOT compatible (no reflection, no dynamic code). A line made only of a line or paragraph terminator still
takes the earlier terminal path and gives exactly the same result as before.

All new types are `internal` in `System.Windows.Media.TextFormatting`; the public surface is unchanged.

## What is supported

Fetching and line building:

- Runs are fetched from the `TextSource` through the `TextRunCache` storage, which holds every kind of run.
  Supported runs: `TextCharacters`, `TextEndOfLine`, `TextEndOfParagraph`, `TextEndOfSegment`, `TextHidden`,
  `TextModifier` (including directional embedding through `HasDirectionalEmbedding`) and `TextEmbeddedObject`
  (`Format`, `ComputeBoundingBox`, `Draw`, `BreakBefore`, `BreakAfter`). Any other run kind throws `NotSupportedException`.
  The `PixelsPerDip` of the properties of every fetched run is set from the text source, as WPF does.
- Modifier scopes apply to the runs inside them, innermost first. `GetTextLineBreak` returns a break that carries the
  scopes still open where the line ends, and `FormatLine` accepts it as `previousLineBreak`. A line with no open scope
  returns `null`, as WPF does for lines without a break record.
- `TextWrapping.Wrap`, `WrapWithOverflow` (no emergency break, `HasOverflowed`) and `NoWrap`. An emergency break
  inside a word falls on a cluster boundary, so surrogate pairs, combining marks and shaped clusters stay whole.
- Line breaking follows the pair rules of Unicode Standard Annex 14 (see "Line breaking rules" below).
- Tabs: `TextParagraphProperties.Tabs` with left, right, center and character (decimal) alignment and
  `DefaultIncrementalTab`. Tab positions are measured from the start edge of the paragraph and include the indents.
- `Indent` moves the start of the text of every line the formatter formats, as WPF does: `FormatSettings` applies the
  indent of the paragraph properties to each line that `FormatLine` formats, whatever `FirstLineInParagraph` says
  (`FirstLineInParagraph` only decides whether a marker is formatted). `ParagraphIndent` moves the start of every line.
- `TextAlignment` left, right, center and justify. Justify widens the spaces of every line that ends by wrapping and
  leaves the last line of a paragraph (a line that ends at a terminator) alone.
- `LineHeight` replaces the line height; the baseline scales with the default font as in WPF.
- `FlowDirection.RightToLeft` paragraphs and mixed-direction text use the existing bidirectional resolver. See
  "Right-to-left paragraphs" below.
- Baseline alignments `Baseline`, `Top`, `Bottom`, `Center`, `TextTop`, `TextBottom`, `Subscript` and `Superscript`,
  positioned as `TextStore.AdjustRunsVerticalOffset` positions runs (see "Run properties" below).
- Metrics (`Start`, `Width`, `WidthIncludingTrailingWhitespace`, `Height`, `TextHeight`, `Baseline`, `TextBaseline`,
  `MarkerBaseline`, `MarkerHeight`, `Length`, `TrailingWhitespaceLength`, `NewlineLength`, `HasOverflowed`) in `Ideal`
  and `Display` mode. All measuring is done in 1/300 units. In `Display` mode each glyph or cluster advance is rounded
  to whole device pixels, as `SimpleTextLine` does with `PixelsPerDip`. Ink based values (`Extent`, `OverhangLeading`,
  `OverhangTrailing`, `OverhangAfter`) follow `SimpleTextLine` and `FullTextLine`: they are derived from the ink bounds
  of the glyph runs (or the layout box of runs without glyphs and the bounding box of embedded objects). A line without
  ink has no overhang.

Hit testing and navigation (`GetCharacterHitFromDistance`, `GetDistanceFromCharacterHit`, `GetNextCaretCharacterHit`,
`GetPreviousCaretCharacterHit`, `GetBackspaceCaretCharacterHit`, `GetTextBounds`, `GetTextRunSpans`,
`GetIndexedGlyphRuns`) are cluster aware. A caret stop is a shaped cluster, so a surrogate pair, a base character with
combining marks or a ligature is one stop. Hidden runs, modifiers and the newline are not caret stops. `GetTextBounds`
returns one `TextBounds` for every visually contiguous stretch of the range with its `FlowDirection` and `TextRunBounds`.
`GetIndexedGlyphRuns` returns one glyph run for each shaped segment with its baseline origin on the line.

Drawing (`Draw`): run backgrounds, glyph runs through `DrawingContext.DrawGlyphRun`, text decorations (underline,
strikethrough, overline, baseline) with their pens, units and offsets, embedded objects through their `Draw`, text
effects, the marker and the collapsing symbol, and `InvertAxes` with the same anti-inversion transform as terminal
lines. A run that has no `GlyphTypeface` is drawn through a `FormattedText`, so the text stays visible.

## Collapsing

`TextLine.Collapse(params TextCollapsingProperties[])` follows `FullTextLine.Collapse` (and `SimpleTextLine.Collapse`):

- A line that has not overflowed is returned as it is. So is a line that is not wider than the width of the first
  collapsing properties (compared after rounding to device pixels in `Display` mode). An empty list or a null first entry
  is refused with `ArgumentNullException` for an overflowing line.
- The symbol (`TextCollapsingProperties.Symbol`, which must be a `TextCharacters` run, otherwise the call throws
  `NotSupportedException`) is shaped in the direction of the paragraph with its own properties. Its width is taken from
  the width, and the content is formatted again from the first character in what is left: `TrailingCharacter` breaks
  between any two clusters, `TrailingWord` at the word breaks of the line breaking rules, and both force wrapping even
  for `NoWrap` and `WrapWithOverflow`. When nothing is left, the collapsed line holds only the symbol at the start of
  the line; alignment and indents do not apply to it and hit testing returns the first position, as the empty line
  of WPF does.
- The collapsed line keeps the height and baseline of the original line and its `Length`. As in WPF, its `TextHeight`
  and `TextBaseline` are zero (the formatter does not compute them again for a collapsed line), `HasOverflowed` is false,
  `NewlineLength` and `TrailingWhitespaceLength` are those of the new formatting, and `GetTextLineBreak` returns null.
  `Width` includes the symbol and alignment uses it.
- `GetTextCollapsedRanges` returns one `TextCollapsedRange` with the first collapsed position, the number of collapsed
  positions and the width the line lost; it is null when the formatting kept every character.
- The symbol is one caret stop at the end of the line that stands for the collapsed range: a distance over the left
  half of the symbol hits the start of the range, over the right half its end; `GetNextCaretCharacterHit` and its
  relatives move over the range as one stop. `GetTextBounds` leaves out the collapsed text and adds the bounds of the
  symbol when more than half of the range is selected.
- The symbol is drawn after the content with its background and foreground; text decorations are not drawn on it.

## Paragraph measurement

`FormatMinMaxParagraphWidth` (both overloads) formats the paragraph as one line of unlimited width, as
`TextFormatterImp.FormatMinMaxParagraphWidth` does. The maximum is the width of that line without trailing white space
(`TextLine.Width` of WPF) and the minimum is the width of the widest unbreakable unit (the stretch between two break
opportunities of the line breaking rules, without its trailing spaces). Both include the start of the text (`Indent`,
or where a marker puts the text) and exclude `ParagraphIndent`. Embedded objects are measured without a width limit.
Alignment, flow direction, wrapping and line height do not matter. The measurement stops at the first line or paragraph
terminator, so only the first line of a paragraph with line breaks is measured. The native line services compute the
minimum with their own algorithm that cannot be inspected; the rule above is the one the sources describe
(`upMinStartTrailing`, "the smallest upStartTrailing possible") and is verified only against its own definition.
The measurement uses the run cache like `FormatLine`.

`TextRunCache.Change(index, addition, removal)` and `Invalidate` are the behavior of `TextRunCacheImp.Change` and
`TextRunCache.Invalidate`: a change at or after a cached run drops that run and every run after it (WPF does not shift
or interpret the change), a change after the cached text or at a negative index is ignored, and `Invalidate` drops the
storage. This was already so and is now covered by tests with line formatting.

## Text markers

`TextParagraphProperties.TextMarkerProperties` is formatted for the first line of a paragraph
(`FirstLineInParagraph`) when its `TextSource` is not null. The marker source is read from position 0 until its
`TextEndOfParagraph` with the run cache of its own, shaped in the direction of the paragraph, and drawn on the baseline
of the line before the text. The geometry follows `FullTextState.GetMainTextToMarkerIdealDistance` and `FetchLineProps`:

- When `Offset` is less than `Indent`, the line starts at `Offset`, the marker starts there and the text starts at
  `Indent` (the marker requires a tab stop at the text start). When the marker is wider than the gap, the text moves to
  the next tab stop (a tab stop of the paragraph after the end of the marker, else the next multiple of
  `DefaultIncrementalTab`).
- When `Offset` is not less than `Indent`, the text starts at `Indent` and the marker ends there. WPF does not support a
  marker that overlaps the text; this is the placement chosen for it.
- `Start`, `Width` and the distances of the line are those of the text: the marker has no caret stops, is skipped by hit
  testing, is not in `GetTextBounds`, `GetTextRunSpans` or `GetIndexedGlyphRuns`, and does not change the line height.
  `MarkerBaseline` is `Baseline` and `MarkerHeight` is `Height`, as in WPF.
- The exact placement of the marker by the native line services (the alignment of the marker, the tab that follows it)
  could not be checked against native output: the two rules above are an interpretation of the sources.
- Marker runs with text effects are not supported (the marker text source's
  `GetTextEffectCharacterIndexFromTextSourceCharacterIndex` is not called, and `TextSimpleMarkerProperties` throws for it
  as in WPF).

## Right-to-left paragraphs

Positions of lines of right-to-left paragraphs are measured as WPF measures them (`LSRun.UVToXY`,
`FullTextLine.LSLineUToParagraphU`): every distance is measured from the start edge of the paragraph in the direction
of the text flow, which for a right-to-left paragraph is the right edge. This holds for `Start`, `Width`,
`GetDistanceFromCharacterHit`, `GetCharacterHitFromDistance` and the rectangles of `GetTextBounds`, which are in this
flow space and not mirrored. `TextAlignment.Left` therefore puts the line at the start edge of the paragraph (the right
side) and `Right` at its end edge: the alignments do not swap. Runs are placed along the flow (the first logical text
at the start edge) and reordered inside it by the bidirectional levels, so left-to-right text in a right-to-left
paragraph reads against the flow.

Only drawing maps the flow space to the surface: a position `u` becomes `x = origin.X + ParagraphWidth - u`, so a
glyph run of right-to-left text has its baseline origin at the right end, a left-to-right run in a right-to-left
paragraph at its left end, and an embedded object is drawn from its start edge in the flow with the flow direction of
the paragraph as `rightToLeft` (as `InlineDraw` does), with its bounding box in flow space. A paragraph width of zero
puts the paragraph edge at the drawing origin, as in WPF. The overhangs of a right-to-left line are
`ParagraphWidth - Start - ink.Right` and `ink.Left - (ParagraphWidth - Start - Width)`.

Not verified against WPF output (the checks are structural: order, bounds, hit testing, and the formulas above):
the glyph positions of mixed-direction lines.

## Run properties

- `BaselineAlignment`: `TextTop`, `TextBottom`, `Subscript` and `Superscript` are supported, and all alignments use the
  algorithm of `TextStore.AdjustRunsVerticalOffset`: the top and bottom of the text come from the runs on the baseline
  (or from the requested line height), runs aligned to the top or the text top grow the bottom, the superscript moves the
  baseline of a run to two thirds of the top and the subscript to half of the bottom (integer division in ideal units),
  and the text ascent and descent are recomputed from the moved runs. The height and baseline of the line are the
  requested `LineHeight` when there is one, else the text height and ascent.
- `TextEffects` (`TextRunProperties.TextEffects`): a run is split at the boundaries of the effects that cover it, as
  `TextStore.SetTextEffectsVector` does (positions are text effect indexes: the source index minus the offset from
  `GetTextEffectCharacterIndexFromTextSourceCharacterIndex`), so each part is shaped, drawn and listed in
  `GetIndexedGlyphRuns` separately. Glyph runs are drawn inside the transform and clip of every effect in order and
  with the last foreground an effect sets (`LSRun.DrawGlyphRun`). Backgrounds and decorations are not affected; a run
  that falls back to `FormattedText` ignores its effects.
- `NumberSubstitution`: the digits of a text piece are replaced before shaping following `DigitState` (culture source,
  `AsCulture`, `Context`, `NativeNational`, `Traditional`, `European`; the traditional digits of the languages of the
  upstream table, else the native digits of the culture). `Context` substitutes only digits whose nearest preceding
  letter is Arabic; the context is limited to the characters of one `TextCharacters` run (WPF also looks at the
  previous run) and a digit before any letter counts as European. The characters of the glyph run stay the original
  digits. Without a `NumberSubstitution` the culture of the run decides through its `DigitSubstitution`.
- `TypographyProperties`: compiled to the OpenType feature list WPF compiles for DirectWrite (a feature is only added
  to turn it on; the default typography passes none) and passed to the shaper as `TextShapingOptions.Features`: the
  renderer provider (`ITextGlyphProvider`) and a measurer that implements `ITextRunShaper` receive it. The managed font
  file shaper has no feature support and ignores it. `FontHintingEmSize` is not used.
- `DependentLength` is always zero. WPF reports the characters after the line end that influenced the break from the
  line services (`dcpDepend`, together with the look-ahead of the hyphenator). The formatter breaks lines with its own
  rules, which can look at the next cluster, but it has no equivalent of that count, so a value would be invented.

## Line breaking rules

The classes are those of UAX 14 for the characters that matter for Latin and CJK text, from compact tables in
`LineBreakClasses` (ASCII, single characters, ranges for ideographs, kana, Hangul syllables and fullwidth forms, and the
Unicode category for decimal digits). Characters without a listed class are alphabetic (AL). The pair rules are held in
static tables and applied as follows (rule numbers of UAX 14):

LB6 and the mandatory breaks (CR, LF, CRLF, VT, FF, NEL, LS, PS) end the line; LB7 (no break before spaces and zero
width space), LB8 (break after zero width space, also through spaces), LB11 and LB12 (no break next to a word joiner
or after a no-break character), LB12a (no break before a no-break character unless after a space, BA or HY),
LB13 (no break before CL, CP, EX, IS, SY, also after spaces), LB14 (no break after an opening punctuation, also through
spaces), LB15 (QU SP* x OP), LB16 ((CL|CP) SP* x NS), LB17 (B2 SP* x B2), LB18 (break after spaces and tabs), LB19
(no break around quotation marks), LB21 (no break before BA, HY, NS and after BB), LB22 (no break before leaders),
LB23 and LB23a (letters and digits, prefixes before ideographs, ideographs before postfixes), LB24 (prefixes and
postfixes with letters), LB25 (CL, CP and NU before PO and PR; PO and PR before OP and NU; HY, IS, SY and NU before NU),
LB28 (AL x AL), LB29 (IS x AL), LB30 (AL and NU before OP, CP before AL and NU) and LB31 (break everywhere else). Hangul
syllables are ideographs (a break between any two); the conjoining jamo rules LB26 and LB27 are not implemented.

Not implemented: LB8a (a joiner is a no-break character), LB9 and LB10 (combining marks attach to the cluster before
them, as the shapers and the cluster rules do, an isolated mark is alphabetic), LB20 (contingent breaks), LB21a, LB21b
and LB30a and LB30b (Hebrew letters, regional indicators and emoji are alphabetic or ideographic by range), the class
of characters outside the tables (for example most symbols and scripts that break by dictionary, such as Thai) and the
tailorings of quotation marks. Spaces other than those of the table (for example the en quad family, which UAX 14 lists
as break-after) keep the behavior of spaces: a break after them, hanging past the end of the line.

## How shaping is chosen

Shaping goes through one internal abstraction (`IRunShaper`) with implementations that are chosen for every run at run
time:

1. When `TextServices.Measurer` implements `RPF.Media.ITextGlyphProvider` (the Skia renderer does), the provider shapes
   the run. Its glyph ids, advances, clusters and font fallback are used; the font file of each shaped run is opened
   the way `XpsVisualWriter` opens it (font file, else family name through `SystemFontCatalog`). The typography features
   of the run are passed in the options. A shaped run of a face of a font collection names the face in `ShapedTextRun.FaceIndex`, and the glyph typeface opens
   that face (`file.ttc#1`). A shaped run whose face cannot be opened (for example a face of `wqy-zenhei.ttc`, which the
   strict font reader refuses because its table offsets are not multiples of four) keeps the advances and clusters of the provider, so it has widths and hit testing, but
   it has no glyph run: `GetIndexedGlyphRuns` skips it and drawing uses `FormattedText` for it.
2. Otherwise a managed shaper uses the font file the typeface resolves to (`Typeface.TryGetGlyphTypeface`, then the
   installed fonts): one glyph per code point from the character map, advances from `GlyphTypeface.AdvanceWidths`,
   combining marks and joiners attached to the cluster before them. A character that the typeface has no glyph for
   takes the installed face that `SystemFontCatalog.TryResolveFallbackFace` gives for the Global User Interface composite
   font (the language of the run, the style, weight and stretch of the typeface), as the composite font fallback of WPF
   does: the text is split there into runs of one face each, so glyph runs, hit testing and bounds follow the faces. Control
   and format characters stay in the run they are in, a combining mark stays with its base character, and a character
   that no installed face covers keeps the missing glyph of the typeface. An application can turn this fallback off with
   `AppContext.SetSwitch("RPF.TextFormatterFontFallbackEnabled", false)` (an RPF addition; the tests use it to stay
   independent of the installed fonts); the missing glyph of the typeface is then used.
3. When no font file resolves, the registered measurer measures the text (`TextServices.ShapeFormatted`, or the
   `ITextRunShaper` of the measurer when the options are not the defaults). Such a line has widths and hit testing but
   no glyph runs: `GetIndexedGlyphRuns` returns nothing and drawing uses `FormattedText`. If there is no measurer
   either, the call fails with the measurer's `InvalidOperationException`.

Line height and baseline come from the family metrics (`FontFamily.Baseline` and `LineSpacing`, rounded to 1/300 em
units); when the family cannot supply them, the metrics of the resolved face are used.

## Deviations from WPF

Line services features that are not reproduced, and anything else that differs:

- No hyphenation (`TextLexicalService`) and no optimal paragraph breaking (`CreateFromSource`,
  `FormatParagraphBreakpoints`).
- No East Asian compression, no kashida justification, no inter-character justification. Justify only stretches spaces.
- Line breaking implements the rules listed above, not the full UAX 14 tables.
- The managed shaper has no contextual shaping, ligatures, kerning or mirroring of paired punctuation in right-to-left
  runs; it maps one glyph to one code point. The renderer provider does the real shaping.
- `FontHintingEmSize` is not used for shaping.
- `DependentLength` is always zero.
- `FormatMinMaxParagraphWidth` measures the first line only and the marker geometry is an interpretation (see above).
- Line height and the content of very long lines: a line fetches at most 4,194,304 source positions (hidden ones
  included) and throws `NotSupportedException` beyond that. Long paragraphs are shaped lazily, a few hundred characters
  past the width of the line.
- `GetIndexedGlyphRuns` returns runs at their position on the line (WPF's simple line returns them at the origin).
- Display metrics for a family that has neither explicit composite metrics nor a resolvable font file, and a
  terminator-only line with default layout in `Display` mode, keep the earlier terminal rules (`NotSupportedException`
  before the source is called) unless a font file resolves or a measurer is registered.

## Still throwing `NotSupportedException`

- Run kinds other than the ones listed above, negative source indices, undefined `TextAlignment`, `TextWrapping` or
  `FlowDirection` values.
- A collapsing symbol that is not a `TextCharacters` run.
- A line of more than 4,194,304 source positions.

The line tests also run in a [Native AOT fixture](../validation/TextFormatterLinesAot/README.md) that publishes without trim or AOT warnings and passes on Linux x64 (Windows and macOS were not tested).

Verified on Linux. Not verified on Windows or macOS.
