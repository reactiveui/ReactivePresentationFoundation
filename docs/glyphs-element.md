# Glyphs element

`System.Windows.Documents.Glyphs` builds a `GlyphRun` from `FontUri`, `UnicodeString`, `Indices`, `CaretStops`, `FontRenderingEmSize`, `StyleSimulations`, `IsSideways` and `BidiLevel`, and draws it with `Fill`.

## What works

* `Indices` is parsed as in WPF: semicolon separated glyph specifications of up to four comma separated values (glyph index, advance, horizontal offset, vertical offset, the last three in hundredths of an em), with an optional `(characters[:glyphs])` cluster prefix. A specification without a glyph index takes the glyph of the current character of `UnicodeString`. Characters after the last specification get default one to one glyphs. Values are interpreted in order, so an unreadable advance is reported before a fifth value is.
* `CaretStops` is a string of hexadecimal digits, four stops per digit, most significant bit first. Stops after the specification are set. The stop count is the length of `UnicodeString` plus one, or the glyph count plus one when there is no Unicode string.
* The exception for malformed input carries the WPF message. Malformed caret stops name the `CaretStops` parameter.
* A relative `FontUri` is resolved against the base URI of the element. When the base URI is an XPS package URI, a font outside that package is refused with a `FileFormatException`.
* A missing `OriginX` or `OriginY` comes from the alignment box: the baseline for `OriginY`, and the left edge (right edge for an odd `BidiLevel`) for `OriginX`.
* The glyph run is drawn between a guideline at the baseline and its `Pop`, so a renderer that snaps to guidelines places the baseline on a pixel.
* `StyleSimulations` selects the simulated typeface and `IsSideways` selects the vertical advances.

## What does not work

* Hit testing is not overridden, as in WPF; whether a click on the empty part of the alignment box hits depends on the renderer.

Verified on Linux. Not verified on Windows or macOS.
