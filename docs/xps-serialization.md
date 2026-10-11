# XPS serialization: rasterized content, bitmaps, fonts and background work

`XpsSerializationManager`, `XpsSerializationManagerAsync`, `XpsDocumentWriter` and `PrintDialog.PrintVisual` write a visual tree as fixed pages. Text is described in [text in XPS](xps-text.md); this page covers what markup cannot express, how bitmaps are stored and how the background manager splits its work.

## Content written as an image

WPF writes what fixed page markup cannot hold as an image at 150 dots per inch (`Configuration.RasterizationDPI` upstream). RPF does the same through the visual rasterizer the rendering host registers (`ImageServices.VisualRasterizer`; the Skia host registers one):

- A visual with an `Effect` (blur, drop shadow, shader effects) is written, with all its descendants, as one image. The image covers the output of the effect (the render bounds of the effect around the content) in the space of the parent of the visual. The renderer applies the offset, transform, clip, opacity, opacity mask and effect of the visual, so the canvas around the image carries only its name, `FixedPage.NavigateUri` and edge mode. Children of the visual are not written again.
- `Viewport3D` and `Viewport3DVisual` are written as an image of the scene, `MediaElement`, `VideoDrawing` and `DrawingContext.DrawVideo` as an image of the current frame, placed at the rectangle they are drawn in. Upstream WPF writes no video; this is an additive RPF behavior, as the brief of this work asked.
- The text of a font whose embedding rights forbid embedding, or allow only bitmaps (`RestrictedLicense` and the "bitmaps only" values), is written as an image of the text with a margin of one unit, as upstream does.
- A bitmap is limited to 3840 by 2160 pixels; a larger region is rasterized at a lower resolution.

When no rasterizer is registered nothing is rendered: a visual with an effect is written as its vector content without the effect, video and three-dimensional scenes are not written, and the text of a restricted font is written as outlines. WPF always rasterizes these with its own renderer (`Utility.RasterizeVisual` for a visual with an effect or a `Viewport3DVisual`, the rasterized glyphs for a font whose embedding action is image only), and RPF has no renderer of its own below the host's rasterizer. What is left is as designed: the vector content and the outlines are the exact shapes the content has, and a scene has no vector form, so it is left out and a test covers each case.

Not rasterized, because markup holds them or WPF writes them as vector content: opacity masks (written as `OpacityMask`), `VisualBrush` and `DrawingBrush` (written as visual brushes), `BitmapCacheBrush`, and `CacheMode` (ignored). `BitmapEffect` and `DrawingContext.PushEffect` do nothing in WPF 4 and later, and nothing here. The resolution follows the transforms above the content: the writer tracks the transform of the canvases it has opened (scale and rotation; the lengths of the axes of the matrix give the scale), so content scaled by two on the page is rasterized with twice the pixels and is as sharp as at 150 dots per inch on the page. The region is cut to the page (the bounding box of the page in the space of the content when a rotation is above it), content that is entirely outside the page writes no image, and the pixel limit above still applies. The content of a brush has a space of its own: the viewbox of the brush is stretched to its viewport and the brush transform places that in the shape the brush fills. The writer composes this mapping with the transforms above the shape, so image content inside a visual brush or drawing brush is rasterized at the resolution it has on the page. A brush that is shown once (`TileMode.None`) cuts the image to the part the page shows, through the inverse of the same mapping. A brush that repeats its tile (any other `TileMode`) is not cut, because each repeat shows the whole tile; its image keeps the full size of the content (limited as above).

## Bitmaps

- A `BitmapFrame` that was decoded from a file (`BitmapFrame.Create(Uri)`, `BitmapDecoder.Create(Uri, ...)`) whose container XPS holds (JPEG, PNG, TIFF, HD Photo) is written with the bytes of the file and the media type of the container. A frame of a decoder that has no readable file, and any other bitmap source, is encoded again: in the container of its decoder when that is JPEG, PNG or TIFF, otherwise as PNG. HD Photo cannot be encoded in RPF, so a frame that came from such a file and cannot be read again is written as PNG.
- Frames decoded from the same file share one image part for a document. Other bitmaps share a part when their size, pixel format, palette and pixels are equal; the hash is SHA-256, where WPF uses a CRC-32 of the pixels.
- WPF writes a part for each document; the relationship from each page that draws it is added once per page.
- WPF writes no color context part for an image: a profile embedded in the file stays in the data that is kept, and a profile of a bitmap that is encoded again is not written. Color contexts of colors are written as before.

## Fonts

Fonts are written as before: the used glyphs as an obfuscated subset when the rights allow it, the whole font when they forbid subsetting, restricted marking for preview and print rights, subsetting policies per page, document or sequence. A font that must not be embedded gives an image of the text (see above).

## Background work

`XpsSerializationManagerAsync` splits the work below the level of a page. Each of these is one item of work of the dispatcher at background priority: the opening of a page (its print ticket and size), the drawing of the page root, each child visual of the root, and the end of the page, which is also when `XpsSerializationProgressChanged` reports the page. `CancelAsync` takes effect at the next item, so a page that is open when it is canceled is left unfinished and `XpsSerializationCompleted` reports the cancellation. `Commit` of a batch waits for the queued work. WPF raises no progress event from the background manager for pieces; the events are the ones of `XpsSerializationManager`.

Verified on Linux. Not verified on Windows or macOS.
