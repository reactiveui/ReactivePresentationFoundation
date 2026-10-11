# TextBox text properties

`TextBox` measures, wraps, places the caret, hit tests and draws its text with the properties of the control, through the services `TextBlock` uses: `TextRunServices.Measure` for widths and `FormattedText` for drawing. There is no separate text path.

## What is read

| Property | Effect |
| --- | --- |
| `FontFamily`, `FontWeight`, `FontStyle`, `FontStretch` | The `Typeface` of every width and of every drawn run, including the per-character font fallback of the text backend. |
| `FontSize` | Size of the run. The line height is the line spacing of the font at that size (the height `TextRunServices.Measure` returns), rounded to whole pixels in display mode; without a text backend it falls back to `FontSize * 1.4`. The caret, hit testing, the extent, `LineUp` and `LineDown`, `MinLines`, `MaxLines` and the auto size follow it. |
| `TextOptions.TextFormattingMode` | Read with the inherited value of the element; a change drops the style and invalidates measure. In display mode advances and the line height are rounded at the DPI of the element. |
| `Typography.*` attached properties | Compiled by `TypographyFeatures.Compile` into the OpenType feature list that is passed with the shaping options to measure and draw. |
| `NumberSubstitution.CultureSource`, `CultureOverride`, `Substitution` | `DigitSubstitution.Apply` replaces the digits of a line before it is measured and drawn. The text of the control is not changed, and the substituted line has the length of the original, so every offset is the same. On a `TextBox` the properties affect measure and render and `CultureSource` defaults to `User`, as on a WPF `FrameworkElement`. They are not inherited from ancestors yet: WPF gives every `FrameworkElement` the inheriting metadata, which RPF does not (see "Not done"). |
| `Language` (`xml:lang`) | The specific culture of the language is the culture of the drawn `FormattedText` and the text culture of the digit substitution. The tag is passed to the shaper as `TextShapingOptions.Language` (none for en-US and the invariant culture). |
| `FlowDirection`, `TextAlignment` | As before: runs of a line that is right to left, bidirectional or justified are placed by `TextBox.TextDirection.cs` and drawn with the direction of their level. |
| `TextDecorations` | Drawn by `FormattedText` as `TextBlock` draws them (underline, strikethrough, overline, baseline with their pens). The property has the render-only metadata and the per-owner default of WPF. |

All of these go through one captured `TextBoxTextStyle`. It is dropped when one of the properties changes, and the cached lines are rebuilt then. A change of any of them invalidates measure, as the metadata of WPF says.

The consumers are: the desired size and the extent (`MeasureOverride`, `ExtentSize`), line breaking (`TextBoxParagraph`), the caret rectangle (`GetRectFromCharacterIndex`), `GetCharacterIndexFromPoint` and the pointer selection, the selection rectangles, the drawing of normal and selected text, the composition underline of an input method, the spelling squiggles, `LineCount`, `GetLineText`, `GetLineLength` and the rectangles of the text pattern, which are built from the caret rectangles.

## Compatibility switch

`FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty` defaults to `true`, as in WPF on .NET. When it is `true` the display always shows the `Text` property. When it is set to `false`, an edit that a binding round trip reverts, so that `Text` ends with the value it had before the edit, leaves the edited text on display, which is the WPF 4.0 behavior the switch exists for. The next change of `Text` or the next edit synchronizes the display again. The first edit of any text box reads the switch and seals the compatibility switches, so set it before the first edit; a later change throws `InvalidOperationException`, as in WPF.

## Typing in a large text

The lines of an explicit paragraph, their wrapping and their widths are cached by paragraph text, wrapping, width and text style. A keystroke lays out and measures the paragraph it edits, and a text element boundary is found by walking the line of the caret, not the whole text. `TextBoxTypingCostTests` counts the measured characters of a keystroke in a text of 10,000 characters.

## Viewport culling

Only the lines that intersect the viewport (the scroll viewer offset and extent, or the clip when there is no viewer) are recorded when the text is drawn. `TextBoxTypingCostTests` counts them with 10,000 lines.

## Number substitution inheritance

The three `NumberSubstitution` properties are inherited from `FrameworkElement` and `FrameworkContentElement`; `TextBox` registers no metadata of its own.

## Clipboard

Copy and cut read `FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure` (sealing the switches). A clipboard failure is swallowed when it is false and thrown as `ExternalException` when it is true; `RichTextBox` shares the path (`TextEditorClipboard`). `PasswordBox` never writes the clipboard.

Verified on Linux. Not verified on Windows or macOS.
