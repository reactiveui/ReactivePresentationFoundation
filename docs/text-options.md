# Text options

`System.Windows.Media.TextOptions` belongs to PresentationFramework, matching the .NET Windows Desktop 10.0.13 reference contract. Its three public static readonly dependency-property fields and six attached getter/setter methods store values on the supplied `DependencyObject`.

| Property | Default | Accepted values | Metadata |
| --- | --- | --- | --- |
| TextFormattingMode | Ideal | Ideal, Display | FrameworkPropertyMetadata: AffectsMeasure, AffectsRender, Inherits |
| TextRenderingMode | Auto | Auto, Aliased, Grayscale, ClearType | FrameworkPropertyMetadata: AffectsRender, Inherits |
| TextHintingMode | Auto | Auto, Fixed, Animated | UIPropertyMetadata; no inheritance or layout flags |

The formatting and rendering options use the existing dependency-property inheritance and framework invalidation mechanisms. Local values override inheritance; clearing a local value reveals the inherited value. Hinting is registered by the internal Core owner `MS.Internal.Media.TextOptionsInternal` and exposed through `AddOwner`, preserving the original property identity and metadata. It does not inherit.

All six methods throw `ArgumentNullException` for a null `element`. Undefined enum values fail dependency-property validation, including direct `SetValue` calls, without changing the stored value. Any dependency object supports local storage. The text hosts listed below read the options; the sections say exactly what each option changes.

The tests cover defaults, metadata, accepted enum values, independent local storage, null guards, invalid values, inheritance, local precedence, and clearing.

## Metrics mode: `TextOptions.TextFormattingMode`

- `TextBlock` (and with it `AccessText` and the content of `Label`) reads the inherited mode. In `Ideal` mode advances and line metrics keep the fractional values of the shaper.
- In `Display` mode every cluster advance is rounded to whole device pixels at the DPI of the element (`VisualTreeHelper.GetDpi`), and the height and baseline of a line are rounded to whole pixels. A positive height never becomes zero.
- `FormattedText` takes the mode from its constructors and from `FormattedText.SetElementMetrics`; `PixelsPerDip` is the scale of the rounding.
- The shared services take the mode through `TextShapingOptions.DisplayPixelsPerDip` (zero means ideal). `TextRunServices.Measure` and `Shape` round the clusters of a backend without its own support, and the Skia shaper (`SkiaTextLayout`) rounds the glyph advances so that drawing matches measuring. A text box batch passes the same option to get the same metrics.
- `TextRenderingMode` and `TextHintingMode` are separate from the metrics mode. The Skia renderer reads both from the element (`SkiaRenderHints`) and applies them to the font when it draws (`SkiaHintState.ApplyToFont`): `Aliased`, `Grayscale` and `ClearType` select the aliased, grayscale and subpixel edging of the glyphs; `Fixed` selects full hinting without subpixel positioning; `Animated` selects no hinting with subpixel positioning; `Auto` leaves the font as it is. Neither changes the advances used for layout.

## Number substitution

- The attached `NumberSubstitution.CultureSource`, `CultureOverride` and `Substitution` properties are inherited and affect measure and render on `FrameworkElement` and `FrameworkContentElement`, as in WPF. The default culture source is `User` on elements and `Text` on content elements.
- `MS.Internal.Text.DynamicPropertyReader.GetNumberSubstitution` is the one place that reads the three properties.
- `DigitSubstitution` replaces the European digits of a run before it is measured, shaped and drawn. `FormattedText.Text` keeps the original characters; the drawn characters are the glyphs of the formatter lines, or `FormattedTextDrawCommand.DrawnText` where the measurer lays out a single-style text. `FormattedText.SetNumberSubstitution` uses the same path.
- Deviation: the percent, group and decimal symbols are only replaced when they stand beside a European digit; WPF replaces them wherever they occur in a substituted run.

## Language

- `FrameworkElement.Language` and `xml:lang` reach every run through `DynamicPropertyReader.GetCultureInfo` (the culture of the run, used for number substitution with `CultureSource.Text` and for hyphenation) and `GetShapingLanguage` (the tag handed to the shaper).
- The Skia shaper sets the language of the HarfBuzz buffer, so `locl` forms are selected, and passes it to the font fallback (`SKFontManager.MatchCharacter` on Windows and macOS, the `lang` property of the fontconfig pattern on Linux). The language is part of the shaping cache key. The default language `en-US` sets nothing, so existing text shapes as before.

## Hyphenation

`TextBlock.IsHyphenationEnabled` breaks a word that overflows a wrapped line at an opportunity from `RPF.Text.HyphenationPatterns` (registered per culture, the culture is the one of the run). The head of the word and a hyphen in the typeface of the run must fit the line; the hyphen is drawn as an extra fragment at the end of the line and is not part of the text.

## Checked against upstream with no change

- `LineStackingStrategy` (`BlockLineHeight`, `MaxHeight`) follows `LineProperties.CalcLineAdvance`.
- The trimming ellipsis uses the default run properties of the host, as `Line.cs` does with `paraProperties.DefaultTextRunProperties`; it now also uses the language and the metrics mode of the host.
- `TextEffects` fragments keep their effects when a line is broken by hyphenation.

## Flow content

`RichTextBox` (and with it the pages of a `FlowDocument` and the three viewers, which host their columns in a `RichTextBox`) reads the metrics mode, the language and the number substitution per run through `MS.Internal.Text.RunTextOptions`, the same `DynamicPropertyReader` helpers `TextBlock` uses. A change of one of these properties on the document or on the host lays the content out again. Display mode rounds the widths of runs; the line height of flow content stays the flow block metric. List markers still measure in ideal mode.

## `FormattedText` language

`FormattedText` derives the shaping language from the culture of the text, and `SetCulture(culture, start, count)` applies it per range. An invariant or en-US culture selects none.

## Hyphenation placement

On a right-to-left line the hyphen is placed at the visual end, the left edge. A line collapsed by trimming is not hyphenated, as upstream: `ParaEllipsisLineProperties` forces no wrap and has no hyphenator, and `LineServicesCallbacks` allows hyphenation only for wrapping paragraphs.

## Open

- Nothing is open in code: the shapers of the text formatter pass the language of the culture of a run (see [text-formatter-lines.md](text-formatter-lines.md)).

Authority: local `artifacts/verification-packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationFramework.dll` and companion XML; official WPF [TextOptions.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Media/TextOptions.cs) and [TextOptionsInternal.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Media/TextOptionsInternal.cs), inspected through the GitHub connector. Number substitution, metrics and hyphenation follow `DynamicPropertyReader.cs`, `FrameworkElement.cs` and `Line.cs` of dotnet/wpf v11.0.0.

Verified on Linux. Not verified on Windows or macOS.
