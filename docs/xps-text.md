# Text in XPS pages

`XpsSerializationManager`, `XpsDocumentWriter`, `PrintDialog.PrintVisual` and the paginators of flow documents write every piece of text a visual draws, not only glyph runs. `TextBlock`, `Label`, `TextBox`, flow content and `DrawingContext.DrawText` all draw text with a text command; the serializer turns each command into `Glyphs` elements.

## What is written

- Text drawn by formatted text that has several formatting runs, wrapped lines or decorations is already split into one command for each line and run, with the decorations as line commands. Each plain run becomes one `Glyphs` element with its brush, size, origin on the baseline and `UnicodeString`; decorations are written as paths.
- When the registered text measurer implements `RPF.Media.ITextGlyphProvider` (the Skia measurer does), the glyphs, advances, offsets and clusters are the ones the screen renderer draws, including fallback fonts. `Indices` carries what differs from the character map of the font: ligatures, combining marks, kerned advances. The font file the renderer used is embedded as an obfuscated subset, exactly as for a glyph run.
- A right-to-left run is written with `BidiLevel="1"`, its origin at the right edge and its glyphs in reading order.
- When the font of a run cannot be opened (no file path known, a face the strict font reader refuses, an unsupported font), or its embedding rights forbid embedding, the text is written as the outlines of its glyphs in a `Path`. Text is never dropped while a font or an outline provider is available.
- When no glyph provider is registered, each character takes the glyph and advance its font gives it (no kerning, no joining, no ligatures), with the font of the typeface or the installed font of its family. Complex scripts are therefore not shaped in this case; register `SkiaTextMeasurer` for shaped output.
- The text of a `Hyperlink` in flow content is written as `Glyphs` elements that carry `FixedPage.NavigateUri` (a loaded page navigates through the pseudo-hyperlink handling of `FixedPage`). The page host (`RichTextBoxView`) answers `RPF.Presentation.IVisualNavigateUriProvider.GetNavigateUri` for the area of each drawn run; the writer takes the link from the innermost `Hyperlink` at the centre of the run. Text is drawn per formatted run, so a link boundary is also a run boundary; a run that holds text inside and outside a link is not split and takes the link of its centre.
- Text drawn without a font face (plain text commands, for example in a `TextBox`) uses the plain text font of the renderer and the same baseline the renderer uses.

## Not done

- On Windows and macOS the Skia faces come from the platform font manager and have no known file; they are looked up by family, weight and style among the installed fonts, and written as outlines when that fails.
- A face of a font collection (`.ttc`, `.otc`) is written as glyphs when the renderer names its face index. `RPF.Media.ShapedTextRun` has the additional property `FaceIndex` (default 0, set with an object initializer; it is not a constructor parameter), which is the zero-based index of the face in the font file the run names; the writer opens the face as `file.ttc#FaceIndex` and the `FontUri` of the `Glyphs` element carries the same fragment. The strict font reader refuses some installed collections (for example `wqy-zenhei.ttc`, whose table offsets are not multiples of four); text in such a face is still written as outlines.

Verified on Linux. Not verified on Windows or macOS.

The text writing tests also run in a [Native AOT fixture](../validation/XpsTextAot/README.md) (Linux x64, Windows and macOS were not tested). It publishes with 38 analysis warnings that come from the XAML schema registries and the collection-view registry, none from the XPS writer, and passes; the two tests that load the saved package through the XAML loader are not part of it.
