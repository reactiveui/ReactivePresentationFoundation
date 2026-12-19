# JPEG XR decoding and encoding

RPF decodes and encodes JPEG XR (HD Photo, Windows Media Photo) files with a managed C# port of the decoder and the encoder of jxrlib, the reference codec of
ITU-T T.832 | ISO/IEC 29199-2 (BSD 2-Clause, Copyright Microsoft Corporation; see `third-party/jxrlib/LICENSE`). The port is in
`src/RPF.PresentationCore/Media/Imaging/JpegXr`. It needs no native library and no image host, so it gives the same pixels on every platform.

## Where it is used

- `BitmapDecoder.Create`, `BitmapFrame.Create` and the `WmpBitmapDecoder` constructors: a file with the JPEG XR signature (`II`, `0xBC`) gives a `WmpBitmapDecoder` with one frame.
- `BitmapImage` (stream, file and HTTP sources) decodes a JPEG XR file with the port whatever image host is registered.
- `BitmapSource.Decode(ReadOnlySpan<byte>)`, an RPF addition, decodes a JPEG XR file without a host.

The JPEG XR pixels never go to the host. When the host registers no `IImageFrameDecoder` (or no image decoder at all),
`BitmapDecoder.Create` from a stream, a file or a pack URI and the `WmpBitmapDecoder` constructors still decode a JPEG XR file with
the port; such a decoder has no host thumbnails. Other containers, and HTTP sources of any format, still need a registered frame
decoder and throw as before (`InvalidOperationException` with no decoder, `NotSupportedException` with a decoder that cannot decode
containers).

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
- See the encoder section for what `WmpBitmapEncoder` does not do.

## Encoding

`WmpBitmapEncoder.Save` encodes with a port of the jxrlib encoder (`JpegXrEncoder` and the `JpegXrEncoderPlane` family). It writes the
same container as the jxrlib glue code: the pixel format GUID, the orientation, the size, the resolution, the image offset and byte
count and, with planar alpha, the alpha offset and byte count (jxrlib writes the alpha byte count plus the alpha offset there; the
port writes the byte count). The codestream has the soft-tile subversion, uniform quantization with independent channels and no
windowing or flexbits trimming, as jxrlib writes it.

The options map to jxrlib parameters as the jxrlib encoder application maps its own:

| Option | Codestream parameter |
| --- | --- |
| `Lossless` | quantizer 1 (lossless), 4:4:4, overlap 1 (or `OverlapLevel` with `UseCodecOptions`), alpha quantizer 1 |
| `UseCodecOptions` | quantizer `QualityLevel`, chroma from `SubsamplingLevel` (0 gray, 1 4:2:0, 2 4:2:2, 3 4:4:4), overlap `OverlapLevel` |
| `ImageQualityLevel` (otherwise) | the per-channel quantizers of the jxrlib quality tables; below 0.5, 4:2:0 and overlap 2 (overlap 1 under 32 pixels wide); 1 is lossless |
| `HorizontalTileSlices`, `VerticalTileSlices` | uniform tile rows and columns (one tile when there are more tiles than macroblocks) |
| `FrequencyOrder` | frequency or spatial order |
| `InterleavedAlpha` | interleaved alpha plane, otherwise a planar alpha codestream |
| `AlphaQualityLevel` | alpha quantizer |
| `ImageDataDiscardLevel`, `AlphaDataDiscardLevel` | bands kept (4 drops the alpha channel) |
| `Rotation`, `FlipHorizontal`, `FlipVertical` | the orientation of the codestream and the container (0 none, 4 90°, 3 180°, 7 270°, flips toggle 2 and 1) |

Gray sources are encoded as gray, CMYK as CMYK and RGB with more than 8 bits per sample as 4:4:4. `CompressedDomainTranscode` and
`IgnoreOverlap` do not change the file. A frame in one of the 19 pixel formats listed above is stored in its own format; `Gray2`
and `Gray4` are stored as `Gray8`, and indexed formats as `Bgra32`.

The files are byte-identical to the jxrlib encoder for every pixel format and option set of the validation (`validation/COHORTS.md`,
`JpegXrReferenceEncodeV1`). Not compared with the Windows codec: how WIC maps the options (in particular `ImageQualityLevel`,
the rotation and the formats WPF converts) is taken from the jxrlib encoder application, not from Windows, and `AlphaQualityLevel` 0
is accepted as lossless alpha.

Not done in the encoder: frame metadata, color contexts and thumbnails are not written, and only one frame is saved (more frames throw
`NotSupportedException`, as for the other single-frame RPF encoders).

## Performance

`benchmarks/RPF.JpegXr.Benchmarks` measures decoding and copying the pixels into a caller buffer. A decode allocates the decoded
bitmap and per-image working state (row buffers of the planes, coding contexts); it does not allocate per pixel or per macroblock.

`JpegXrEncodeBenchmarks` measures `WmpBitmapEncoder.Save` of a new frame: about 0.37 ms (lossy) and 0.43 ms (lossless) for
64 x 48 BGR24 and about 105 ms for 1024 x 768 on Linux x64, with no difference between net10.0 and net11.0 beyond the error. An
encode allocates per image (the converted pixels, the pooled codestream buffers, the plane rows, the coding contexts and the file),
not per pixel or per macroblock; most allocations in that benchmark come from the snapshot of the new `BitmapFrame`. See
`benchmarks/RPF.JpegXr.Benchmarks/README.md`.

Verified on Linux. Not verified on Windows or macOS.
