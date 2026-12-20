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
  (`Format`, `ComputeBoundingBox`, `Draw`, `BreakBefore`, `BreakAfter`). Any other run kind is treated as hidden text of its `Length`, as WPF does.
  The `PixelsPerDip` of the properties of every fetched run is set from the text source, as WPF does.
- Modifier scopes apply to the runs inside them, innermost first. `GetTextLineBreak` returns a break that carries the
  scopes still open where the line ends, and `FormatLine` accepts it as `previousLineBreak`. A line with no open scope
  returns `null`, as WPF does for lines without a break record.
- `TextWrapping.Wrap`, `WrapWithOverflow` (no emergency break, `HasOverflowed`) and `NoWrap`. An emergency break
  inside a word falls on a cluster boundary, so surrogate pairs, combining marks and shaped clusters stay whole.
- Line breaking follows the pair rules of Unicode Standard Annex 14 (see "Line breaking rules" below).
- Tabs: `TextParagraphProperties.Tabs` with left, right, center and character (decimal) alignment and
  `DefaultIncrementalTab`. Tab positions are measured from the start edge of the paragraph and include the indents.
  A tab stop with a leader character (`TextTabProperties.TabLeader`) fills the tab with as many leader characters as fit, drawn from the
  start of the tab with the properties of the run, and `GetIndexedGlyphRuns` lists one glyph run of a single leader character for
  the tab, as `EnumTab` of the line services does. WPF draws the leaders in the line services; where the first leader stands in
  the tab and how the rest of the width is used could not be compared with native output.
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

- A line that has not overflowed is returned as it is, unless it keeps the state of its formatting, as `FullTextLine` does when the
  paragraph is `AlwaysCollapsible` or has a tab stop with a leader (`FullTextLine` sets `KeepState` for both): such a line is
  collapsed when it is wider than the width of the collapsing properties although it did not overflow. A line that WPF formats as a
  `SimpleTextLine` never keeps the state, so a line of a paragraph with leader stops and no tab character in it is returned as it is
  (an always-collapsible paragraph is never simple). So is a line that is not wider than the width of the first
  collapsing properties (compared after rounding to device pixels in `Display` mode). An empty list or a null first entry
  is refused with `ArgumentNullException` for an overflowing line.
- The symbol (`TextCollapsingProperties.Symbol`, a `TextCharacters` run as in WPF, whose `FullTextLine.Collapse` casts it) is shaped in the direction of the paragraph with its own properties. Its width is taken from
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

`FormatMinMaxParagraphWidth` (both overloads) formats every line of the paragraph (the text between line breaks) with an unlimited width, as
`TextFormatterImp.FormatMinMaxParagraphWidth` does. The maximum is the width of the widest line without trailing white space
(`TextLine.Width` of WPF) and the minimum is the width of the widest unbreakable unit of any line (the stretch between two break
opportunities of the line breaking rules, without its trailing spaces). Both include the start of the text (`Indent`,
or where a marker puts the text) and exclude `ParagraphIndent`. Embedded objects are measured without a width limit.
Alignment, flow direction, wrapping and line height do not matter. The measurement goes on after a line break inside a character run, and after a line end run that follows content, and
stops at the end of the text, at a paragraph end run and at a source that has no run after the text. A line end run that
stands alone is the terminal form and measures zero. Later lines have no marker. The native line services compute the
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

- The marker ends at `Offset` (WPF places it right-aligned there; a marker wider than the distance from the line start hangs to the left of the line start and does not move the text). When `Offset` is less than `Indent`, the text starts at the first tab stop of the paragraph after the end of the marker, and `Indent` is a stop too, so it is `Indent` unless a stop lies between. When `Offset` is not less than `Indent`, the text starts at `Indent` and the marker ends there. WPF does not support a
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
  file shaper has no feature support and ignores it.
- `FontHintingEmSize` is carried by the run properties and read by nothing, as in WPF: `GlyphTypeface.ComputeUnshapedGlyphRun`
  receives it and does not pass it on (`GlyphRun.TryCreate` takes no hinting size), and `GlyphTypeface.GetGlyphOutline` documents its
  `hintingEmSize` as unused. The metrics, the glyph runs and the extent of a line do not depend on it. The run properties that
  `FormattedText` hands to the formatter report 12, the hinting size WPF gives the text it formats whatever the font size is.
- `CultureInfo`: the IETF tag of the culture is passed to the shaper as `TextShapingOptions.Language` (language specific
  glyph forms and fallback fonts), to the renderer provider and to a measurer that implements `ITextRunShaper`; the
  invariant culture and en-US, the default culture of a text, pass none. The managed font file shaper uses the tag for
  the font fallback only.
- `DependentLength` is the number of characters after the end of the line that the decision to end the line looked at.
  The formatter keeps no line services dependency count, so the value is defined by its own rules: a line that ends at a
  break opportunity of the pair rules depends on the first cluster of the next line (the rules compare it with the last
  cluster of the line), so the value is the length of that cluster in characters. A line that ends at a terminator, at the
  end of the text, at an emergency break (a word that does not fit) or because the next cluster forces the break has
  none. A line that ends at a hyphenation opportunity depends on the rest of the word the hyphenator analyzed, so the
  value is the number of characters from the break to the end of the word, as the look-ahead of the hyphenator does in
  WPF. The native values were not compared.

## Line breaking rules

The classes and pair rules are those of Unicode Standard Annex 14 for Unicode 15.1 (rules LB4 to LB31, including LB15a, LB15b and all four forms of LB28a;
the rule LB19a belongs to Unicode 16 and is not part of them). The class of a code point comes from the Unicode line break data file (see "Line break data"
below), so every class, including the aksara classes AK, AP, AS, VI and VF, is the one of the standard. Rule LB1 resolves them: AI, SG and XX are letters
(AL), CJ is a nonstarter (NS), SA is a combining mark (CM) for the general categories Mn and Mc and a letter otherwise (so Thai, Lao, Khmer and Myanmar
letters are letters that the dictionary breaking below can split), and a tab is the class BA that the standard gives it (RPF keeps it as a class of its
own so that it still hangs at the end of a line like a space).

The rules are held as pairs of class sets (bit masks) and evaluated in the order of UAX 14: LB4 to LB6 (mandatory breaks:
CR, LF, CRLF, VT, FF, NEL, LS, PS), LB7 and LB8 (no break before spaces and zero width space; break after a zero width
space, also through spaces), LB8a (a zero width joiner allows no break after it), LB9 and LB10 (a combining mark or joiner
takes the class of the cluster before it and allows no break before it; after a space, a zero width space or a terminator it is a letter), LB11 to
LB13, LB14 to LB17 (opening punctuation, quotation marks and the other classes that forbid a break through spaces), LB18
(break after spaces), LB19, LB20 (contingent breaks around the object replacement character), LB21 to LB21b (including
Hebrew letter followed by a hyphen or break-after character), LB22, LB23 and LB23a, LB24, LB25, LB26 and LB27 (Hangul syllable blocks), LB28 and LB28a (all four forms: `AP x (AK|dotted circle|AS)`, `(AK|dotted circle|AS) x (VF|VI)`, `(AK|dotted circle|AS) VI x (AK|dotted circle)` and
`(AK|dotted circle|AS) x (AK|dotted circle|AS) VF`, which looks one cluster ahead, across the segments of the line), LB29, LB30
(letters and digits before opening brackets and closing brackets before letters and digits, unless the bracket has a wide
East Asian width), LB30a (regional indicators pair up), LB30b (an emoji base, and an unassigned code point with the property
Extended_Pictographic, before an emoji modifier) and LB31. The dotted circle U+25CC is a letter in the data file; RPF gives it a class of its own
(`DottedCircle`) that the letter rules and LB28a both accept. A tab breaks as a break-after character (UAX 14 class BA) but still hangs at the end of a line
like a space; so do the space separators that the data file puts in the class BA (U+1680, U+2000 to U+2006, U+2008 to U+200A, U+205F and U+3000): a break after them, hanging past the end of the line.

LB25 is the tailoring of Example 7 of section 8.2 of UAX 14 (numbers as the regular expression `(PR|PO)? (OP|HY)? NU (NU|SY|IS)* (CL|CP)? (PR|PO)?`),
because the conformance test file uses it: a symbol, separator or closing bracket stays with a number only when digits stand before it (`$9`, `-9`, `9,9`,
`9)%`), so `/9`, `,9` and `}%` break. LB15a and LB15b hold a quotation mark with the general category Pi (or Pf) to the text around it and through spaces,
and LB19 allows no break on either side of any quotation mark. A combining mark that follows a base takes its class and allows no break before it even when
the shaper did not merge it into the cluster of the base.

A carriage return followed by a line feed is one terminator (LB5). Lines are broken between clusters of the shaper; a combining mark inside a cluster never
starts a line. The line breaking tailorings of quotation marks are not implemented. A break position is decided only after the first character that is not
white space of the line (a line does not end before it has content).

### Line break data

The tables of `LineBreakClasses.Data.cs` are generated from the files of the Unicode Character Database 15.1.0: `LineBreak.txt` (including the
`@missing` default of the header, XX, and the defaults of its header that give unassigned code points of the CJK blocks, of planes 2 and 3 and of
U+1F000 to U+1FAFF and U+1FC00 to U+1FFFD the class ID and those of U+20A0 to U+20CF the class PR), `EastAsianWidth.txt` (the widths F, W and H that LB30
needs, with the W default of the unassigned CJK code points), `emoji-data.txt` (Extended_Pictographic) and `DerivedGeneralCategory.txt` (Cn for LB30b,
Pi and Pf for LB15a and LB15b, and Mn and Mc for the resolution of SA). The general categories Pi and Pf come from the data file and not from the
runtime, whose Unicode version is not 15.1. A class is stored as the value of `LineBreakClass`: the generator reads the order of the members from
`LineBreakClass.cs`, so a change of the enum needs the tables to be generated again. The tables are two sorted lists of range starts with one value byte
per range (`static ReadOnlySpan` properties that read the data of the assembly, no allocation): about 2,550 ranges of classes and about 320 ranges of the four property
flags. A lookup in the Basic Multilingual Plane reads a 64 KB array that is filled once from the ranges; above the plane it is a binary search.

To generate the tables again, read the four files for the new version, fill an array of the code points up to U+10FFFF with the defaults and then with the
lines of each file, map the values of `LineBreak.txt` to the members of `LineBreakClass` as listed in "Line breaking rules" (BK, CR, LF and NL are `Newline`;
BA of U+0009 is `Tab`; U+25CC is `DottedCircle`), set the flag bits (1 wide, 2 unassigned pictographic, 4 Pi, 8 Pf), merge neighbouring code points with the same
value into ranges and write the two pairs of lists in the order and form of the generated file. The generator is a short script that is kept outside
the repository; the form of the output is that of the file.

### Conformance

Every line of `LineBreakTest.txt` of Unicode 15.1.0 (10,274 lines) was run against the decision of the rules at the level where a break between two code
points is decided (each code point is a cluster, so the rules LB9 and LB10 are exercised through `BreakInfo.Follow`, with no fonts). The result is
10,274 lines of 10,274 as the file says, after the changes of this batch; before them 1,198 lines failed (919 for LB9, because a combining mark that was
a cluster of its own could be separated from its base, 265 for LB31 and the rest for LB5, LB18, LB28, LB28a and LB30b). Dictionary breaking is outside the
test (the file treats SA as AL or CM). `validation/COHORTS.md` has the row of the run. The permanent checks are in
`tests/RPF.Media.Tests/LineBreakConformanceTests.cs`: one line of the file for every rule (68 rule numbers of the file), every line that failed before
(as code point lists), the class and property tables and the hanging spaces.

Where RPF differs from the conformance file or from UAX 14:

- LB25 uses the tailoring of Example 7 (above), as the test file does; the default pair form of LB25 is not implemented.
- LB19a is not implemented (Unicode 16).
- `Tab` is a class of its own that behaves as BA in the rules, `DottedCircle` is a class of its own that behaves as AL and as AK in LB28a, and the
  space separators of the class BA hang at the end of a line (see above): none of them changes a break decision.
- A position before the first non-white-space character of a line is never a break opportunity, whatever the rules say.

The rules and the tables are not compared with the native line services of WPF, which are not in the sources.

## Dictionary breaking

A run of Thai, Lao, Khmer or Myanmar characters has no spaces, so UAX 14 (LB1) treats it as letters that do not break. A
line breaker behind the internal `IComplexScriptBreaker` finds the word boundaries inside such a run and the line breaking
rules then allow a break there between two letters (a break that another rule forbids, such as a word joiner, glue or a
quotation mark, stays forbidden). The breaker is chosen once for the process:

- Windows: Uniscribe (`ScriptItemize` and `ScriptBreak` of `usp10.dll`), the soft break bit of the logical attributes.
- macOS: `CFStringTokenizer` of CoreFoundation with the word boundary unit.
- Linux: the word break iterator of the system `libicuuc` (`ubrk_open`, `ubrk_following`, `ubrk_close`). The exports carry
  the major version of the library as a suffix, so versions 99 down to 50 are probed with `NativeLibrary.TryGetExport`, then
  the unversioned names.
- No breaker available, or one that fails or reports that it cannot analyze a run: the boundaries between clusters (text
  elements) are used, which breaks between every Thai consonant and so breaks more often than a dictionary would.

The interop uses `LibraryImport` and function pointers, no reflection. The Windows and macOS breakers compile but were not
run; the Linux breaker was run against ICU 74. Tests replace the breaker with a fake one.

## How shaping is chosen

Shaping goes through one internal abstraction (`IRunShaper`) with implementations that are chosen for every run at run
time:

1. When `TextServices.Measurer` implements `RPF.Media.ITextGlyphProvider` (the Skia renderer does), the provider shapes
   the run. Its glyph ids, advances, clusters and font fallback are used; the font file of each shaped run is opened
   the way `XpsVisualWriter` opens it (font file, else family name through `SystemFontCatalog`). The typography features
   of the run are passed in the options. A shaped run of a face of a font collection names the face in `ShapedTextRun.FaceIndex`, and the glyph typeface opens
   that face (`file.ttc#1`). A shaped run whose face cannot be opened (a damaged font file; the faces of `wqy-zenhei.ttc` open, although their table offsets are not
   multiples of four) keeps the advances and clusters of the provider, so it has widths and hit testing, but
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

## Hyphenation

`TextParagraphProperties.Hyphenator` (internal in WPF, as `TextLexicalService` and `TextLexicalBreaks`) takes a lexical
service. The formatter follows `FullTextState.FindNextHyphenBreak`: for a line that wraps, every word of letters and
apostrophes of 7 to 80 characters inside a text segment is given to `AnalyzeText` of the service when the service supports
the culture of the run, and each position it returns (a break before the character) that falls on a cluster boundary is
a hyphenation opportunity. A word that crosses a run or font boundary is not analyzed. When the line is full, the
formatter breaks at the last break opportunity, which can be a hyphenation opportunity: the hyphen (U+002D, shaped
with the properties of the run) is added at the end of the line, counts in its width and is checked against the paragraph
width, and a hyphenation opportunity is used only when the head of the word plus the hyphen still fits. The hyphen is
not part of the source text: it is drawn after the content like the collapsing symbol, `Length` does not count it and it
has no caret stop. Justify widens the spaces of a hyphenated line to the width without the hyphen's room, so the hyphen
ends at the right edge. Lines that collapse, and the measurement of the minimum and maximum paragraph width, do not
hyphenate.

The hyphenator for `IsHyphenationEnabled` is `RPF.Text.HyphenationPatterns` (an RPF addition, in the namespace `RPF.Text`
beside the spell check dictionaries): it implements Liang's algorithm for patterns in the format of the TeX hyphenation
pattern files (patterns such as `hy3ph` and `.ab2c`, optionally in `\patterns{}` and `\hyphenation{}` blocks, with exception
words written with hyphens, comments after `%`). The application registers the pattern file of each language with
`HyphenationPatterns.Register(culture, stream)` (a culture also serves its sub cultures; the fewest characters before and
after a hyphen default to 2 and can be given). No patterns ship with RPF: no pattern files were available on the machine
the code was written on, none was downloaded, and the pattern files of the TeX hyphenation project have their own licenses
that an application should honor. Without a registered pattern set nothing is hyphenated. The component of Windows that
WPF uses (`NaturalLanguageHyphenator`) is not portable and is not used.

## Total-fit paragraphs

`TextFormatter.CreateParagraphCache` (internal in WPF, with `TextParagraphCache`, and public there only with the
`OPTIMALBREAK_API` build switch) breaks a paragraph into lines of the least total demerits with the algorithm of Knuth
and Plass instead of filling each line: every hard line (the text up to a `TextEndOfLine`) is formatted without a width
limit, its clusters become boxes and spaces (a space stretches by half its width and does not shrink), the break
opportunities of the line breaking rules and of the hyphenator become the possible breaks, and the set of breaks with the
least total demerits (line penalty 10, badness 100 times the cube of the adjustment ratio up to 10,000, hyphen penalty 50,
3,000 more for two hyphens in a row, as in TeX) is chosen. A line that cannot be made to fit takes a large penalty so a
word that is too long overflows alone. `TextParagraphCache.LineLengths` holds the number of source positions of each line;
`TextFormatter.RecreateLine` formats one line with exactly such a length (the line ends there whatever its width, with a
hyphen when the position is a hyphenation opportunity). A hard line that holds a tab is broken greedily, because the width of
a tab depends on where it ends up. The text indent applies to the first line of the paragraph only; a text marker is not
taken into account except for the width of the first line. The native engine is not in the sources, so its demerits are not
reproduced.

## Deviations from WPF

Line services features that are not reproduced, and anything else that differs:

- Hyphenation needs registered patterns (no pattern data is part of RPF) and works inside one text segment; the hyphenation of the
  line services (Windows component) is not used. Total-fit breaking is the algorithm of Knuth and Plass, not the native one.
- Justify only stretches spaces, which is all that WPF asks of the line services: `LineServicesCallbacks.GetParaProperties` sets
  `lsbrjBreakJustify` with `lskjFullInterWord` for justified paragraphs (`lsbrjBreakOptimal` with `lskjFullMixed` for total-fit
  paragraphs), never `lsbrjBreakWithCompJustify` (the East Asian punctuation compression of the line services), the character
  properties of a run only ever carry `fGlyphBased`, `fUnderline`, `fStrike` and `fInvisible` (never the `fCompress*` and `fExpand*`
  flags), and the glyph and character callbacks of full mixed justification expand and compress at spaces
  only (`LsExpType.AddWhiteSpace`; the ink expansion types that insert kashida, `AddInkContinuous` and `AddInkDiscrete`, are
  declared and never returned). So neither East Asian compression nor kashida insertion exists in WPF output, and RPF applies
  neither. What WPF's full mixed callbacks allow in total-fit paragraphs and RPF does not do: expanding between letters of a
  left-to-right run when no space can absorb the stretch (as an emergency measure, up to the column width).
- Line breaking implements the rules of UAX 14 for Unicode 15.1 with class tables generated from the Unicode data files, and passes the conformance
  test file of the standard (see "Conformance"); the native line services are not in the sources, so it was not compared with them. LB25 is the
  tailoring of Example 7 of UAX 14 and LB19a (Unicode 16) is not implemented.
- The managed shaper has no contextual shaping, ligatures, kerning or mirroring of paired punctuation in right-to-left
  runs; it maps one glyph to one code point. The renderer provider does the real shaping.
- `DependentLength` follows the definition above, not native values.
- The marker geometry is an interpretation (see above).
- A line takes at most 9600 characters of text (`MaxCharactersPerLine`, as `TextStore`): hidden runs and line ends do not count (the fetch loop of `TextStore` and `IsForceBreakRequired` count only `Plsrun.Text`, and WPF does not chop a hidden run as it chops a text run, so a hidden run of any length that ends at an index that fits in `Int32` belongs to the line whole), and the rest of the paragraph goes to the next line. Long paragraphs are shaped lazily, a few hundred characters past the width of the line.
- `GetIndexedGlyphRuns` puts every glyph run at the origin (0, 0) for a line that WPF formats as a `SimpleTextLine` and
  returns the runs at their position on the line for every other line. The conditions are those of WPF: no marker, indent,
  paragraph indent, line height, justification, right-to-left flow, collapsibility or paragraph decorations, no previous
  line break, no forced length, only text, tabs (with default tab stops only) and line ends, baseline alignment, no text
  effects, no number substitution and no decorations but one underline. WPF decides with `Typeface.CheckFastPathNominalGlyphs`, and RPF follows it for the part whose source is
  managed: every character needs a glyph in the face (a symbol face needs none), and the layout tables of the face are read
  as `FontFaceLayoutInfo.ComputeTypographyAvailabilities` reads them, through a port of the managed
  `LayoutEngine.GetComplexLanguageList` (GSUB and GPOS script, language system, feature and lookup lists; coverage tables of
  single, multiple, alternate and ligature substitutions, single and pair positioning, and the coverage sequences of
  chaining format 3; extension lookups; contextual, reverse chaining and cursive lookups count as covering and mark
  attachment lookups never do, as in WPF). The glyphs tested are those of the Latin, Latin Extended and kana ranges of
  `FontFaceLayoutInfo.fastTextRanges`. Text of those characters is not simple when the face has `ccmp`, `rlig`, `liga`,
  `clig`, `calt`, `kern`, `mark` or `mkmk` lookups over them or a `locl` form for a major language (Latin English or German,
  ideographic or kana Japanese), and a `locl` form of another language matters for the cultures other than English, German,
  Japanese and the invariant culture; text of ideographs needs a face without such features for the ideographic script; other
  text needs a face with none for any script. A malformed layout table leaves no typography, as in WPF. The native
  character classification table (`MILGetClassificationTables`, no source) was read from WPF 11.0.0 on Windows through
  `MS.Internal.Classification`: its complex, fast text and ideograph ranges decide which characters keep a line off the
  simple path, except in a symbol face, which shows complex characters on a simple line as in WPF. The face tested is the
  glyph typeface of the typeface, as `Typeface.TryGetGlyphTypeface` gives it, so a composite font is never simple and a
  face that font fallback chose does not make a line simple.
- The dictionary breakers of Windows and macOS have not been run.
- Display metrics for a family that has neither explicit composite metrics nor a resolvable font file, and a
  terminator-only line with default layout in `Display` mode, keep the earlier terminal rules (`NotSupportedException`
  before the source is called) unless a font file resolves or a measurer is registered.

## Still throwing `NotSupportedException`

- Negative source indices, undefined `TextAlignment`, `TextWrapping` or
  `FlowDirection` values.

## FormattedText

`FormattedText` takes its metrics from the lines of this formatter, as WPF does (`FormattedText.DrawAndCalculateMetrics`): the
text is formatted line by line with a text source that serves one run for each stretch of identical style, the paragraph
properties carry the flow direction, the alignment (including `Justify`), the line height and `WrapWithOverflow`, the width of
each line is `MaxTextWidth` or the entry of `SetMaxTextWidths`, and the line enumeration of WPF decides how many lines fit
(`MaxLineCount`, `MaxTextHeight`). When a line is cut, it is formatted again without wrapping and collapsed with a trailing
character or word ellipsis (`Trimming`). From the lines come `Width`, `WidthIncludingTrailingWhitespace`, `Height`, `Baseline`
of the first line, `Extent`, `OverhangAfter`, `OverhangLeading` (relative to the smallest `Start` of the lines),
`OverhangTrailing` and `MinWidth` (`FormatMinMaxParagraphWidth`).

Which layout is used depends on the registered text measurer:

- With no measurer, or with one that provides glyphs (`ITextGlyphProvider`, the Skia measurer), the formatter describes the
  text whenever its typefaces resolve to font files (a glyph provider shapes every typeface): `Width`,
  `WidthIncludingTrailingWhitespace`, `Height`, `Baseline`, `MinWidth`, `Extent` and the overhangs come from the lines,
  `Draw` (`DrawingContext.DrawText`) draws the lines with `TextLine.Draw` one below the other, as `FormattedText.Draw` of WPF
  does, so that single-style text is recorded as the glyph runs of its line like any other text, `BuildGeometry` takes the
  glyph outlines, the decoration lines (widened to the thickness of their pen) and rectangles of that drawing and combines
  them with the non-zero fill rule, and `BuildHighlightGeometry` is the union of `GetTextBounds` of every line, mirrored
  inside the paragraph width for right-to-left text, as in WPF.
- The measurer layout is used when a typeface has no font file and no glyph provider is registered, for text whose internal
  shaping options set font features or force a direction other than the left-to-right one the formatter resolves anyway (a
  left-to-right paragraph without right-to-left characters), and for the fallback text of a line that has no glyph run.
  Then single-style text is recorded as one `FormattedTextDrawCommand` that the renderer lays out (the Skia renderer, the
  XPS writer, ink bounds and hit testing read it as before) and other text as single-style pieces placed by the measurer.
- With any other measurer (the fixed-advance measurers of headless tests) the measurer decides the sizes, the line breaking,
  the drawing and the geometries. `Extent`, `OverhangAfter`, `OverhangLeading` and `OverhangTrailing` still come from the
  formatter lines when every typeface resolves to a font file, and are zero (`Extent` equals `Height`) otherwise. Such a
  measurer is an RPF seam (`TextServices.Measurer`) with no WPF counterpart: WPF always formats with its own text formatter.
  It is kept for the drawing because the framework measures through the same measurer (the caret, selection and hit testing
  of `TextBox`, `PasswordBox` and `RichTextBox`, and the layout of `TextBlock` runs), so glyphs placed at the advances of
  the font file would not line up with that layout, and because these measurers exist to make layout independent of the
  fonts a machine has installed. The only measurer RPF registers (`PlatformWpfBootstrap`) is the Skia measurer.

The text controls of RPF draw their runs through `FormattedText` (WPF draws them with `TextLine`), so with the Skia measurer a
`TextBlock`, `TextBox` or `RichTextBox` run is drawn as the glyph runs of its formatter line too. A `TextBlock` run takes both
its height and its baseline from that text, so that its glyphs sit on the line it reserves; its advance and the caret, selection
and hit testing of the controls still come from the measurer, whose advances (in 1/64 pixel) can differ from the ideal units
of the formatter by about a hundredth of a pixel.

The lines are formatted once for each state of the text, when a size is first read or the text is first drawn, and kept with
the commands that drew them until a property changes (any setter, any `Set...` range method and `PixelsPerDip`). Drawing the
same text again at the same origin into a recorder replays the kept commands: nothing is formatted or allocated. A glyph run
records one frozen geometry that every later drawing of the run shares, and since the text keeps its commands, its runs
share it from the first drawing. The geometry builds the packed outlines of `GlyphRun.BuildGeometry` only when a consumer
first reads it, so drawing new text reads no outline. The guidelines of a line at a baseline are frozen and shared by the
lines drawn at that baseline (eight baselines are kept). The outlines and the guidelines of the
kept commands are frozen, so drawings can share them, and the glyph runs are marked so that an element with a mirrored
flow direction draws them readable, as it does with a text command. A recorder of a derived type is drawn into through its
drawing methods every time. `BuildGeometry` reuses the commands kept for its origin
(recording them when the origin differs) and returns the normalized outlines of their glyph runs and new copies of the other
shapes, so the geometry it returns is never shared with a drawing.

Consumers of the glyph runs: the Skia renderer draws a run as text of its font file (or, for a typeface without a plain
font file, a style simulation or a sideways run, fills it from paths of its glyph outlines; see docs/glyph-outlines.md),
without reading the recorded geometry, the XPS writer writes a `Glyphs` element, a drawing group
keeps a `GlyphRunDrawing` (as the drawing context of a WPF drawing group does for `DrawGlyphRun`), and ink bounds and hit
testing take the ink box of the run at its baseline origin, as the bounds and hit-test walkers of WPF do, so a point between
two words hits the text.

The formatter formats in the `TextFormattingMode` of the constructor. Differences that remain: `TextAlignment.Justify` in the
measurer layout widens the inner spaces of every wrapped line, while the formatter justifies its own lines; the Skia renderer
rasterizes the glyphs with Skia, whose hinting and antialiasing differ from DirectWrite, and fills the managed outlines
of a run it cannot draw as text (without antialiasing for `TextRenderingMode.Aliased`); it finds them through `GeometryDrawCommand.GlyphRun`, an RPF addition.

The line tests also run in a [Native AOT fixture](../validation/TextFormatterLinesAot/README.md) that publishes without trim or AOT warnings and passes on Linux x64 (Windows and macOS were not tested).

Verified on Linux. Not verified on Windows or macOS.
