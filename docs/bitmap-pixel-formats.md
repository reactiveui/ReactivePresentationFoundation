# Bitmap pixel formats and format conversion

Verified on Linux. Not verified on Windows or macOS.

This page describes how `BitmapSource`, `WriteableBitmap`, `CachedBitmap`, `FormatConvertedBitmap` and `ColorConvertedBitmap` store and convert the 25 pixel formats of `System.Windows.Media.PixelFormats`, and where the managed implementation differs from WPF, which delegates to WIC. Reference values in the tests come from the formulas on this page, not from WIC, except where a table says that a value was measured on Windows.

## Storage

Every format except `Default` is a first-class snapshot. `BitmapSource.Create` (array and pointer overloads), `CopyPixels` (all overloads), `WriteableBitmap` and `CachedBitmap` accept and return the bytes of

| Group | Formats |
| --- | --- |
| Indexed | `Indexed1`, `Indexed2`, `Indexed4`, `Indexed8` (a palette is required) |
| Packed gray | `BlackWhite`, `Gray2`, `Gray4` |
| Gray | `Gray8`, `Gray16`, `Gray32Float` |
| Packed colour | `Bgr555`, `Bgr565`, `Bgr101010` |
| 8-bit colour | `Bgr24`, `Rgb24`, `Bgr32`, `Bgra32`, `Pbgra32`, `Cmyk32` |
| 16-bit colour | `Rgb48`, `Rgba64`, `Prgba64` |
| Float colour | `Rgb128Float`, `Rgba128Float`, `Prgba128Float` |

Rows are `ceil(width * bitsPerPixel / 8)` bytes. `Create` and `CopyPixels` validate the stride and the buffer with the exceptions WPF throws: a negative size throws `OverflowException`; a zero size, a stride smaller than a row or a buffer smaller than `(height - 1) * stride + rowBytes` throws `ArgumentException` (`ArgumentOutOfRangeException` for `CopyPixels` arguments); an indexed format without a palette throws `InvalidOperationException`; `PixelFormats.Default` throws `ArgumentException`. Typed arrays follow WPF: `byte`, `short`, `ushort`, `int`, `uint`, `float` and `double`.

`WriteableBitmap` accepts every format. Its back buffer stride is `rowBytes` rounded up to a multiple of four. `WritePixels` copies bit runs for formats of fewer than eight bits per pixel and leaves the neighbouring pixels of the destination row unchanged, as `MILCopyPixelBuffer` does. The constructor checks the palette, then negative sizes (`OverflowException`), then zero sizes (`ArgumentException`).

Each snapshot also keeps a straight-alpha 8-bit BGRA view, which rendering, PNG export and the 8-bit conversion paths use. The view of the formats added in this batch is:

| Format | BGRA view |
| --- | --- |
| `Bgr555` | each 5-bit channel `v` becomes `(v << 3) \| (v >> 2)`; alpha 255 |
| `Bgr101010` | each 10-bit channel is widened to 16 bits with `(v << 6) \| (v >> 4)` and the high byte is kept; alpha 255 |
| `Cmyk32` | the naive formula `R = (255 - C) * (255 - K) / 255` (rounded to nearest) for each channel; alpha 255 |
| `Prgba64` | each channel is divided by alpha in 16 bits, rounded, and the high byte kept; alpha is the high byte of the 16-bit alpha |
| `Gray32Float`, `Rgb128Float`, `Rgba128Float` | linear values are clamped to 0..1, encoded with the sRGB transfer function and rounded to nearest; alpha is `round(a * 255)` |
| `Prgba128Float` | colour is divided by alpha in linear light first, then encoded as above |

`Rgb48` and `Rgba64` keep the high byte of each 16-bit sample, which was measured against WPF 10.0.13 on Windows for the earlier batch.

## Conversion

`FormatConvertedBitmap` converts from every source format to every destination format. WIC chooses its conversion path by format class. The managed implementation follows the classes:

* 8-bit class: indexed, packed gray, `Gray8`, `Bgr555`, `Bgr565`, `Bgr24`, `Rgb24`, `Bgr32`, `Bgra32`, `Pbgra32`, `Cmyk32`. The intermediate is straight 8-bit BGRA (the view above).
* Wide class: `Gray16`, `Rgb48`, `Rgba64`, `Prgba64`, `Bgr101010`. The intermediate is straight RGBA with 16-bit precision in sRGB encoding.
* Float class: `Gray32Float`, `Rgb128Float`, `Rgba128Float`, `Prgba128Float`. The intermediate is straight linear scRGB RGBA in 32-bit floats.

A conversion uses the intermediate of the wider class of its two ends. Sources and destinations of the 8-bit class go through straight BGRA, which is also the form every snapshot already holds. A wide or float source is read in its native samples (the float lane of the shared row codec holds every 8-bit and 16-bit sample exactly), so no precision is lost between two wide formats.

| Step | Rule |
| --- | --- |
| Integer to float | colour: sRGB decode `v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ^ 2.4`; alpha is linear and unchanged |
| Float to integer | colour: clamp to 0..1, sRGB encode `v <= 0.0031308 ? 12.92 v : 1.055 v ^ (1 / 2.4) - 0.055`; NaN becomes 0; round to nearest |
| Premultiplied | formats are un-premultiplied in their own domain (encoded for `Pbgra32` and `Prgba64`, linear for `Prgba128Float`) and premultiplied again in the destination's domain |
| Gray source | red, green and blue take the gray value, alpha is opaque |
| Colour to `Gray16`, `Gray32Float` | linear luminance `0.2126 R + 0.7152 G + 0.0722 B` of linear light; `Gray16` stores its sRGB encoding using the [measured WIC intervals](imaging-native-contracts.md) for BGRA32 input, `Gray32Float` the linear value. The same weights are behind the measured `Gray8` tables |
| Alpha to an opaque destination | alpha is dropped, no compositing |
| Colour to `Bgr555`, `Bgr565` | from straight 8-bit BGRA, retain the high five bits of each channel, or six for green in `Bgr565`. Discard alpha |
| Colour to `Bgr101010` | `round(v * 1023)` of the encoded value |
| `Cmyk32` to RGB | the naive formula; no colour context is applied by `FormatConvertedBitmap` |
| RGB to `Cmyk32` | `K = 1 - max(R, G, B)`, `C = 1 - R / max`, `M = 1 - G / max`, `Y = 1 - B / max`, all rounded to nearest; `max = 0` gives `C = M = Y = 0` and `K = 1` |

The existing routes, which reproduce measured WPF output, are kept: `Gray8` and the packed gray destinations use the measured luminance tables, `Gray16` to 8-bit uses the measured threshold table, and the `Gray16` to `Rgb48`/`Rgba64` projection keeps its measured deltas. The 8-bit to wide step replicates the byte (`v * 257`).

### Dithering and the alpha threshold

WPF initializes the WIC converter with `WICBitmapDitherTypeErrorDiffusion` (not `None`). The managed implementation applies serpentine error diffusion with weights 7/16, 3/16, 5/16 and 1/16 to the indexed and packed gray destinations, as measured in an earlier batch. The other destinations are not dithered. `AlphaThreshold` (percent) applies to the packed gray and indexed destinations: a pixel with an alpha below `round(threshold * 2.55)` takes the palette entry nearest to transparent black.

### Indexed destinations and palettes

A fixed palette (`BitmapPalettes.*` including the halftone and web palettes, with or without a transparent entry) maps each pixel to the nearest entry by error diffusion on 4-bit quantized colour, as measured earlier. A wide or float source reaches the palette through its 8-bit BGRA view.

When `DestinationPalette` is null for an indexed destination, WPF passes `WICBitmapPaletteTypeOptimal` (the median cut palette). The managed implementation builds the palette from the 8-bit BGRA pixels:

1. Count the distinct RGB colours. If they fit into the capacity (`2 ^ bits`, minus one entry when a transparent entry is reserved because `AlphaThreshold` is positive and the source has alpha or is indexed) they are the palette, in order of first appearance.
2. Otherwise start with one box holding all colours and repeat until there are as many boxes as palette entries: pick the box with the largest pixel population among boxes that hold at least two colours, sort it along the channel with the widest range (ties go to the lower index of red, green, blue), and split it after the colour at which the cumulative pixel count reaches half of the box.
3. Each box becomes its population-weighted mean colour, rounded to nearest.
4. The transparent entry, if reserved, is appended last.

`new BitmapPalette(bitmapSource, maxColorCount)` uses the same quantizer without the transparent entry. The palette is not byte-identical to WIC: WIC does not document its box choice, split point or ordering, so the entries, and the indices they produce, can differ.

## Cached bitmaps

`new CachedBitmap(source, createOptions, cacheOption)` follows WPF's `CreateCachedBitmap`:

* Without `BitmapCreateOptions.PreservePixelFormat`, a source whose format is not one of the 13 rendering formats (`Indexed1/2/4/8`, `BlackWhite`, `Gray2/4/8`, `Bgr555`, `Bgr565`, `Bgr32`, `Bgra32`, `Pbgra32`) is converted to the closest rendering format: `Pbgra32` for formats with alpha, otherwise `Bgr32` (this includes `Bgr24`, `Rgb24`, `Gray16`, `Rgb48`, `Cmyk32` and the float formats). With `PreservePixelFormat` the format is kept.
* The snapshot is taken during construction. `BitmapCacheOption.None` returns the source unchanged (no format or colour conversion), as WPF does, but it is not a live link to a mutable source.
* `BitmapCreateOptions.IgnoreColorProfile` skips the conversion through the colour context of a `BitmapFrame`; without it the frame is converted through its first context, unless the decoder already corrected it.
* `BitmapCreateOptions.IgnoreImageCache` has no effect because there is no image cache. WPF's observable behaviour without a cache hit is the same.
* `BitmapCreateOptions.DelayCreation` defers decoding for `BitmapImage` until the pixels, size or format are first needed; a `CachedBitmap` built from an initialized source has nothing to defer.

## BitmapImage options

`BitmapImage` crops, scales and rotates a decoded frame in WPF's order. `SourceRect` is cut first; `DecodePixelWidth` and `DecodePixelHeight` give the size of the cut before rotation (a side left at zero keeps the aspect ratio and truncates, `width = sourceWidth * decodeHeight / sourceHeight`); `Rotation` is applied last, so a 90 or 270 degree rotation swaps the scaled sides. Scaling is nearest neighbour; WPF uses the WIC scaler, so scaled pixels differ. The result is a 32-bit BGRA snapshot.

`CacheOption` decides when the source is read (see bitmap-decoder-options.md): `OnLoad` at `EndInit`, `OnDemand` and `Default` at the first pixel read for PNG, JPEG and BMP, and `None` for every request. `DelayCreation` defers the read and the decode until the pixels, the size or the format are first used, and applies the decode options then. A `BitmapImage` reports the closest rendering format of the native format of its container (`BitmapSource.GetClosestDUCEFormat`, `CachedBitmap`): `Gray2`, `Gray4`, `Gray8`, `BlackWhite`, `Indexed1/2/4/8` (with the palette of the file), `Bgr555` and `Bgr565` stay as they are; `Gray16`, `Rgb48`, `Bgr24` and CMYK become `Bgr32`; `Rgba64` becomes `Pbgra32`. The native format comes from the header, because the image host hands over BGRA pixels. `PreservePixelFormat` skips the conversion and keeps the format of the host pixels (`Bgra32`), which is not the native format of the file (open). `None` does not convert. `IgnoreColorProfile` skips the conversion through the embedded profile (see bitmap-decoder-options.md).  `IgnoreImageCache` has no effect on `CachedBitmap` because it has no image cache. `DownloadCompleted` and `DecodeFailed` for HTTP sources are raised on the dispatcher of the bitmap, as covered by the download tests.

## Colour-converted bitmaps

`ColorConvertedBitmap` converts sources and destinations of `Cmyk32`, `Prgba64`, `Gray32Float`, `Rgb128Float`, `Rgba128Float` and `Prgba128Float` through the managed ICC pipeline (see `icc-color-conversion.md`), in addition to the formats listed there. Integer samples enter the profile as they are. Float samples are encoded with the sRGB transfer function before the profile and decoded after it, because ICC profiles describe encoded values; alpha is never transformed. Premultiplied samples are un-premultiplied before and premultiplied after the profile (in linear light for `Prgba128Float`). `Cmyk32` carries four ink channels (0 means no ink, 255 full ink) with no alpha. Profile checks are unchanged: a profile whose colour space does not match the pixels throws `FileFormatException`, and packed gray sources throw `NotSupportedException`. `Bgr555`, `Bgr565` and `Bgr101010` destinations are supported (the documentation of `IWICColorTransform::Initialize` lists them): the conversion runs at 16-bit precision and each channel is then rounded to nearest. Packed gray and indexed destinations remain unsupported (`NotSupportedException`).

## Rules checked against sources

This table records what the rules of this page rest on. "Documented" means a Microsoft Learn page or the WPF source states it; "Wine" means that the open-source `windowscodecs` converter (`converter.c`, a reimplementation, not WIC) implements the same rule, which supports but does not confirm it; "Measured" means a value measured on WPF 10.0.13 on Windows in an earlier batch. Nothing in the first two groups is evidence of byte equality with WIC.

| Rule | Source | Status |
| --- | --- | --- |
| WPF initializes the converter with error diffusion, the given palette or null, the alpha threshold and the optimal palette type | WPF source `FormatConvertedBitmap.FinalizeCreation` | Documented |
| The optimal palette type is a median cut palette derived from the image | WIC `WICBitmapPaletteType` page | Documented (the algorithm itself is not) |
| The palette is computed from the opaque RGB value of each pixel and ignores alpha | `IWICPalette::InitializeFromBitmap` page | Documented, implemented |
| With a transparent entry, one fewer colour is computed and a fully transparent entry is added | `IWICPalette::InitializeFromBitmap` page | Documented, implemented; the position of the transparent entry (last here) is not documented |
| Error diffusion may be used with any palette; an ordered 4x4 dither is suggested for 8-bit to 5 or 6-bit conversion | `IWICFormatConverter::Initialize` page | Documented; whether WIC dithers `Bgr555` and `Bgr565` destinations under error diffusion is not stated, so they are not dithered here (open) |
| The destinations `Gray8`, `Gray16`, `Bgr555`, `Bgr565`, `Bgr24`, `Rgb24`, `Bgr32`, `Bgra32`, `Pbgra32`, `Bgr101010`, `Cmyk32`, `Rgba64`, `Prgba64` are valid for a colour transform | `IWICColorTransform::Initialize` page | Documented, implemented |
| `Gray8`, packed gray and `Gray16` to 8-bit projection; `Gray16` to `Rgb48`/`Rgba64` | WPF 10.0.13 on Windows x64 | Measured |
| `Gray16` and 16-bit sources reduce to 8 bits by keeping the high byte | Wine (`Gray16` and `Rgb48` to BGRA) and measured `Gray16` | Wine, measured |
| `Cmyk32` to BGRA is `(255 - c) * (255 - k) / 255` | Wine truncates the division; this implementation rounds to nearest | Unconfirmed: truncation or rounding in WIC is unknown (it may also apply a colour context) |
| `Bgr555` to BGRA expands 5 bits as `(v << 3) \| (v >> 2)` | Wine | Wine only |
| Rounding of colour to `Bgr555`, `Bgr565`, `Bgr101010`, `Cmyk32` destinations | none (Wine implements none of these destinations) | Unconfirmed |
| Rounding of colour to `Gray16` and of float, `Rgb48`, `Rgba64`, `Prgba64` destinations; premultiplication rounding of `Prgba64` | none (Wine truncates `c * a / 65536` for `Prgba64`, which is not adopted) | Unconfirmed |
| Median cut box choice, split point, ordering and rounding of the centroids | none | Unconfirmed |
| sRGB transfer function between integer and float formats | scRGB definition; WPF float formats are scRGB | Documented in principle, rounding unconfirmed |

Because none of the unconfirmed rules has a source on a machine without Windows, they were not changed in this batch; a Windows capture of `FormatConvertedBitmap` and `ColorConvertedBitmap` over a corpus of pixels for these destinations is what can confirm or replace them.

## Deviations from WPF

* The managed conversion tables for the added formats come from the formulas above, not from WIC; rounding at the last bit may differ from Windows for `Bgr555`, `Bgr565`, `Bgr101010`, `Cmyk32`, `Gray16` from colour, the float formats and `Prgba64`.
* The median cut palette differs from WIC's.
* `CachedBitmap` with `BitmapCacheOption.None` returns the source, but it is not a live link to a mutable source.
* The embedded colour profile is applied with the managed ICC pipeline, so pixels may differ from WIC in the last bit.
* No Windows comparison has been run for any of the above, so the corresponding entries of `missing-api-by-assembly.md` stay.

Verified on Linux. Not verified on Windows or macOS.
