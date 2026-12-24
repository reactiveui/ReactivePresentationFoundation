# System.Windows.Media.TextFormatting

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.TextFormatting

`System.Windows.Media.TextFormatting` breaks styled text into lines. It is for text editors, document viewers and custom layout.

Most applications never need it. Use `TextBlock` for normal text, or `FormattedText` inside your own drawing. See [Text and fonts](../graphics/text-and-fonts.md). Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

## How it works

1. You write a class that derives from `TextSource`. It returns your text one run at a time. A run is a piece of text with one style.
2. You create a `TextFormatter`.
3. You call `FormatLine` for each line. It returns a `TextLine`.
4. You draw the line, then dispose it.

Positions are counted in characters from the start of your source.

## Formatting

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextFormatter` | abstract class | Builds lines from your text. | `Create`, `FormatLine`, `FormatMinMaxParagraphWidth`, `Dispose` |
| `TextSource` | abstract class | Supplies your text to the formatter. | `GetTextRun`, `GetPrecedingText`, `PixelsPerDip`, `GetTextEffectCharacterIndexFromTextSourceCharacterIndex` (maps a position for text effects). Limit: RPF does not call `GetPrecedingText` |
| `TextRunCache` | class | Remembers runs so lines format faster. Tell it when text changes. | `Change`, `Invalidate` |
| `TextLine` | abstract class | Is one laid out line. | `Draw`, `Width`, `Height`, `Baseline`, `Length`, `Collapse`, `GetCharacterHitFromDistance` |
| `TextLineBreak` | class | Carries state from one line to the next. | `Dispose` |
| `MinMaxParagraphWidth` | struct | Gives the narrowest and widest useful paragraph width. | `MinWidth`, `MaxWidth` |

<details>
<summary><code>TextLine</code> members</summary>

RPF's lines throw `ObjectDisposedException` when you use most members after `Dispose`. A position outside the line throws `ArgumentOutOfRangeException`. A `CharacterHit` names a position by character index and trailing length.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Length`, `NewlineLength`, `TrailingWhitespaceLength` | property | `int` (read-only) | Characters in the line, in its line ending and in its end spaces. |
| `DependentLength` | property | `int` (read-only) | Characters after the line that affected where it broke. |
| `Start`, `Width`, `WidthIncludingTrailingWhitespace` | property | `double` (read-only) | The left start and the measured width, without or with end spaces. |
| `Height`, `TextHeight`, `Extent` | property | `double` (read-only) | Line height, text height and height of the drawn shapes. |
| `Baseline`, `TextBaseline` | property | `double` (read-only) | Distance from the top to the line letters sit on. |
| `MarkerBaseline`, `MarkerHeight` | property | `double` (read-only) | The same for a list marker. RPF returns `Baseline` and `Height`. |
| `OverhangLeading`, `OverhangTrailing`, `OverhangAfter` | property | `double` (read-only) | How the drawn shapes sit against the start, end and bottom. |
| `HasOverflowed`, `HasCollapsed`, `IsTruncated` | property | `bool` (read-only) | Say if text did not fit, was trimmed or was cut. |
| `PixelsPerDip` | property | `double` | The screen scale. |
| `Draw` | method | `void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion)` | Draws the line. Throws `ArgumentNullException` for a `null` context. |
| `Collapse` | method | `TextLine Collapse(params TextCollapsingProperties[] collapsingPropertiesList)` | Trims the line. Throws `ArgumentNullException` for a `null` or empty list. |
| `GetTextCollapsedRanges` | method | `IList<TextCollapsedRange> GetTextCollapsedRanges()` | The trimmed ranges. It returns `null` when nothing was trimmed. |
| `GetCharacterHitFromDistance`, `GetDistanceFromCharacterHit` | method | `CharacterHit GetCharacterHitFromDistance(double distance)`<br>`double GetDistanceFromCharacterHit(CharacterHit characterHit)` | Convert between a distance and a position. |
| `GetNextCaretCharacterHit`, `GetPreviousCaretCharacterHit`, `GetBackspaceCaretCharacterHit` | method | `CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)`<br>`CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)`<br>`CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit)` | Move the caret. Backspace moves like previous. |
| `GetTextBounds` | method | `IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength)` | Rectangles for a range. A length of 0 throws `ArgumentOutOfRangeException`. |
| `GetTextRunSpans`, `GetIndexedGlyphRuns` | method | `IList<TextSpan<TextRun>> GetTextRunSpans()`<br>`IEnumerable<IndexedGlyphRun> GetIndexedGlyphRuns()` | The runs and glyph runs of the line. |
| `GetTextLineBreak` | method | `TextLineBreak GetTextLineBreak()` | State to pass to the next `FormatLine`, or `null`. |
| `Dispose` | method | `void Dispose()` | Releases the line. |

</details>

<details>
<summary><code>TextFormatter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Create` | method | `static TextFormatter Create()`<br>`static TextFormatter Create(TextFormattingMode textFormattingMode)` | Makes a formatter. `Create` throws `InvalidEnumArgumentException` for an unknown mode. |

</details>

## Runs

A `TextRun` is one piece of the text. Return a different kind of run for text, line ends and pictures.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextRun` | abstract class | Is the base for every run. | `Length`, `Properties`, `CharacterBufferReference` |
| `TextCharacters` | class | Holds characters with a style. | Constructors |
| `TextHidden` | class | Hides characters that still count. | Constructor |
| `TextEndOfLine` | class | Ends a line. | Constructor |
| `TextEndOfParagraph` | class | Ends a paragraph. | Constructor |
| `TextEndOfSegment` | class | Ends a `TextModifier` span. | Constructor |
| `TextModifier` | abstract class | Changes the style of the runs that follow. | `ModifyProperties`, `HasDirectionalEmbedding`, `FlowDirection` |
| `TextEmbeddedObject` | abstract class | Places a picture or control inside a line. | `Format`, `Draw`, `ComputeBoundingBox`, `BreakBefore`, `BreakAfter`, `HasFixedSize` (Limit: RPF does not read it) |
| `TextEmbeddedObjectMetrics` | class | Gives the size of an embedded object. | `Width`, `Height`, `Baseline` |

<details>
<summary><code>TextRun</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextCharacters` | constructor | `TextCharacters(..., TextRunProperties textRunProperties)` | The `TextCharacters` constructor throws `ArgumentOutOfRangeException` for a length or font size of 0 or less. |
| `TextHidden` | constructor | `TextHidden(int length)` | The `TextHidden` constructor throws `ArgumentOutOfRangeException` for a length of 0 or less. |
| `TextEndOfLine` | constructor | `TextEndOfLine(int length)`<br>`TextEndOfLine(int length, TextRunProperties textRunProperties)` | The `TextEndOfLine` constructor throws `ArgumentOutOfRangeException` for a length of 0 or less. |
| `TextEndOfSegment` | constructor | `TextEndOfSegment(int length)` | The `TextEndOfSegment` constructor throws `ArgumentOutOfRangeException` for a length of 0 or less. |

</details>

## Style and paragraph settings

You derive from the property classes and return your own values.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextRunProperties` | abstract class | Sets the style of a run. | `Typeface`, `FontRenderingEmSize`, `ForegroundBrush`, `CultureInfo`, `TextDecorations`, `TextEffects` |
| `TextParagraphProperties` | abstract class | Sets the layout of a paragraph. | `TextAlignment`, `TextWrapping`, `FlowDirection`, `LineHeight`, `Indent`, `Tabs` |
| `TextRunTypographyProperties` | abstract class | Turns on OpenType font features, such as small capitals. | `Capitals`, `Kerning`, `StandardLigatures`, `NumeralStyle`, `OnPropertiesChanged` |
| `TextTabProperties` | class | Describes one tab stop. | `Location`, `Alignment`, `TabLeader`, `AligningCharacter` |
| `TextTabAlignment` | enum | Says how text lines up at a tab stop. | Values: `Left`, `Center`, `Right`, `Character` |
| `TextMarkerProperties` | abstract class | Describes a list marker, such as a bullet. | `Offset`, `TextSource` |
| `TextSimpleMarkerProperties` | class | Makes a standard bullet or number marker. | Constructor, `Offset` |

<details>
<summary><code>TextSimpleMarkerProperties</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextSimpleMarkerProperties` | constructor | `TextSimpleMarkerProperties(TextMarkerStyle style, double offset, int autoNumberingIndex, TextParagraphProperties textParagraphProperties)` | The `TextSimpleMarkerProperties` constructor throws `ArgumentException` for a style that is not a bullet or number, and `ArgumentOutOfRangeException` for an index of 0 or less. |

</details>

<details>
<summary><code>TextRunProperties</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Typeface`, `FontRenderingEmSize` | property | `Typeface`: `Typeface` (read-only)<br>`FontRenderingEmSize`: `double` (read-only) | The font and size. Sizes must be positive and finite. |
| `FontHintingEmSize` | property | `double` (read-only) | The size for hinting. Limit: RPF does not use it. |
| `ForegroundBrush`, `BackgroundBrush` | property | `Brush` (read-only) | Paint for the letters and behind them. |
| `TextDecorations`, `TextEffects` | property | `TextDecorations`: `TextDecorationCollection` (read-only)<br>`TextEffects`: `TextEffectCollection` (read-only) | Lines such as underline, and restyled ranges. |
| `CultureInfo`, `NumberSubstitution` | property | `CultureInfo`: `CultureInfo` (read-only)<br>`NumberSubstitution`: `NumberSubstitution` (read-only) | The language and digit shapes. `NumberSubstitution` defaults to `null`. |
| `BaselineAlignment` | property | `BaselineAlignment` (read-only) | Raises or lowers the run. Default `Baseline`. |
| `TypographyProperties` | property | `TextRunTypographyProperties` (read-only) | OpenType features. Default `null`. |
| `PixelsPerDip` | property | `double` | The screen scale. |

</details>

<details>
<summary><code>TextDecorationCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TextDecorationCollection` | constructor | `TextDecorationCollection(IEnumerable<TextDecoration> collection)` | The `TextDecorationCollection` constructor, `Add` and `Insert` throw `ArgumentException` for a `null` item. |
| `Add`, `Insert` | method | `void Add(TextDecoration value)`<br>`void Insert(int index, TextDecoration value)` | `Add` and `Insert` throw `ArgumentException` for a `null` item. |
| `CopyTo` | method | `void CopyTo(TextDecoration[] array, int index)` | `CopyTo` throws `ArgumentException` for an array of the wrong shape or type, and `ArgumentOutOfRangeException` for a negative index or too little room. |

</details>

<details>
<summary><code>TextParagraphProperties</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FlowDirection`, `TextAlignment`, `TextWrapping` | property | `FlowDirection`: `FlowDirection` (read-only)<br>`TextAlignment`: `TextAlignment` (read-only)<br>`TextWrapping`: `TextWrapping` (read-only) | Reading direction, alignment and wrapping. |
| `LineHeight` | property | `double` (read-only) | Line height. 0 lets the font decide. |
| `Indent`, `ParagraphIndent` | property | `double` (read-only) | Space before the first line, and before every line. `ParagraphIndent` defaults to 0. |
| `FirstLineInParagraph` | property | `bool` (read-only) | Says if this line starts a paragraph. A marker shows only then. |
| `DefaultTextRunProperties` | property | `TextRunProperties` (read-only) | The style used where no run gives one. |
| `Tabs`, `DefaultIncrementalTab` | property | `Tabs`: `IList<TextTabProperties>` (read-only)<br>`DefaultIncrementalTab`: `double` (read-only) | Tab stops, and the spacing when there are none. A negative or too large spacing throws `ArgumentOutOfRangeException`. |
| `TextDecorations`, `TextMarkerProperties` | property | `TextDecorations`: `TextDecorationCollection` (read-only)<br>`TextMarkerProperties`: `TextMarkerProperties` (read-only) | Paragraph lines and list marker. Default `null`. |
| `AlwaysCollapsible` | property | `bool` (read-only) | Lets `Collapse` work on a line that fits. Default `false`. |

</details>

<details>
<summary><code>TextRunTypographyProperties</code> members</summary>

You implement every property. Each turns on an OpenType feature of the font. A font without the feature looks the same. Call `OnPropertiesChanged` after you change a value.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StandardLigatures`, `ContextualLigatures`, `DiscretionaryLigatures`, `HistoricalLigatures` | property | `bool` (read-only) | Joined letter pairs. |
| `ContextualAlternates`, `HistoricalForms`, `CaseSensitiveForms` | property | `bool` (read-only) | Shape choices by neighbors, age or capitals. |
| `AnnotationAlternates`, `StylisticAlternates`, `StandardSwashes`, `ContextualSwashes` | property | `int` (read-only) | A number that picks a variant. 0 means off. |
| `StylisticSet1`, `StylisticSet2`, `StylisticSet3`, `StylisticSet4`, `StylisticSet5`, `StylisticSet6`, `StylisticSet7`, `StylisticSet8`, `StylisticSet9`, `StylisticSet10` | property | `bool` (read-only) | Turn on one of the font's style sets. |
| `StylisticSet11`, `StylisticSet12`, `StylisticSet13`, `StylisticSet14`, `StylisticSet15`, `StylisticSet16`, `StylisticSet17`, `StylisticSet18`, `StylisticSet19`, `StylisticSet20` | property | `bool` (read-only) | Turn on one of the font's style sets. |
| `Capitals`, `Variants`, `Fraction` | property | `Capitals`: `FontCapitals` (read-only)<br>`Variants`: `FontVariants` (read-only)<br>`Fraction`: `FontFraction` (read-only) | Small capitals, superscript or subscript, and fraction style. |
| `NumeralStyle`, `NumeralAlignment`, `SlashedZero` | property | `NumeralStyle`: `FontNumeralStyle` (read-only)<br>`NumeralAlignment`: `FontNumeralAlignment` (read-only)<br>`SlashedZero`: `bool` (read-only) | Digit shape, digit width and a zero with a slash. |
| `CapitalSpacing`, `Kerning` | property | `bool` (read-only) | Extra space between capitals, and adjusted letter pairs. |
| `MathematicalGreek` | property | `bool` (read-only) | Greek letters in math style. |
| `EastAsianLanguage`, `EastAsianWidths`, `EastAsianExpertForms` | property | `EastAsianLanguage`: `FontEastAsianLanguage` (read-only)<br>`EastAsianWidths`: `FontEastAsianWidths` (read-only)<br>`EastAsianExpertForms`: `bool` (read-only) | Forms for East Asian text. |

</details>

## Trimming long lines

Trimming replaces text that does not fit with a symbol, such as `...`. A collapsed line is a line that was trimmed this way.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TextCollapsingProperties` | abstract class | Describes how to trim. | `Width`, `Symbol`, `Style` |
| `TextTrailingCharacterEllipsis` | class | Trims after any character. | Constructor |
| `TextTrailingWordEllipsis` | class | Trims after a whole word. | Constructor |
| `TextCollapsingStyle` | enum | Says where trimming can happen. | Values: `TrailingCharacter`, `TrailingWord` |
| `TextCollapsedRange` | class | Reports what a line left out. | `TextSourceCharacterIndex`, `Length`, `Width` |

> [!IMPORTANT]
> **Limit: the collapsing symbol.** On the `Portable` backend, the symbol must be a `TextCharacters` run. Anything else throws `NotSupportedException`.

## Positions and bounds

These types help you move the [caret](../documents/rich-text-editing.md) and find text on screen.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CharacterHit` | struct | Names a position inside a line. | `FirstCharacterIndex`, `TrailingLength` |
| `TextBounds` | class | Gives the rectangle that holds a range of text. | `Rectangle`, `FlowDirection`, `TextRunBounds` |
| `TextRunBounds` | class | Gives the rectangle of one run. | `Rectangle`, `TextRun`, `Length` |
| `IndexedGlyphRun` | class | Links a row of drawn letter shapes to your text positions. | `GlyphRun`, `TextSourceCharacterIndex`, `TextSourceLength` |
| `InvertAxes` | enum | Mirrors a line while drawing it. | Values: `None`, `Horizontal`, `Vertical`, `Both` |

## Text buffers

These types point at characters without copying them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CharacterBufferReference` | struct | Points at a start position in a string or character array. | Constructors |
| `CharacterBufferRange` | struct | Points at a range of characters. | `CharacterBufferReference`, `Length`, `Empty` |
| `CultureSpecificCharacterBufferRange` | class | Adds a language to a range, for text before the line. | `CultureInfo`, `CharacterBufferRange` |
| `TextSpan<T>` | class | Gives a length and the value it applies to. | `Length`, `Value` |

<details>
<summary><code>CharacterBufferRange</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CharacterBufferReference` | constructor | `CharacterBufferReference(char[] characterArray, int offsetToFirstChar)`<br>`CharacterBufferReference(string characterString, int offsetToFirstChar)` | The `CharacterBufferReference` constructor throws `ArgumentOutOfRangeException` for a start outside the text. |
| `CharacterBufferRange` | constructor | `CharacterBufferRange(char[] characterArray, int offsetToFirstChar, int characterLength)` and string forms | The `CharacterBufferRange` constructor throws `ArgumentOutOfRangeException` for a range outside the text. |

</details>

## Limits on the Portable backend

> [!IMPORTANT]
> **Limit: values that RPF rejects.** `FormatLine` throws `NotSupportedException` for a negative start position. It also needs positive, finite font sizes and widths.

> [!IMPORTANT]
> **Limit: very long sources.** Run positions must fit in a 32-bit whole number.

Line breaks and letter positions can differ slightly from Windows.

## See also

- [Text and fonts](../graphics/text-and-fonts.md)
- [TextBlock](../controls/text-block.md)
- [Flow documents](../documents/flow-documents.md)
- [System.Windows.Media](system-windows-media.md)
