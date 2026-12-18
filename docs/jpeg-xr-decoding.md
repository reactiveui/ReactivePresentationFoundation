# JPEG XR decoding

RPF decodes JPEG XR (HD Photo, Windows Media Photo) files with a managed C# port of the decoder of jxrlib, the reference codec of
ITU-T T.832 | ISO/IEC 29199-2 (BSD 2-Clause, Copyright Microsoft Corporation; see `third-party/jxrlib/LICENSE`). The port is in
`src/RPF.PresentationCore/Media/Imaging/JpegXr`. It needs no native library and no image host, so it gives the same pixels on every platform.

## Where it is used

- `BitmapDecoder.Create`, `BitmapFrame.Create` and the `WmpBitmapDecoder` constructors: a file with the JPEG XR signature (`II`, `0xBC`) gives a `WmpBitmapDecoder` with one frame.
- `BitmapImage` (stream, file and HTTP sources) decodes a JPEG XR file with the port whatever image host is registered.
- `BitmapSource.Decode(ReadOnlySpan<byte>)`, an RPF addition, decodes a JPEG XR file without a host.

`BitmapDecoder.Create` still needs a registered `IImageFrameDecoder`, as for every container, because the creation path reads
metadata and thumbnails through it; the JPEG XR pixels themselves never go to the host.

## What is decoded

- The container: the first image directory of the file, the pixel format GUID, the resolution (96 dpi when the file has none), and the image and planar alpha streams.
- The codestream: spatial and frequency mode, one or more tiles, soft and hard tile boundaries, overlap filtering of none, one or two stages, every quantizer mode, the DC, lowpass, highpass and flexbits bands, and 4:2:0, 4:2:2 and 4:4:4 chroma.
- Interleaved and planar alpha, and premultiplied formats.

The pixels are bit-exact with the jxrlib decoder (the `PKImageDecode` path that `JxrDecApp` uses) for every file of the
validation (see `validation/COHORTS.md`, `JpegXrReferenceDecodeV1`), lossless and lossy.

## Pixel formats

The container formats that WPF has are returned as they are: `BlackWhite`, `Gray8`, `Gray16`, `Gray32Float`, `Bgr24`, `Rgb24`,
`Bgr32`, `Bgra32`, `Pbgra32`, `Rgb48`, `Rgba64`, `Prgba64`, `Rgb128Float`, `Rgba128Float`, `Prgba128Float`, `Bgr555`, `Bgr565`,
`Bgr101010` and `Cmyk32`. The others are converted to the nearest WPF format:

| Container format | WPF format |
| --- | --- |
| 32bppRGB, 32bppRGBA, 32bppPRGBA | `Bgr32`, `Bgra32`, `Pbgra32` (red and blue swapped) |
| Fixed point and half float gray | `Gray32Float` |
| Fixed point, half float and 96bpp float RGB | `Rgb128Float` (fourth channel 0) |
| Fixed point and half float RGBA | `Rgba128Float` |
| 32bppRGBE | `Rgb128Float` (mantissa times 2 to the power of the exponent minus 136) |
| 64bppCMYK, 40bppCMYKAlpha, 80bppCMYKAlpha | `Cmyk32` (high byte of each ink; alpha dropped) |

Which of these conversions matches the formats that the Windows codec returns to WPF has not been compared on Windows.

## What is not done

- The N-channel and YUV container formats throw `NotSupportedException`; an unknown pixel format GUID and damaged data throw `FileFormatException`.
- The orientation tag is ignored, frame metadata (`BitmapFrame.Metadata`) and embedded color contexts are not read, and only the first image of a file is decoded.
- `WmpBitmapDecoder.Preview` is the decoded first frame; `Thumbnail` and `Palette` are `null`.
- There is no encoder: `WmpBitmapEncoder` is not implemented.

## Performance

`benchmarks/RPF.JpegXr.Benchmarks` measures decoding and copying the pixels into a caller buffer. A decode allocates the decoded
bitmap and per-image working state (row buffers of the planes, coding contexts); it does not allocate per pixel or per macroblock.

Verified on Linux. Not verified on Windows or macOS.
