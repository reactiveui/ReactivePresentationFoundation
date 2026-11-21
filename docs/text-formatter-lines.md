# Text formatter lines

`TextFormatter.Create().FormatLine(...)` now produces real `TextLine` objects for text. The formatter is fully managed
and Native-AOT compatible (no reflection, no dynamic code). A line made only of a line or paragraph terminator still
takes the earlier terminal path and gives exactly the same result as before.

All new types are `internal` in `System.Windows.Media.TextFormatting`; the public surface is unchanged.

## What is supported

Fetching and line building:

- Runs are fetched from the `TextSource` through the `TextRunCache` storage, which now holds every kind of run.
  Supported runs: `TextCharacters`, `TextEndOfLine`, `TextEndOfParagraph`, `TextEndOfSegment`, `TextHidden`,
  `TextModifier` (including directional embedding through `HasDirectionalEmbedding`) and `TextEmbeddedObject`
  (`Format`, `ComputeBoundingBox`, `Draw`, `BreakBefore`, `BreakAfter`). Any other run kind throws `NotSupportedException`.
- Modifier scopes apply to the runs inside them, innermost first. `GetTextLineBreak` returns a break that carries the
  scopes still open where the line ends, and `FormatLine` accepts it as `previousLineBreak`. A line with no open scope
  returns `null`, as WPF does for lines without a break record.
- `TextWrapping.Wrap`, `WrapWithOverflow` (no emergency break, `HasOverflowed`) and `NoWrap`. Line breaking follows the
  Unicode line breaking rules for the classes that are implemented: spaces (break after a run of spaces, trailing spaces
  hang past the line), tabs, zero width space, hyphens (`-`, soft hyphen, U+2010, U+2012, U+2013, not before a digit),
  ideographs and kana, opening and closing punctuation, no-break characters (no-break space, narrow no-break space,
  word joiner, non-breaking hyphen) and the mandatory breaks CR, LF, CRLF, VT, FF, NEL, LS and PS. An emergency break
  inside a word falls on a cluster boundary, so surrogate pairs, combining marks and shaped clusters stay whole.
- Tabs: `TextParagraphProperties.Tabs` with left, right, center and character (decimal) alignment and
  `DefaultIncrementalTab`. Tab positions are measured from the start edge of the paragraph and include the indents.
- `Indent` applies to lines for which `FirstLineInParagraph` is true; `ParagraphIndent` moves the start of every line.
- `TextAlignment` left, right, center and justify. Justify widens the spaces of every line that ends by wrapping and
  leaves the last line of a paragraph (a line that ends at a terminator) alone.
- `LineHeight` replaces the line height; the baseline scales with the default font as in WPF.
- `FlowDirection.RightToLeft` paragraphs and mixed-direction text use the existing bidirectional resolver; runs are
  reordered visually and trailing white space takes the paragraph level.
- `BaselineAlignment.Baseline`, `Top`, `Bottom` and `Center`.
- Metrics (`Start`, `Width`, `WidthIncludingTrailingWhitespace`, `Height`, `TextHeight`, `Baseline`, `TextBaseline`,
  `MarkerBaseline`, `MarkerHeight`, `Length`, `TrailingWhitespaceLength`, `NewlineLength`, `HasOverflowed`) in `Ideal`
  and `Display` mode. All measuring is done in 1/300 units. In `Display` mode each glyph or cluster advance is rounded
  to whole device pixels, as `SimpleTextLine` does with `PixelsPerDip`. Ink based values (`Extent`, `OverhangLeading`,
  `OverhangTrailing`, `OverhangAfter`) follow `SimpleTextLine`: they are derived from the ink bounds of the glyph runs
  (or the layout box of runs without glyphs and the bounding box of embedded objects).

Hit testing and navigation (`GetCharacterHitFromDistance`, `GetDistanceFromCharacterHit`, `GetNextCaretCharacterHit`,
`GetPreviousCaretCharacterHit`, `GetBackspaceCaretCharacterHit`, `GetTextBounds`, `GetTextRunSpans`,
`GetIndexedGlyphRuns`) are cluster aware. A caret stop is a shaped cluster, so a surrogate pair, a base character with
combining marks or a ligature is one stop. Hidden runs, modifiers and the newline are not caret stops. `GetTextBounds`
returns one `TextBounds` for every visually contiguous stretch of the range with its `FlowDirection` and `TextRunBounds`.
`GetIndexedGlyphRuns` returns one glyph run for each shaped segment with its baseline origin on the line.

Drawing (`Draw`): run backgrounds, glyph runs through `DrawingContext.DrawGlyphRun`, text decorations (underline,
strikethrough, overline, baseline) with their pens, units and offsets, embedded objects through their `Draw`, and
`InvertAxes` with the same anti-inversion transform as terminal lines. A run that has no `GlyphTypeface` is drawn
through a `FormattedText`, so the text stays visible.

## How shaping is chosen

Shaping goes through one internal abstraction (`IRunShaper`) with implementations that are chosen for every run at run
time:

1. When `TextServices.Measurer` implements `RPF.Media.ITextGlyphProvider` (the Skia renderer does), the provider shapes
   the run. Its glyph ids, advances, clusters and font fallback are used; the font file of each shaped run is opened
   the way `XpsVisualWriter` opens it (font file, else family name through `SystemFontCatalog`).
2. Otherwise a managed shaper uses the font file the typeface resolves to (`Typeface.TryGetGlyphTypeface`, then the
   installed fonts): one glyph per code point from the character map, advances from `GlyphTypeface.AdvanceWidths`,
   combining marks and joiners attached to the cluster before them.
3. When no font file resolves, the registered measurer measures the text (`TextServices.ShapeFormatted`). Such a line
   has widths and hit testing but no glyph runs: `GetIndexedGlyphRuns` returns nothing and drawing uses `FormattedText`.
   If there is no measurer either, the call fails with the measurer's `InvalidOperationException`.

Line height and baseline come from the family metrics (`FontFamily.Baseline` and `LineSpacing`, rounded to 1/300 em
units); when the family cannot supply them, the metrics of the resolved face are used.

## Deviations from WPF

Line services features that are not reproduced, and anything else that differs:

- No hyphenation (`TextLexicalService`) and no optimal paragraph breaking (`CreateFromSource`,
  `FormatParagraphBreakpoints`).
- No East Asian compression, no kashida justification, no inter-character justification. Justify only stretches spaces.
- Line breaking implements the classes above, not the full UAX 14 tables: for example Korean syllables break only at
  spaces, and numeric, quotation and similar contextual rules are not applied.
- The managed shaper has no contextual shaping, ligatures, kerning or mirroring of paired punctuation in right-to-left
  runs; it maps one glyph to one code point. The renderer provider does the real shaping.
- Typography properties, number substitution and `FontHintingEmSize` are not applied to shaping.
- `TextEffects` are not drawn.
- `DependentLength` is always zero because the formatter reads no characters beyond the line.
- `BaselineAlignment.TextTop`, `TextBottom`, `Subscript` and `Superscript` throw `NotSupportedException`.
- Positions of lines of right-to-left paragraphs are physical: they are measured from the left edge, runs are in visual
  order and `TextAlignment.Left` and `Right` swap for such paragraphs. WPF measures such lines in flow direction. Right-to-left
  paragraphs and mixed direction text are verified structurally (order, bounds, hit testing) but not against WPF output.
- Line height and the content of very long lines: a line fetches at most 4,194,304 source positions (hidden ones
  included) and throws `NotSupportedException` beyond that. Long paragraphs are shaped lazily, a few hundred characters
  past the width of the line.
- `GetIndexedGlyphRuns` returns runs at their position on the line (WPF's simple line returns them at the origin).
- Display metrics for a family that has neither explicit composite metrics nor a resolvable font file, and a
  terminator-only line with default layout in `Display` mode, keep the earlier terminal rules (`NotSupportedException`
  before the source is called) unless a font file resolves or a measurer is registered.

## Still throwing `NotSupportedException`

- `TextMarkerProperties` on the first line of a paragraph (markers are not formatted).
- `Collapse` of an overflowing line (and so `HasCollapsed` is always false and `GetTextCollapsedRanges` returns null).
- `FormatMinMaxParagraphWidth` for anything other than the terminal-only cases it handled before.
- `TextRunCache.Change` keeps its earlier behavior: it drops all runs from the changed index on.
- Run kinds other than the ones listed above, negative source indices, undefined `TextAlignment`, `TextWrapping` or
  `FlowDirection` values, and the baseline alignments listed above.

Verified on Linux. Not verified on Windows or macOS.
