# JPEG XR decoding and encoding

RPF decodes and encodes JPEG XR (HD Photo, Windows Media Photo) files with a managed C# port of the decoder and the encoder of jxrlib, the reference codec of
ITU-T T.832 | ISO/IEC 29199-2 (BSD 2-Clause, Copyright Microsoft Corporation; see `third-party/jxrlib/LICENSE`). The port is in
`src/RPF.PresentationCore/Media/Imaging/JpegXr`. It needs no native library and no image host, so it gives the same pixels on every platform.

## Where it is used

- `BitmapDecoder.Create`, `BitmapFrame.Create` and the `WmpBitmapDecoder` constructors: a file with the JPEG XR signature (`II`, `0xBC`) gives a `WmpBitmapDecoder` with one frame for each image directory of the file.
- `BitmapImage` (stream, file and HTTP sources) decodes a JPEG XR file with the port whatever image host is registered.
- `BitmapSource.Decode(ReadOnlySpan<byte>)`, an RPF addition, decodes a JPEG XR file without a host.
- As in WPF, `BitmapDecoder.Create`, `BitmapFrame.Create` and `BitmapImage` read a stream that cannot seek (a closed stream included) off the dispatcher thread: they return a downloading `LateBoundBitmapDecoder`, its 1 x 1 placeholder frame or a 1 x 1 placeholder image, close the stream when it has been read, and raise `DownloadProgress` (100) and `DownloadCompleted` or `DownloadFailed` on the dispatcher. A JPEG XR file read this way is decoded with the port. The format-specific decoder constructors read such a stream before they return.

The JPEG XR pixels never go to the host. When the host registers no `IImageFrameDecoder` (or no image decoder at all),
`BitmapDecoder.Create` from a stream, a file, a relative path, a pack or FTP URI and the `WmpBitmapDecoder` constructors still decode
a JPEG XR file with the port; such a decoder has no host thumbnails. An HTTP or HTTPS download through `BitmapDecoder.Create` with no
image decoder registered chooses the decoder when the bytes arrive, so a JPEG XR download completes with the port and any other format
raises `DownloadFailed` with `NotSupportedException`. Other containers from the other sources still need a registered frame decoder
and throw as before (`InvalidOperationException` with no decoder, `NotSupportedException` with a decoder that cannot decode containers).

The format-specific decoder constructors (`WmpBitmapDecoder(Uri, ...)` and the others) read relative paths, FTP and HTTP or HTTPS
URIs synchronously, as WPF does in `SetupDecoderFromUriOrStream` (`ProcessHttpFiles`); an HTTP error status gives a `WebException`.
`BitmapDecoder.Create` takes a relative URI as a path relative to the current directory, as WPF opens `uri.OriginalString`.

## What is decoded

- The container: every image directory of the file (each is a frame; the chain ends at the first later directory whose entries or image header are invalid or unsupported), the pixel format GUID, the orientation, the resolution (96 dpi when the file has none), and the image and planar alpha streams.
- The orientation entry (`0xBC02`) of the container, as jxrlib applies it: bit 2 turns the image a quarter clockwise, then bit 0 flips it vertically and bit 1 horizontally. A turned image swaps width and height. WPF 11 reports the stored horizontal DPI on both axes for these quarter-turns. Without a quarter-turn both stored DPI values survive, including after flips. As in jxrlib ('Vista behaviour'), the orientation in the codestream header is ignored, and a file without the entry is not turned. The raw `DecodeNative` path keeps the stored orientation.
- The frame metadata: `BitmapFrame.Metadata` is a read-only `wmphoto` reader whose `/ifd` block is the image directory, read as a little-endian TIFF directory, with the EXIF and GPS directories and the XMP, IPTC and Photoshop packets as nested blocks, as the WIC metadata query pages list for JPEG-XR (`/ifd/{ushort=271}`, `/ifd/xmp`, `/ifd/exif`, `/ifd/gps`). `new BitmapMetadata("wmphoto")` is accepted.
- The embedded ICC profile (tag 34675) of a directory is the `ColorContexts` of its frame, and converts the pixels unless the options carry `IgnoreColorProfile`, as for TIFF.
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

## WPF 11 display comparison

On 22 December 2026, Windows Desktop 11.0.0 on Windows x64 loaded the 16 synthetic
`Fixtures/JpegXr` streams through `BitmapImage` with `OnLoad` and default creation options.
The oracle hashed `CopyPixels` with the minimum whole-byte stride. RPF on Windows x64
and Fedora 45 x64 matched width, height, format and DPI for all 15 files WPF opened.
Ten matched byte for byte. `JpegXrDecoderTests.BitmapImageMatchesWpf` retains those hashes.

The following WPF SHA-256 values differed on both RPF hosts. Tests for these five
check display metadata only. The raw jxrlib comparisons remain separate.

| Fixture | WPF display pixel SHA-256 |
| --- | --- |
| `fmt16` | `07644c44e2aaed085eec88c2a737c667fbb18f72ec9fe74626e999f6bee243b9` |
| `fmt17` | `fbc98b9fd30e6b749803e726627ff47a59449a7ecd5b1a923228815e125d71d5` |
| `fmt8` | `e43cbab186179f292142aa4bb811c874e9eafd632c60bed26f58f5ff8e9442b1` |
| `hardtiles_ol2_420` | `09f0ed6e975da9cd031f611c1f4302a807caccaa3d1d6c300059c4baafe88239` |
| `yuv420` | `de5adae7f8492153dfc78ff32ee017ec0deb12b502e4d428b1abdada80a3a539` |

With `PreservePixelFormat`, WPF returned the same raw bytes as the reference hashes
for `fmt8`, `fmt16` and `fmt17`. Their display conversions differ. WPF also reported
`Default` and 96 × 96 DPI for preserved RGBE. Both 4:2:0 files already differed before
display conversion. WPF threw `ArgumentException` on `fmt44` (32bpp RGB) in both modes.
RPF accepts that fixture. These observations do not establish file or HTTP parity.

## What is not done

- The N-channel and YUV container formats throw `NotSupportedException`; an unknown pixel format GUID and damaged data throw `FileFormatException`.
- The photo metadata policies (`System.Title`, `BitmapMetadata.CameraManufacturer` and the others) throw `NotSupportedException` on `wmphoto` metadata: the WIC policy pages list paths for JPEG and TIFF only, and what WIC answers for HD Photo has not been checked on Windows.
- The frame count of files with multiple image directories and the frame metadata block names still need Windows comparison. Images after the first are decoded when the frames are read, with the first one.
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
| `ImageQualityLevel` (otherwise) | WPF quality curves for the measured formats below, jxrlib tables for other formats, lossless at 1 |
| `HorizontalTileSlices`, `VerticalTileSlices` | uniform tile rows and columns (one tile when there are more tiles than macroblocks) |
| `FrequencyOrder` | frequency or spatial order |
| `InterleavedAlpha` | interleaved alpha plane, otherwise a planar alpha codestream |
| `AlphaQualityLevel` | alpha quantizer |
| `ImageDataDiscardLevel`, `AlphaDataDiscardLevel` | bands kept (4 drops the alpha channel) |
| `Rotation`, `FlipHorizontal`, `FlipVertical` | the orientation of the codestream and the container (0 none, 4 90°, 3 180°, 7 270°, flips toggle 2 and 1) |

Gray sources are encoded as gray, CMYK as CMYK and RGB with more than 8 bits per sample as 4:4:4. `CompressedDomainTranscode` and
`IgnoreOverlap` do not change the file. A frame in one of the 19 pixel formats listed above is stored in its own format; `Gray2`
and `Gray4` are stored as `Gray8`, and indexed formats as `Bgra32`.

The internal reference encoder files are byte-identical to the jxrlib encoder for every pixel format and option set of the validation (`validation/COHORTS.md`,
`JpegXrReferenceEncodeV1`). The public encoder selects its own image quality mapping. An `AlphaQualityLevel` of 0
is accepted as lossless alpha.

### WPF 11 orientation and encoding comparison

On Windows x64, Windows Desktop 11.0.0 and RPF each encoded 37 × 23 images at 120 × 72 DPI
using Gray8, Gray16, Bgr24, Bgra32 and Rgb48. For each format the three settings were
lossless, default, and lossless with Rotate90. Both public decoders opened all 30 streams
with `PreservePixelFormat` and `OnLoad`. For each stream the two decoders agreed on
dimensions, format and pixel bytes. All five unturned lossless outputs from each encoder
reproduced the input pixels. The two encoders produced different decoded pixels at default
quality in all five formats. The quality comparison below covers the subsequent fix.

Before the fix, the ten rotated streams reported 72 × 120 DPI in RPF and 120 × 120 in WPF.
A second WPF run at 145 × 82 DPI using Bgr24 and all eight orientation combinations
confirmed 145 × 145 for the four quarter-turns and 145 × 82 otherwise.
`JpegXrContainerTests` checks this behavior independently of the pixel orientation.

Not done in the encoder: frame metadata, color contexts and thumbnails are not written, and only one frame is saved (more frames throw
`NotSupportedException`, as for the other single-frame RPF encoders).

### WPF 11 image quality

Windows Desktop 11.0.0 decoded both the WPF and managed encodings on Windows x64.
The stored pixel format and decoded pixels agreed for all 220 pairs across BlackWhite,
Gray8, Gray16, Gray32Float, Bgr24, Rgb24, Bgr32, Bgra32, Rgb48, Rgba64 and Cmyk32.
Each format used 23 rows, default quality at widths 16, 37, 80 and 256, and 16 explicit
quality settings at width 37 (0, 10, 25, 40, 50, 60, 70, 75, 80, 85, 89, 90, 91, 95, 99
and 100 percent). Source byte i was (17 × i + 7 × floor(i / 31)) modulo 256.

The public encoder uses separate chroma lowpass indices and avoids chroma subsampling
for these quality profiles. At 16 bits per RGB component, full frequency-ordered images
with no interleaved alpha choose detail quantizers from the luminance of each 16 × 16
block. Prediction uses neighbors with the same lowpass selector. Ten additional 48 × 23
Rgb48 patterns matched, including dark and bright ramps, alternating extremes and noise.

The comparison covers decoded pixel values. Container bytes, unmeasured formats and
combinations of tiling, band discard, spatial order or interleaved alpha need separate checks.
Explicit codec options and the internal jxrlib reference mapping remain independent.

## Performance

`benchmarks/RPF.JpegXr.Benchmarks` measures decoding and copying the pixels into a caller buffer. A decode allocates the decoded
pixels, which the new bitmap keeps without a copy, and per-image working state (coding contexts, prediction arrays of the planes);
it does not allocate per pixel or per macroblock. The two macroblock rows of every plane are rented from the shared array pool and
returned at the end of the codestream, `BitmapSource.Decode(ReadOnlySpan<byte>)` decodes from the span through a pooled copy, and
the bitmap converts its pixels to BGRA only when they are first read for rendering or PNG encoding. Decoding is 3 to 8% faster than
before these changes on net10.0 and net11.0, and allocates about 30% of the sampled bytes it did.
An image with an orientation other than 0 decodes into a pooled buffer and is turned into the pixels the bitmap keeps, so it
allocates one pixel array as an image without one.

`JpegXrEncodeBenchmarks` measures `WmpBitmapEncoder.Save` of a new frame: about 0.34 ms (lossy) and 0.39 ms (lossless) for
64 x 48 BGR24 and about 87 to 89 ms for 1024 x 768 on Linux x64 on net10.0 and net11.0. An encode allocates per image (the
converted pixels, the pooled codestream buffers, the plane rows, the coding contexts and the file), not per pixel or per macroblock.
The encoder reads the stored pixels of a frozen frame that already has the stored format, and `BitmapFrame.Create` and `Clone`
share the immutable pixels of the source instead of copying them. See
`benchmarks/RPF.JpegXr.Benchmarks/README.md`.

Verified on Linux. Not verified on Windows or macOS.
