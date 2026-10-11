# Text alignment, right-to-left and bidirectional text

`TextBlock`, `TextBox` and `FormattedText` align lines, order mixed right-to-left and left-to-right text with the Unicode Bidirectional Algorithm and
shape each directional run in its own direction through HarfBuzz.

## Bidirectional algorithm

`src/RPF.PresentationCore/TextFormatting/Bidi*.cs` resolve embedding levels at the level WPF's managed `Bidi.cs` (dotnet/wpf v11.0.0,
`PresentationCore/MS/internal/TextFormatting/Bidi.cs`) implements the algorithm: the explicit embedding and override controls (LRE, RLE, LRO, RLO, PDF)
with WPF's maximum depth of 61, the weak rules W1 to W7, the neutral rules N1 and N2, the implicit rules I1 and I2, rule L1 (trailing white space and
separators take the paragraph level) and rule L2 (reordering by level). WPF's state machine was not transcribed line by line; the rules are written as
small methods with WPF's class numbering (`DirectionClass`, from `UnicodeClasses.cs`) and WPF's embedding stack limit.

- The bidirectional class of each code point comes from `BidiClassTable.cs`, generated from the Unicode Character Database 15.0 with Perl's
  `Unicode::UCD` (WPF reads native tables that are not in the managed sources). The isolate controls LRI, RLI, FSI and PDI, which WPF's algorithm
  predates, are other neutrals. Bracket pairs (rule N0) are not resolved, as in WPF; mirrored glyphs come from HarfBuzz for right-to-left runs.
- A paragraph without right-to-left characters or controls in a left-to-right element skips the algorithm and lays out exactly as before.

## Placement

WPF mirrors a right-to-left element and draws its lines with an anti-mirror, so positions in a right-to-left `TextBlock` or `TextBox` are measured from
the leading edge (the right edge on screen). RPF does the same: runs are placed from the leading edge in visual order (reversed for a right-to-left
paragraph), and every text command recorded by a right-to-left element, and every glyph run a `FormattedText` drew, is flipped back about its own
box (`UIElement.CopyRecordedCommands`, which now also flips the plain text of `TextBox`), so glyphs read correctly. `FrameworkElement.IsMirroredForText` is the element's right-to-left flow direction
(every right-to-left element is mirrored by itself or an ancestor), so text in a right-to-left element inside a right-to-left parent is no longer drawn
reversed.

- `TextBlock` (`TextBlock.Bidi.cs`, `TextBlock.Alignment.cs`): each line's appearance ranges are split at level boundaries; each fragment is shaped in
  the direction of its level. Caret rectangles (`TextPointer.GetCharacterRect`), `GetPositionFromPoint`, `IContentHost` hit testing and rectangles
  convert between the leading-edge space and the mirrored glyph boxes.
- `TextBox` (`TextBox.TextDirection.cs`): a right-to-left, bidirectional or justified line is drawn run by run; caret, selection,
  `GetRectFromCharacterIndex` and `GetCharacterIndexFromPoint` use the same runs. Other lines use the existing path unchanged. A right-to-left run is
  drawn through the shaped path on the baseline of the direct path that the left-to-right runs use.
- `FormattedText` (`FormattedText.Bidi.cs`): a right-to-left paragraph is placed from the right edge of `MaxTextWidth` (or ends at the origin when
  `MaxTextWidth` is 0), as WPF's `FormattedText` does; mixed lines are drawn as one run per level and style; `BuildHighlightGeometry` follows the runs.
  A plain text is drawn from the glyph runs of its formatter line; only where the measurer lays it out (no font file and no glyph provider) is its
  single run recorded as a text command, with its direction in `FormattedTextDrawCommand.Shaping`.
- Arrow keys: WPF moves the caret logically (`TextEditorSelection.OnMoveRightByCharacter` maps Right to the forward direction in a left-to-right
  paragraph and to backward in a right-to-left one); RPF's `TextBox` already did this and was not changed.

## Alignment

`TextBlock.TextAlignment` now places every line (`TextBlock.Alignment.cs`): Right puts the line end at the content edge, Center centers it, as WPF's
`CalcContentOffset` and the formatter's line alignment combine; overflowing lines get a negative offset. Left and Right mean the leading and trailing edge
in a right-to-left paragraph, because positions are measured from the leading edge. Justify widens the interior spaces (U+0020 and U+3000) of every line
except the last line of a paragraph; collapsed (trimmed) lines are not justified. `TextBox` adds Justify the same way (its trailing space is not
counted). Alignment applies after measuring, so the desired size is the natural width, as WPF ignores the alignment when it measures.

## Deviations and limits

- Line breaking is RPF's own: lines break where they did before; bidirectional ordering is applied per line afterwards (as WPF does within a line).
- Justification does not widen the underline or strikethrough of a widened space.
- Decorations that cover only part of a fragment in a right-to-left `TextBlock` are not mirrored with the glyphs.
- `TextBox` measures with the default font of the backend, as before; `TextBox` typography is not applied.
- `FormattedText` justification still lays out like left alignment.
- The RPF `TextFormatter`/`TextLine` implementation (`PortableTextFormatter`) does not use the algorithm yet.

Verified on Linux. Not verified on Windows or macOS, and not compared with WPF pixels.
