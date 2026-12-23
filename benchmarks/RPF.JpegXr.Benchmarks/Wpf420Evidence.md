# WPF 11 soft-boundary 4:2:0 reconstruction

On Windows x64, the genuine Windows Desktop 11.0.0 decoder's 70 x 52 `yuv420`
fixture matches the managed WPF output byte for byte: preserved RGB24 SHA-256
`1c8e878388defe6b817a2a6c4dd4006082791d6fa3a8876ae345a7d0f3aeec0a` and
default BGR32 SHA-256 `de5adae7f8492153dfc78ff32ee017ec0deb12b502e4d428b1abdada80a3a539`.
The native comparison inspected every byte. The retained TUnit tests assert both hashes.
Windows Release net10.0 and net11.0 and Fedora 45 x64 net11.0 each passed all 52
`JpegXrDecoderTests`, without failures or skips. The Fedora run used the portable
Windows-built managed test assembly. macOS and Native AOT were not verified.

The WPF path uses midpoint weights `[-1,9,9,-1]/16`. Horizontal midpoints round by
8 before shifting by 4; vertical midpoints truncate. Samples between four source
pixels retain both filter numerators and round by 128 before shifting by 8.
Unrounded horizontal values reuse the output buffer until vertical reconstruction
finishes. Two owned previous-line arrays preserve the preceding macroblock row.
The raw `DecodeNative` reference-codec path remains unchanged. This initial
soft-boundary result did not cover hard-tile reconstruction. The subsequent
[hard-tile evidence](Wpf420HardTileEvidence.md) records the separate tile-axis fix
and exact native comparisons for `hardtiles_ol2_420`.

## Timing

BenchmarkDotNet 0.15.8 on Windows 11 10.0.26300.9974, Intel Core Ultra 9 185H,
x64 RyuJIT, workstation GC, .NET SDK 11.0.100. The workload is the real
`BitmapSource.Decode` followed by `CopyPixels`, with the fixture read during setup.
The unchanged baseline and candidate ran sequentially on the same machine with
profilers off, in-process, 6 warmup and 15 measured iterations, one launch.
The baseline was built from the unchanged JPEG XR implementation in the sibling
`RPF-host179` checkout. Results are mean ± BenchmarkDotNet error (99.9% confidence).

| Runtime | Bilinear baseline | WPF four-tap candidate | Result |
| --- | ---: | ---: | --- |
| .NET 10.0 | 102.4 ± 12.52 us | 151.5 ± 4.94 us | Higher latency |
| .NET 11.0 | 111.4 ± 2.33 us | 139.4 ± 0.70 us | Higher latency |

This is a correctness tradeoff, not a performance improvement. The intervals do
not overlap. Only this 70 x 52 input was measured; larger images and other chroma
layouts have no performance result here. Earlier concurrent-build measurements
were discarded. The final implementation caches horizontal numerators after CPU
sampling identified repeated reconstruction work in the initial implementation.

## Profiling and allocation audit

Separate EventPipe `dotnet-sampled-thread-time` and `gc-verbose` traces covered
20,000 real decodes plus the single setup decode, for baseline and final candidate
on each runtime. At the observed median sampling interval of approximately 2 ms,
the final `InterpolateWpfChannel` accounted for 247 self / 300 inclusive samples
on net10 (approximately 494 / 600 ms), and 264 / 325 on net11 (approximately
528 / 650 ms). There were 1,712 and 1,666 total samples respectively. These are
sampled thread-time estimates, not benchmark elapsed times. The initial candidate
repeated horizontal filtering at every vertical midpoint; the final version
computes each horizontal numerator once and retains it in existing output slots.

GcVerbose traces attribute the new retained-line `System.Int32[]` allocations to
the nearest non-inlined RPF call site, `JpegXrPixelWriter.WriteRow`: 8,957,088
sampled bytes on net10 and 6,590,464 on net11. The corresponding baseline traces
have no allocation at this call site. These are sampled estimates, not exact byte
counts. For this coded width of 80, the two arrays each contain 40 integers
(184 bytes each on this x64 runtime), allocated once per decoded image and reused
across its macroblock rows. A jagged holder was removed. Horizontal caching adds
no arrays. Stack storage cannot survive successive row calls; the existing output
slots are overwritten and cannot retain the previous raw chroma line. Pooling
would require adding return ownership to the writer's lifetime; no measured
pooling benefit is established here. This change does not claim zero allocations.

Both baseline and candidate traces also sample existing output `Byte[]`/`Int32[]`
allocations under `JpegXrDecoder.ToBitmapSource`, decoder-plane arrays and Huffman
state, and bitmap snapshot, event-handler and Freezable dictionaries. These
belong to decoding and bitmap construction, not just the benchmark's setup. Input
file reading and the caller-owned copy buffer occur in setup. Startup/JIT events
remain in the traces but were excluded from RPF allocation attribution. Heap
retention was not investigated; no dotMemory retention claim is made.

Raw benchmark reports, native captures, traces and the temporary analysis harness
are outside the repository under `%TEMP%/rpf-chroma181` and
`%TEMP%/rpf-jxr181-native`.
