# Ink Serialized Format

Ported from dotnet/wpf v11.0.0 `MS/internal/Ink/InkSerializedFormat/*`, `StrokeCollection`, `Stroke`, `DrawingAttributes`, `ExtendedPropertyCollection` and `StylusPointDescription`. The code is in `src/RPF.PresentationCore/Ink/Serialization/` and is plain managed code without reflection, `Marshal` or `unsafe`, so it is Native AOT compatible.

## What works

- `StrokeCollection(Stream)`, `Save(Stream)` and `Save(Stream, bool)` read and write the format with the upstream argument checks and exception types. Writing uses the compression choices of WPF; reading accepts every compression that WPF reads (Huffman, Gorilla, LZ, delta-delta, and none).
- Persisted: stylus point X, Y, pressure and additional packet properties with their metrics, drawing attributes (color, width, height, stylus tip, stylus tip transform, highlighter, ignore pressure, fit to curve, and the version 1 pen size and raster operation handling), the transform tables, and the extended properties of strokes and collections for every supported value type.
- The base64 text form and the GIF comment form are read; `StrokeCollectionConverter` converts to and from the base64 text.
- The `InkCanvas` clipboard writes and reads this format, see ink-canvas.md.

## What does not

- Streams written by real WPF were not available. Compatibility is checked against byte sequences derived by hand from the upstream source (empty collection, one stroke with two points with default and with changed attributes) and against hand built streams for the version 1 attribute handling.
- Not verified on Windows or macOS, and not read by WPF itself.

Verified on Linux. Not verified on Windows or macOS.
