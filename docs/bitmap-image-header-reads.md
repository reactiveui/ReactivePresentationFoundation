# BitmapImage header reads, DelayCreation and CachedBitmap.None

`BitmapImage` reports the size, resolution and pixel format of an image from its header, without decoding the pixels, when the cache option is `OnDemand` or `None`. The header probe (`ImageHeaderProbe`) reads PNG, JPEG, BMP, GIF, TIFF and single-entry icon headers. When a header is damaged, uses an unsupported variant or an unknown layout, the probe reports that and `EndInit` decodes the whole image, so a failure surfaces at the same place as before.

## What the probe reads

- GIF: the size of the first image descriptor (not the logical screen), the resolution from the pixel aspect ratio byte, and the format `Indexed8`. A graphics control extension with another layout than four payload bytes is decoded at `EndInit`.
- TIFF: the width and height of the first directory, the resolution from the rational values in inches or centimeters, and the format `Pbgra32` for four samples with associated alpha, otherwise `Bgra32`. The host decoder now decodes associated-alpha RGBA as `Pbgra32`, keeping the stored premultiplied samples.
- ICO: the size of the image of an icon with one entry (an embedded PNG, or a bitmap whose stored height is twice its height). For an icon with several entries the registered host is asked through the additive `IImageFrameHeaderDecoder` (the Skia host answers with the size of the frame it decodes first, using its frame order), so `EndInit` does not decode it; a host without that interface, or one that declines a layout, leaves the decode at `EndInit`.
- JPEG: the resolution from the JFIF segment, or from the first EXIF application segment, in the way the host decoder reads it (single precision, unit centimeters scaled by 2.54). A truncated JFIF segment or a damaged EXIF header is decoded at `EndInit`.

## DelayCreation

With `BitmapCreateOptions.DelayCreation` the source is read when the size, the resolution or the pixels are first asked for. A request for the size or the resolution only reads the header; the first pixel read decodes the image. HTTP sources, and the cache option `OnLoad`, realize the image at the first request as before.

## PreservePixelFormat

`PreservePixelFormat` now keeps the native format of the encoded image for every cache option (for example `Gray8` for a gray JPEG, `Bgr24` for a color JPEG, `Rgb48` for a 16-bit PNG) instead of the format of the host snapshot. Without it the closest rendering format is used.

## CachedBitmap with BitmapCacheOption.None

A `CachedBitmap` created with `BitmapCacheOption.None` from an unfrozen source shows the later changes of that source, as WPF does by sharing the source of the imaging component. The bitmap subscribes weakly to the source, marks itself stale when the source changes, and refreshes its snapshot on the next read from the thread of the source. A frozen source cannot change and is not followed. A clone follows the source; a frozen copy is a snapshot.

## JPEG quantization tables

`JpegBitmapEncoder` writes the quantization tables that the frame metadata holds at `/luminance/TableEntry` and `/chrominance/TableEntry` (a `byte[64]` in zigzag order, values 1 to 255, the layout the decoder reports). A table that is not set uses the table of the quality level. A table of another length or with a zero entry makes `Save` throw `ArgumentException`; this exception is an RPF choice and was not compared with WIC. The page "Native Image Format Metadata Queries" lists the blocks as query reader and writer blocks.

## Not implemented

- `WmpBitmapEncoder`: there is no JPEG XR encoder and no sourced specification for it.

Verified on Linux. Not verified on Windows or macOS.
