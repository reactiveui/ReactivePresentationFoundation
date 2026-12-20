# TIFF codec benchmarks

`RPF.Tiff.Benchmarks` measures the managed TIFF codec: `TiffDecodeBenchmarks` decodes a file through
`SkiaImageDecoder.Decode` and copies the pixels into a buffer the benchmark owns, and `TiffEncodeBenchmarks` saves one
frame through `TiffBitmapEncoder` into a preallocated buffer.

## Inputs

The decode inputs are not in the repository. Write them with LibTIFF.NET (BitMiracle.LibTiff.NET 2.4.649) from a
throwaway program outside the repository, then set `RPF_TIFF_BENCH_DIR` to their folder:

| File | Content |
| --- | --- |
| `rgb8-lzw.tiff` | 1024 x 768 8-bit RGB, LZW, horizontal predictor, 8 rows per strip |
| `rgb8-deflate.tiff` | the same image, Adobe Deflate |
| `rgb8-lzw-tiled.tiff` | the same image, LZW, 64 x 64 tiles |
| `gray16-deflate.tiff` | 1024 x 768 16-bit gray, Adobe Deflate, horizontal predictor |
| `bilevel-g4.tiff`, `bilevel-g3.tiff` | a 1728 x 2200 fax page, T.6 and two-dimensional T.4 |
| `jpeg-ycbcr.tiff` | the RGB image as JPEG-in-TIFF, YCbCr 2 x 2, quality 90, 16 rows per strip |

The encode inputs are made in `GlobalSetup`: a 1024 x 768 opaque `Bgra32` gradient for `None`, `Lzw` and `Zip`, and a
1728 x 2200 `BlackWhite` page for `Ccitt4`.

## Running

```sh
dotnet build benchmarks/RPF.Tiff.Benchmarks/RPF.Tiff.Benchmarks.csproj -c Release
RPF_TIFF_BENCH_DIR=/path/to/inputs dotnet benchmarks/RPF.Tiff.Benchmarks/bin/Release/net11.0/RPF.Tiff.Benchmarks.dll --filter '*' --inProcess
```

`--trace <image> <count>` decodes one input `count` times without BenchmarkDotNet, for `dotnet-trace collect
--profile gc-verbose`.

## Results, 19 December 2026

Linux x64, in-process toolchain, 5 warm-up and 20 measured iterations, Release. The baseline is the unchanged
source (a3cbe0ea), which decodes only the two 8-bit strip inputs and ignores every compression option of the encoder.
Values are the mean with the half-width of the 99.9% confidence interval.

| Case | net10.0 baseline | net10.0 change | net11.0 baseline | net11.0 change |
| --- | ---: | ---: | ---: | ---: |
| Decode rgb8-lzw | 31.97 ± 0.31 ms | 19.72 ± 0.10 ms | 31.16 ± 0.16 ms | 19.93 ± 0.08 ms |
| Decode rgb8-deflate | 13.61 ± 0.16 ms | 11.97 ± 0.08 ms | 13.08 ± 0.18 ms | 11.80 ± 0.13 ms |
| Decode rgb8-lzw-tiled | not supported | 20.47 ± 0.14 ms | not supported | 21.18 ± 0.21 ms |
| Decode gray16-deflate | not supported | 8.29 ± 0.10 ms | not supported | 8.24 ± 0.09 ms |
| Decode bilevel-g4 | not supported | 3.76 ± 0.05 ms | not supported | 3.54 ± 0.02 ms |
| Decode bilevel-g3 | not supported | 2.69 ± 0.04 ms | not supported | 2.64 ± 0.02 ms |
| Decode jpeg-ycbcr | not supported | 10.19 ± 0.26 ms | not supported | 9.61 ± 0.12 ms |
| Encode None | 7.82 ± 0.39 ms | 8.54 ± 0.20 ms | 8.02 ± 0.41 ms | 8.49 ± 0.18 ms |
| Encode Lzw | 5.99 ± 0.15 ms (uncompressed) | 32.63 ± 0.30 ms | 5.84 ± 0.17 ms (uncompressed) | 31.65 ± 0.28 ms |
| Encode Zip | 6.85 ± 0.16 ms (uncompressed) | 34.05 ± 0.35 ms | 6.73 ± 0.10 ms (uncompressed) | 33.85 ± 0.25 ms |
| Encode Ccitt4 | failed | 11.53 ± 0.10 ms | failed | 10.21 ± 0.08 ms |

The LZW and Deflate decoders are faster on both runtimes; the intervals do not overlap. The baseline encoder wrote
uncompressed data for `Lzw` and `Zip`, so those rows compare different work. `None` writes the same uncompressed strip through the same `TiffWriter` code before and after the change, yet a second pass with 10 warm-up and 40 measured iterations, run twice for each build, measured the change slower on both runtimes: net10.0 6.64 ± 0.07 and 6.97 ± 0.09 ms against 6.78 ± 0.06 and 7.17 ± 0.11 ms, net11.0 6.73 ± 0.05 and 6.83 ± 0.10 ms against 7.33 ± 0.16 and 7.21 ± 0.13 ms. The intervals of each pair do not overlap, but two runs of one build differ by up to 5%, and the cause was not found: no CPU profile was taken, and the only new work on that path is one pixel-format comparison per frame. Treat it as an unexplained 2 to 8% slowdown to profile before this is committed.

## Allocations

`dotnet-trace collect --profile gc-verbose` of 300 decodes on net11.0 (sampled allocation ticks, attributed to the
nearest RPF frame):

| Input | Baseline per decode | Change per decode |
| --- | ---: | ---: |
| rgb8-lzw | 8.7 MB | 6.3 MB |
| rgb8-deflate | 9.3 MB | 6.4 MB |
| gray16-deflate | not supported | 3.2 MB |
| bilevel-g4 | not supported | 0.97 MB |
| jpeg-ycbcr | not supported | 6.4 MB |

The change removes the per-strip expansion arrays of the LZW and Deflate paths (`TiffLzwDecoder.Decode`,
`ExpandFrame`, `ExpandCompressed`); strips and tiles now expand into one pooled buffer. What remains per decode is the
output pixel array of `TiffFrameDecoder.DecodePixels` and the copy `BitmapSource.Create` makes of it (about half each),
plus, per Deflate segment, a `MemoryStream`, `ZLibStream`, `DeflateStream`, `Inflater` and its native handle (about
440 bytes a segment, 42 KB a decode for 96 strips), and, per JPEG segment, an `SKData`, `SKMemoryStream` and `SKCodec`
with SkiaSharp's handle-table entries, and a temporary buffer when the JPEG segment is taller than the strip. These are
not on a rendering or frame-processing path; removing the `BitmapSource.Create` copy needs a snapshot constructor that
takes ownership of the array.

## Limits

Timing ran while this task held the repository build lock, so other build jobs waited, but the host was not isolated. The traces
are sampled (one event per about 100 KB), so small allocations are not attributed exactly. Nothing was run on Windows or
macOS, and nothing was compared with WPF or WIC.

Verified on Linux. Not verified on Windows or macOS.
