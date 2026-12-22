# JPEG XR decode and encode benchmarks

`JpegXrDecodeBenchmarks.Decode` decodes a JPEG XR file through `BitmapSource.Decode(ReadOnlySpan<byte>)`, the managed port of
the jxrlib decoder (see [JPEG XR decoding](../../docs/jpeg-xr-decoding.md)), and copies the pixels into a buffer the benchmark
owns. No image host is involved. `Image` selects the input:

| Image | Size | Encoding |
|---|---|---|
| `small-lossless` | 64 x 48, 24bppBGR | quality 1 (lossless), overlap 1, 4:4:4 |
| `small-lossy` | 64 x 48, 24bppBGR | quality 30, overlap 1, 4:4:4 |
| `large-lossless` | 1024 x 768, 24bppBGR | quality 1 (lossless), overlap 1, 4:4:4 |
| `large-lossy` | 1024 x 768, 24bppBGR | quality 30, overlap 1, 4:4:4 |

The files are not in the repository. They hold the synthetic pattern of `tests/RPF.Media.Tests/Fixtures/JpegXr/PROVENANCE.txt`
(sine and cosine bands over a disc, seeded noise of amplitude 0.05), encoded with a small C program linked against jxrlib
(https://github.com/4creators/jxrlib) with frequency ordering, one tile and no alpha. Put the four files, named as above with the
extension `.jxr`, in a folder and set `RPF_JPEGXR_BENCH_DIR` to it. Build each target framework and run in process:

```bash
dotnet build benchmarks/RPF.JpegXr.Benchmarks/RPF.JpegXr.Benchmarks.csproj -c Release
RPF_JPEGXR_BENCH_DIR=<folder> dotnet benchmarks/RPF.JpegXr.Benchmarks/bin/Release/net11.0/RPF.JpegXr.Benchmarks.dll \
  --filter '*' --inProcess --warmupCount 5 --iterationCount 20
```

## Results

18 December 2026, Linux x64 (Ubuntu 24.04.5, Intel Xeon 2.10 GHz, 4 cores), SDK 11.0.101, BenchmarkDotNet 0.15.8, in process,
5 warmups and 20 iterations. Mean ± the 99.9% half interval (Error) and the standard deviation.

| Image | net10.0 (10.0.16) | StdDev | net11.0 (11.0.1) | StdDev |
|---|---:|---:|---:|---:|
| `small-lossless` | 218.1 ± 21.23 us | 24.45 us | 224.1 ± 17.55 us | 20.21 us |
| `small-lossy` | 157.0 ± 6.42 us | 7.13 us | 144.9 ± 11.81 us | 13.61 us |
| `large-lossless` | 58,577.6 ± 4,530.80 us | 5,217.67 us | 66,038.6 ± 1,993.23 us | 2,295.40 us |
| `large-lossy` | 43,674.9 ± 2,195.16 us | 2,527.95 us | 44,092.4 ± 3,024.21 us | 3,482.68 us |

There is no baseline: before the port RPF had no JPEG XR decoder, and the same call threw. The runtimes overlap for every case
except `large-lossless`, where net11.0 was slower in this run; that difference is not explained and was not repeated.
BenchmarkDotNet reported a multimodal distribution for net10.0.

## Profiles

A sampled CPU profile (EventPipe `dotnet-sampled-thread-time`, net11.0, all four images, samples under `Decode`) gave 25,036
samples under `JpegXrDecoder.ToBitmapSource`: `JpegXrCodestream.Decode` 22,424 inclusive and 8,665 self (the bit reading and
macroblock loop inlined into it), `JpegXrPlane.DecodePlaneCoefficients` 7,631 inclusive (the adaptive Huffman run and level
decoding of the highpass band), `JpegXrInverseTransform.TransformMacroblock` 2,066, `JpegXrPixelWriter.WriteRow` 2,074 inclusive,
and the bitmap creation after the decode (`BitmapSource.Create`, `RawBitmapConversion.ToBgraBasic`, `CachedBitmap` copy and
`Freezable.RaiseGraphChanged`) about 1,000.

`GcVerbose` traces on net10.0 and net11.0 (all four images, stacks under `Decode`) sampled these allocations per call site, in
order of weight: the pixel array of the decoded bitmap (`JpegXrDecoder.ToBitmapSource`), the two macroblock rows of each channel
of a plane (`int[]`, `JpegXrPlane` constructor; about 410 KB for a 1024 pixel wide 4:4:4 image), the BGRA copy that every
RPF bitmap snapshot keeps for rendering (`RawBitmapConversion.ToBgraBasic`), the `List<Freezable>` of `Freezable.RaiseGraphChanged`
when the bitmap is frozen, the copies made by `BitmapSource.Create` and `CachedBitmap.FromRawSnapshot`, the copy of the encoded
bytes in `BitmapSource.Decode`, and small per-image objects (coding contexts, quantizers, bit reader, tile tables). The sampled
weights are not exact bytes per call. Nothing was sampled per macroblock or per pixel: every allocation is per image, and its
size follows the image width (rows) or the image size (pixels). The pixel buffer and the bitmap are part of the result; the
plane rows, the double copy of the pixels and the copy of the encoded bytes could be pooled or avoided.

## Encode

`JpegXrEncodeBenchmarks.Encode` creates a `WmpBitmapEncoder` (with `Lossless` set from the parameter, other options at their WPF
defaults, so the lossy case uses `ImageQualityLevel` 0.9), adds `BitmapFrame.Create` of a frozen BGR24 source and saves to
`Stream.Null`. The source has a synthetic pattern, 64 x 48 (`small`) or 1024 x 768 (`large`). No input files are needed:

```bash
dotnet build benchmarks/RPF.JpegXr.Benchmarks/RPF.JpegXr.Benchmarks.csproj -c Release
dotnet benchmarks/RPF.JpegXr.Benchmarks/bin/Release/net11.0/RPF.JpegXr.Benchmarks.dll \
  --filter '*JpegXrEncodeBenchmarks*' --inProcess --warmupCount 5 --iterationCount 20
```

19 December 2026, the same machine and settings as the decode results. Mean ± the 99.9% half interval (Error) and the standard
deviation.

| Size | Lossless | net10.0 (10.0.16) | StdDev | net11.0 (11.0.1) | StdDev |
|---|---|---:|---:|---:|---:|
| `small` | `False` | 376.5 ± 2.28 us | 2.54 us | 371.7 ± 3.46 us | 3.98 us |
| `small` | `True` | 431.0 ± 6.36 us | 7.33 us | 423.5 ± 1.99 us | 2.21 us |
| `large` | `False` | 105,446.7 ± 3,431.56 us | 3,951.79 us | 105,213.8 ± 2,612.27 us | 3,008.29 us |
| `large` | `True` | 108,076.8 ± 3,086.95 us | 3,554.94 us | 105,031.6 ± 2,518.67 us | 2,799.50 us |

There is no baseline: before the port `WmpBitmapEncoder.Save` threw `NotSupportedException`. The error intervals of the two runtimes overlap
in every case.

`GcVerbose` traces on net10.0 and net11.0 (all four cases, 3 warmups and 8 iterations, stacks under `Encode`) attribute about 96%
of the sampled bytes to the bitmap snapshot of the new frame, built by `BitmapFrame.Create` and completed on the first pixel read
(inside `Save`, through `EncoderFrame.FromNative`) (`BitmapFrame.Create`,
`SourceBitmapFrame.EnsureImageCreated`, `BitmapSource.CopySnapshot`, `BitmapSource.EnsureDpiCreated`: several copies of the
source pixels; `Freezable.RaiseGraphChanged`: `List<Freezable>`), which is shared imaging code outside the encoder. The encoder's
own sampled allocations, in order of weight, are the converted copy of the frame pixels (`EncoderFrame.FromNative`), the container
file (`JpegXrEncoder.WriteContainer`), the growth of the pooled codestream buffers (`JpegXrBitWriter.Ensure`, rented from
`ArrayPool<byte>.Shared`), the macroblock rows of the planes (`int[]`, `JpegXrEncoderPlane` constructor) and the coding contexts
(`JpegXrAdaptiveHuffman`). Every one is per image; nothing was sampled per macroblock or per pixel. The pixel copy could be avoided
when the frame already has the stored format, and the codestream buffers could be sized from the image before encoding.

## Pixel copies of bitmap snapshots

`BitmapSnapshotBenchmarks` measures the pixel copies that every RPF bitmap snapshot made before 19 December 2026: `Create` is
`BitmapSource.Create` from a caller array, `FrameCreate` is `BitmapFrame.Create` of a frozen bitmap followed by a one-pixel
`CopyPixels` (which realizes the snapshot of the frame), and `Clone` is `BitmapSource.Clone` of a frozen bitmap. The source is a BGR24
synthetic pattern, 64 x 48 (`small`) or 1024 x 768 (`large`); no input files are needed.

The change shares the pixel arrays of a snapshot instead of copying them (`BitmapSource.CopySnapshot`: a snapshot only replaces its
arrays, it never writes into them), lets `EncoderFrame.FromNative` read the stored pixels of a frame that already has the format the
encoder stores, and lets the JPEG XR decoder hand its decoded pixels to the bitmap without the copy of `BitmapSource.Create`. The
baseline is 10cc1a4f with this benchmark file added; both trees were built in Release and run in the same session, one after the
other, while holding the shared build lock so that no other build ran:

```bash
RPF_JPEGXR_BENCH_DIR=<folder> dotnet benchmarks/RPF.JpegXr.Benchmarks/bin/Release/<tfm>/RPF.JpegXr.Benchmarks.dll \
  --filter '*BitmapSnapshotBenchmarks*' '*JpegXrDecodeBenchmarks*' '*JpegXrEncodeBenchmarks*' --inProcess --warmupCount 5 --iterationCount 20
```

19 December 2026, the same machine as above (Ubuntu 24.04.5, Intel Xeon 2.10 GHz, 4 cores), SDK 11.0.101, BenchmarkDotNet 0.15.8,
.NET 10.0.16 and 11.0.1. Mean ± the 99.9% half interval (Error).

| Case | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
|---|---:|---:|---:|---:|
| `Create` small | 12.34 ± 0.08 us | 9.62 ± 0.11 us | 12.06 ± 0.07 us | 9.62 ± 0.04 us |
| `Create` large | 4,480 ± 281 us | 3,179 ± 22 us | 3,879 ± 180 us | 3,202 ± 37 us |
| `FrameCreate` small | 7.85 ± 0.19 us | 1.65 ± 0.01 us | 7.32 ± 0.11 us | 1.66 ± 0.01 us |
| `FrameCreate` large | 3,813 ± 132 us | 1.66 ± 0.02 us | 3,731 ± 142 us | 1.65 ± 0.01 us |
| `Clone` small | 3.51 ± 0.06 us | 0.57 ± 0.00 us | 3.58 ± 0.08 us | 0.58 ± 0.00 us |
| `Clone` large | 1,464 ± 279 us | 0.57 ± 0.00 us | 1,475 ± 350 us | 0.58 ± 0.00 us |
| `Decode` small-lossless | 278.4 ± 2.9 us | 284.0 ± 2.0 us | 279.0 ± 1.7 us | 279.9 ± 1.6 us |
| `Decode` small-lossy | 184.1 ± 1.1 us | 179.3 ± 1.2 us | 180.2 ± 1.5 us | 179.6 ± 0.9 us |
| `Decode` large-lossless | 71,208 ± 514 us | 67,290 ± 189 us | 68,450 ± 341 us | 67,376 ± 360 us |
| `Decode` large-lossy | 50,844 ± 743 us | 48,566 ± 188 us | 48,919 ± 827 us | 48,318 ± 323 us |
| `Encode` small lossy | 375.4 ± 4.2 us | 341.9 ± 5.7 us | 373.7 ± 4.7 us | 335.9 ± 3.2 us |
| `Encode` small lossless | 426.5 ± 3.4 us | 397.2 ± 5.8 us | 422.3 ± 3.6 us | 393.2 ± 3.5 us |
| `Encode` large lossy | 102,702 ± 1,456 us | 87,805 ± 789 us | 97,427 ± 948 us | 86,915 ± 433 us |
| `Encode` large lossless | 105,635 ± 2,274 us | 89,145 ± 484 us | 102,975 ± 1,528 us | 88,918 ± 523 us |

The intervals do not overlap for every `Create`, `FrameCreate`, `Clone` and `Encode` case on both runtimes: `FrameCreate` and
`Clone` no longer depend on the image size, `Create` keeps one copy of the caller pixels and the BGRA conversion, and `Encode` is
7 to 16% faster. `Decode` large-lossless is faster on both runtimes and large-lossy and small-lossy on net10.0; the other `Decode`
cases on net11.0 overlap and are inconclusive. `Decode` small-lossless on net10.0 was 2% slower with intervals that do not overlap;
it was not repeated, and the same case on net11.0 overlaps.

`GcVerbose` traces (`dotnet-trace --profile gc-verbose`, the same filters with 3 warmups and 8 iterations, net10.0 and net11.0, stacks
under each benchmark method) before and after; the sampled bytes are weights of allocation ticks, not exact bytes per
call, and the number of calls differs between runs:

| Benchmark | Sampled `byte[]` share, net10.0 before | after | net11.0 before | after | Sites before that are gone |
|---|---:|---:|---:|---:|---|
| `FrameCreate` | 79% | 0% | 73% | 0% | `byte[]` copies in `BitmapFrame.Create` (`SourceBitmapFrame` constructor), `Object.MemberwiseClone` (`CopySnapshot`), `CachedBitmap.FromRawSnapshot` |
| `Clone` | 75% | 0% | 67% | 0% | `byte[]` copies in `Freezable.CloneSession` (`CopySnapshot`) |
| `Create` | 99% | 92% | 99% | 92% | `Object.MemberwiseClone` and `Array.Clone` (`CopySnapshot` in `CachedBitmap.FromRawSnapshot`) |
| `Decode` | 84% | 44% | 84% | 43% | `Object.MemberwiseClone` and the copy in `BitmapSource.Create` after `JpegXrDecoder.ToBitmapSource` |
| `Encode` | 88% | 26% | 88% | 27% | the snapshot copies of `BitmapFrame.Create`, `SourceBitmapFrame.EnsureImageCreated`, `BitmapSource.EnsureDpiCreated` and `CopySnapshot`, and the pixel copy of `EncoderFrame.FromNative` |

What remains per call: in `FrameCreate` and `Clone`, only the objects of the new bitmap (the `Freezable` dictionaries, the event handler
tables of `BitmapSource`, the lock of the frame); in `Create`, the copy of the caller pixels and the BGRA array
(`RawBitmapConversion.ToBgraBasic`), which every RPF snapshot keeps for rendering; in `Decode`, the decoded pixels (the result), the
BGRA array, the macroblock rows of the planes (`int[]`, `JpegXrPlane` constructor) and the copy of the encoded bytes in
`BitmapSource.Decode(ReadOnlySpan<byte>)`; in `Encode`, the container file (`JpegXrEncoder.WriteContainer`) and the objects of the new
frame. Two allocations outside imaging remain on these paths and are not changed here: the `List<Freezable>` of
`Freezable.RaiseGraphChanged` on every freeze, and the `Freezable` dictionaries of every new bitmap.

## Streams that cannot seek, deferred BGRA pixels and pooled decoder rows

`NonSeekableStreamBenchmarks.DecoderCreate` passes a lossless JPEG XR file of the synthetic pattern (64 x 48 `small` or 1024 x 768
`large`, written by `WmpBitmapEncoder` in the setup, so no input files are needed) to `BitmapDecoder.Create` through a stream that
cannot seek, runs the dispatcher until `IsDownloading` is false and reads the size of the first frame. `BitmapSnapshotBenchmarks`
gains `CreateAndCopyBgra`: `BitmapSource.Create` followed by a copy of the BGRA pixels, which is what a renderer reads.

The change:

- a stream that cannot seek gives a `LateBoundBitmapDecoder` that reads the stream on the thread pool, as WPF does, instead of
  reading it during `BitmapDecoder.Create`;
- a snapshot no longer converts its pixels to BGRA when it is made. `BitmapSource.BgraPixels` converts the stored pixels the first
  time they are read, and shares the stored array when it is already BGRA32;
- `BitmapSource.Decode(ReadOnlySpan<byte>)` decodes JPEG XR from the span (the decoder reads a pooled copy) instead of from a
  `ToArray` copy;
- the two macroblock rows of every `JpegXrPlane` are rented from `ArrayPool<int>.Shared` and returned when the codestream is decoded.

The baseline is 48278432 with these benchmark files added. Both trees were built in Release and run in the same session while
holding the shared build lock, with the command above and the filters `'*BitmapSnapshotBenchmarks*' '*JpegXrDecodeBenchmarks*'
'*NonSeekableStreamBenchmarks*'`. 19 December 2026, the same machine, SDK, BenchmarkDotNet and runtimes as above. Mean ± the 99.9%
half interval (Error).

| Case | net10.0 before | net10.0 after | net11.0 before | net11.0 after |
|---|---:|---:|---:|---:|
| `Create` small | 9.36 ± 0.06 us | 1.83 ± 0.09 us | 9.36 ± 0.07 us | 1.51 ± 0.05 us |
| `Create` large | 2,822 ± 59 us | 714 ± 82 us | 3,140 ± 204 us | 880 ± 37 us |
| `CreateAndCopyBgra` small | 10.08 ± 0.05 us | 10.10 ± 0.03 us | 9.34 ± 0.08 us | 9.65 ± 0.09 us |
| `CreateAndCopyBgra` large | 3,031 ± 51 us | 3,436 ± 97 us | 2,775 ± 72 us | 3,391 ± 33 us |
| `FrameCreate` small | 1.61 ± 0.01 us | 1.62 ± 0.01 us | 1.56 ± 0.03 us | 1.59 ± 0.02 us |
| `FrameCreate` large | 1.60 ± 0.01 us | 1.62 ± 0.01 us | 1.54 ± 0.03 us | 1.60 ± 0.01 us |
| `Clone` small | 0.53 ± 0.01 us | 0.54 ± 0.01 us | 0.51 ± 0.01 us | 0.52 ± 0.01 us |
| `Clone` large | 0.55 ± 0.01 us | 0.53 ± 0.01 us | 0.51 ± 0.01 us | 0.50 ± 0.01 us |
| `Decode` small-lossless | 271.9 ± 1.2 us | 260.3 ± 5.0 us | 278.5 ± 2.8 us | 258.3 ± 1.2 us |
| `Decode` small-lossy | 180.0 ± 2.5 us | 166.2 ± 0.7 us | 176.2 ± 1.5 us | 163.5 ± 0.7 us |
| `Decode` large-lossless | 67,749 ± 407 us | 64,552 ± 227 us | 65,446 ± 218 us | 63,151 ± 746 us |
| `Decode` large-lossy | 48,099 ± 149 us | 46,310 ± 235 us | 46,878 ± 131 us | 44,456 ± 261 us |
| `DecoderCreate` small | 339.7 ± 1.3 us | 410.9 ± 3.6 us | 340.5 ± 1.7 us | 406.3 ± 6.1 us |
| `DecoderCreate` large | 68,795 ± 485 us | 65,632 ± 228 us | 67,883 ± 325 us | 66,250 ± 197 us |

`Create` is 4 to 6 times faster on both runtimes because it no longer converts to BGRA. Every `Decode` case is 3 to 8% faster on
both runtimes, with intervals that do not overlap. `DecoderCreate` large is faster for the same reasons. `DecoderCreate` small is
about 70 us slower on both runtimes: the read now runs on the thread pool and the result comes back through two dispatcher
operations, which is the asynchronous behavior of WPF and not avoidable without reading the stream on the calling thread.
`FrameCreate` large on net11.0 is 4% slower with intervals that do not overlap; the other `FrameCreate` and `Clone` cases
overlap. That path reads the stored BGR24 pixels directly and did not change, so it is likely run-to-run variation; it was not repeated.

`CreateAndCopyBgra` pays the same BGRA conversion as before, only later. The first run above showed it slower after the change for
`large` on both runtimes and for `small` on net11.0, so it was repeated twice more for each tree and runtime, one after the other:

| Run | net10.0 small before | after | net10.0 large before | after | net11.0 small before | after | net11.0 large before | after |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 2 | 9.81 ± 0.05 us | 9.78 ± 0.03 us | 3,771 ± 109 us | 3,304 ± 37 us | 9.43 ± 0.03 us | 9.51 ± 0.03 us | 3,678 ± 101 us | 3,317 ± 28 us |
| 3 | 9.94 ± 0.05 us | 9.90 ± 0.03 us | 3,659 ± 71 us | 3,301 ± 38 us | 9.60 ± 0.05 us | 9.36 ± 0.02 us | 3,648 ± 74 us | 3,328 ± 61 us |

The direction changes between runs, by more than the intervals: the large case is bound by memory bandwidth and the garbage
collection of two large-object-heap arrays per call, and varies by about 20% between runs of the same build. `CreateAndCopyBgra` is
inconclusive: no change of the rendering path is shown in either direction.

The 2% slower `Decode` small-lossless on net10.0 reported in the previous section was checked by building 10cc1a4f (before the
orientation, metadata and frames work) and running `'*JpegXrDecodeBenchmarks*'` on net10.0 for 10cc1a4f, 48278432 and this change,
twice, one after the other:

| Image | 10cc1a4f run 1 | 48278432 run 1 | change run 1 | 10cc1a4f run 2 | 48278432 run 2 | change run 2 |
|---|---:|---:|---:|---:|---:|---:|
| `small-lossless` | 279.8 ± 2.1 us | 264.6 ± 2.1 us | 261.3 ± 0.9 us | 271.8 ± 2.2 us | 273.8 ± 1.7 us | 250.4 ± 1.0 us |
| `small-lossy` | 180.6 ± 0.9 us | 176.0 ± 1.7 us | 163.9 ± 1.0 us | 180.3 ± 0.8 us | 176.7 ± 0.9 us | 165.5 ± 0.4 us |
| `large-lossless` | 69,662 ± 470 us | 65,996 ± 147 us | 63,542 ± 186 us | 69,635 ± 331 us | 66,175 ± 190 us | 63,443 ± 294 us |
| `large-lossy` | 48,633 ± 151 us | 47,116 ± 324 us | 45,041 ± 136 us | 48,629 ± 216 us | 47,251 ± 168 us | 45,149 ± 203 us |

The slowdown does not reproduce: 48278432 was faster than 10cc1a4f in the first run and the two overlap in the second, and the same
10cc1a4f build moved by 8 us between the two runs, more than the 5.6 us difference reported. On that path 48278432 only added the parsing of a few
more tags of the container directory (the orientation among them) and an orientation check before the pixels are kept. It is
run-to-run variation, not a regression. This change is faster than both in every case and run.

`GcVerbose` traces (`dotnet-trace --profile gc-verbose`, the same filters with 3 warmups and 8 iterations, net10.0 and net11.0, stacks
under each benchmark method) before and after. Sampled bytes are weights of allocation ticks, not exact bytes per call, and the
number of calls differs between runs:

| Benchmark | Sampled weight, net10.0 before | after | net11.0 before | after | Sites before that are gone |
|---|---:|---:|---:|---:|---|
| `Create` | `ToBgraBasic` is 90% of the weight with an RPF frame | no `ToBgraBasic` | 92% | no `ToBgraBasic` | the BGRA array of `RawBitmapConversion.ToBgraBasic` |
| `Decode` | 8.66 GB | 2.55 GB | 8.65 GB | 2.60 GB | the `int[]` rows of the `JpegXrPlane` constructor (4.0 GB, now 0.2 GB), the BGRA array (`byte[]` under `ToBgraBasic` and `CreateRawSnapshot`, 1.7 GB) and the copy in `BitmapSource.Decode` (86 MB) |
| `DecoderCreate` | 5.48 GB | 3.30 GB | 5.47 GB | 3.21 GB | the plane rows and the BGRA array, as in `Decode`, and the stream copies of `OpenTypeFontSource.CopyBoundedBytes` and `BitmapDecoder.ReadEncodedBytes` |

The weight of the decoded pixels, one array per decode, is the same before and after in `Decode`, so its totals are comparable;
in `DecoderCreate` it is about 1.65 times higher after, so the reduction per decode is larger than the totals show. `Create` ran about
four times as many calls after the change and is compared by its sites. What remains per call: in `Create`, the copy of the
caller pixels (kept, as WPF copies them) and the objects of the new bitmap; in `CreateAndCopyBgra`, the same plus the BGRA array,
now allocated under `CopyBgraPixelsCore` on the first read; in `Decode`, the decoded pixels (the result), the coding contexts, the
prediction arrays of the planes, the bit readers and a 20 MB-weight row buffer of `BitmapSource.CopyPixels`; in `DecoderCreate`, the
bytes read from the stream (`BitmapStreamDownload.Read`: the growing `MemoryStream` and its `ToArray`, 1.3 to 1.4 GB on the thread
pool, less than the copies it replaces), one closure per completed read, and the dispatcher operations of the benchmark's own
dispatcher pumping (`Dispatcher.BeginLegacyDelegate`), which are harness costs.

EventPipe CPU sampling was not collected for this change: no slower case reproduced, so there was no bottleneck to attribute.

Verified on Linux. Not verified on Windows or macOS.

## Quarter-turn resolution, 22 December 2026

`JpegXrOrientationBenchmarks.Decode` opens a lossless BGR24 stream with 120 × 72 DPI and a
90-degree orientation through `WmpBitmapDecoder` and reads the first frame's horizontal DPI.
Setup encodes the source outside the measurement. The Windows x64 Release runs used the same
machine and default GC settings, in-process BenchmarkDotNet, six warmups and 18 measured
iterations. Errors are half-widths of the 99.9% confidence intervals in microseconds.

| Runtime | Source | Before (daf25c73) | WPF DPI change |
| --- | --- | ---: | ---: |
| .NET 10.0.15 | 64 × 32 | 199.0 ± 3.27 | 192.0 ± 3.42 |
| .NET 10.0.15 | 512 × 256 | 7540.3 ± 44.74 | 7342.2 ± 96.02 |
| .NET 11.0.0 | 64 × 32 | 171.0 ± 1.08 | 170.7 ± 1.42 |
| .NET 11.0.0 | 512 × 256 | 7233.5 ± 19.19 | 7112.0 ± 27.46 |

The .NET 11 small case overlaps and is inconclusive. The other measured times were lower.
These sequential runs cannot isolate a speed difference from machine drift. The reason for
the change is the WPF DPI result.

Separate EventPipe profiles ran the small operation 24,000 times per process. Sampled
thread stacks including `JpegXrDecoder` (self in parentheses) were 2280 (3) and 2458 (1)
before and after on .NET 10, and 2294 (2) and 2314 (2) on .NET 11. These counts include
blocked time and do not isolate CPU time for the DPI expression.

GC verbose allocation samples attributed to `JpegXrDecoder.ToBitmapSource` included
148.7 → 149.0 MB of byte arrays and 73.8 → 75.1 MB of integer arrays on .NET 10,
and 149.7 → 151.2 MB and 76.8 → 76.5 MB respectively on .NET 11.
The decoder creates an owned turned pixel buffer and uses integer decoding state.
These estimates exclude stacks outside the decoder, including the benchmark driver.
Sampling cannot establish an exact allocation delta or zero allocation. The DPI change
uses values already read from the container and leaves buffer ownership unchanged.

## WPF image quality, Windows x64, 22 December 2026

BenchmarkDotNet in-process Release, concurrent workstation GC, six warmups and 18 measured
iterations per case. The same workload ran at 571d4916 and with the quality change, without
profilers. Small is 64 × 48 and large is 1024 × 768. Each operation creates a frame and saves
it through the public encoder to Stream.Null. Values are microseconds with BenchmarkDotNet
99.9% confidence interval half-widths. Overlap is inconclusive.

| Runtime | Size | Layout | Mode | Baseline | Changed | Time |
| --- | --- | --- | --- | ---: | ---: | --- |
| net10.0 | large | Bgr24 | default | 57501.90 ± 433.072 | 50432.53 ± 223.834 | lower |
| net10.0 | large | Gray16 | default | 20868.44 ± 268.957 | 16468.72 ± 21.033 | lower |
| net10.0 | large | Rgb48 | default | 59157.37 ± 282.621 | 52113.39 ± 86.231 | lower |
| net10.0 | large | Bgr24 | lossless | 57467.50 ± 207.397 | 54424.91 ± 93.966 | lower |
| net10.0 | large | Gray16 | lossless | 20970.50 ± 121.019 | 19901.74 ± 66.928 | lower |
| net10.0 | large | Rgb48 | lossless | 60045.52 ± 362.531 | 56366.70 ± 112.488 | lower |
| net10.0 | small | Bgr24 | default | 220.75 ± 1.069 | 149.83 ± 0.920 | lower |
| net10.0 | small | Gray16 | default | 86.99 ± 0.326 | 86.42 ± 0.337 | inconclusive |
| net10.0 | small | Rgb48 | default | 342.57 ± 1.284 | 255.67 ± 0.471 | lower |
| net10.0 | small | Bgr24 | lossless | 250.51 ± 1.414 | 237.37 ± 2.650 | lower |
| net10.0 | small | Gray16 | lossless | 95.18 ± 0.834 | 99.63 ± 0.276 | higher |
| net10.0 | small | Rgb48 | lossless | 377.93 ± 3.879 | 377.28 ± 0.843 | inconclusive |
| net11.0 | large | Bgr24 | default | 53081.79 ± 110.822 | 47808.93 ± 146.995 | lower |
| net11.0 | large | Gray16 | default | 19684.33 ± 51.337 | 15719.58 ± 45.843 | lower |
| net11.0 | large | Rgb48 | default | 56211.93 ± 140.167 | 50980.73 ± 80.599 | lower |
| net11.0 | large | Bgr24 | lossless | 55064.27 ± 97.709 | 53674.04 ± 69.270 | lower |
| net11.0 | large | Gray16 | lossless | 20152.64 ± 70.612 | 19593.38 ± 37.073 | lower |
| net11.0 | large | Rgb48 | lossless | 57924.78 ± 55.657 | 56565.30 ± 89.824 | lower |
| net11.0 | small | Bgr24 | default | 208.40 ± 0.505 | 136.92 ± 0.508 | lower |
| net11.0 | small | Gray16 | default | 83.88 ± 0.302 | 57.54 ± 0.374 | lower |
| net11.0 | small | Rgb48 | default | 338.97 ± 2.618 | 249.82 ± 0.990 | lower |
| net11.0 | small | Bgr24 | lossless | 249.63 ± 0.667 | 239.62 ± 2.049 | lower |
| net11.0 | small | Gray16 | lossless | 93.93 ± 0.943 | 95.45 ± 0.352 | higher |
| net11.0 | small | Rgb48 | lossless | 375.57 ± 3.412 | 373.98 ± 1.194 | inconclusive |

The default settings change the output, including its compressed size. Lossless Gray16
at 64 × 48 took longer on both runtimes. The unchanged lossless mode also showed shifts
in other cases. These sequential runs cannot isolate the effect of run order or JIT layout.
The reason to retain the change is WPF pixel compatibility.

Separate EventPipe sampled thread time and GcVerbose runs exercised 10,000 default
64 × 48 Rgb48 saves per runtime. CPU counts are samples with a JPEG XR encoder or
WmpBitmapEncoder frame and samples with such a leaf, respectively. Allocation ticks
are sampled bytes at the nearest matching frame. Setup outside the encoder is excluded.

| Runtime | Version | CPU inclusive / self | WriteContainer byte[] | Plane constructor int[] | Coding context adaptive Huffman |
| --- | --- | ---: | ---: | ---: | ---: |
| .NET 10 | baseline | 1898 / 1401 | 137051928 | 39046456 | 31767888 |
| .NET 10 | changed | 1866 / 1406 | 103642488 | 31842392 | 24089352 |
| .NET 11 | baseline | 1793 / 1303 | 135428144 | 41666656 | 30608104 |
| .NET 11 | changed | 1519 / 1099 | 101648720 | 32850184 | 28230688 |

Save retains the existing per-image container and coding state. Adaptive selection uses
one extra integer per macroblock column in each of the two prediction rows, 32 bytes of
payload for this width. This keeps the neighboring selectors available for prediction
without separate arrays or rereading transformed pixels. The quality table initializes once.
Sampling cannot establish exact allocation rates or exclude small allocations.
