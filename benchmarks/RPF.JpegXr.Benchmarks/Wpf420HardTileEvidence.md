# WPF 11 hard-tile 4:2:0 reconstruction

The native Windows Desktop 11.0.0 `hardtiles_ol2_420` fixture has 70 x 52
pixels, two-stage overlap, tile-column starts `[0,3]` and tile-row starts `[0,2]`
in macroblock units. The raw jxrlib reference path historically compares columns
with row starts and rows with column starts. WPF follows the actual tile axes.
The WPF 4:2:0 path now selects the actual axes and the four-tap reconstruction
described in [the soft-boundary evidence](Wpf420Evidence.md). Other chroma
layouts and the raw reference decoder retain their existing behavior.

Every byte matches the native WPF 11 captures, both preserved BGR24 SHA-256
`e0cf63cf1b5f091d123312b426e1d834311301de80b6595d4c889ebff28b6df5` and
default BGR32 SHA-256 `09f0ed6e975da9cd031f611c1f4302a807caccaa3d1d6c300059c4baafe88239`.
The retained tests assert both hashes. Original raw reference hashes also pass.
Windows Release net10.0 and net11.0 and Fedora 45 x64 net11.0 each passed all
54 `JpegXrDecoderTests`, with no failures or skips. Fedora ran the portable
Windows-built managed assembly. Mtpunittestmcp inspected the Windows Cobertura
output. macOS and Native AOT were not verified. This is evidence for the stored
fixture, not every possible tile layout or JPEG XR stream.

## Timing

BenchmarkDotNet 0.15.8, Windows 11 10.0.26300.9974, Intel Core Ultra 9 185H,
x64 RyuJIT, workstation GC, SDK 11.0.100. The workload decodes the actual fixture
with `BitmapSource.Decode` and copies its pixels. Input reading and caller buffer
allocation are setup. Baseline and changed runs were sequential, profiler-free,
in-process, 6 warmup and 15 measured iterations, one launch, on the same machine.
Errors are BenchmarkDotNet 99.9% confidence bounds.

| Runtime | Unchanged hard-tile output | WPF output | Result |
| --- | ---: | ---: | --- |
| .NET 10.0 | 103.3 ± 0.75 us | 139.0 ± 2.24 us | Higher latency |
| .NET 11.0 | 103.9 ± 0.69 us | 136.9 ± 2.69 us | Higher latency |

The unchanged JPEG XR baseline came from `RPF-host179`; its hard-tile behavior
is also the behavior retained by the preceding soft-boundary fix. The benchmark
binary itself verified decoded hashes before timing: baseline
`467f8da1141eefefc8a779636a7cdeceafecbf07386834f9b8de047196feb2f7`, changed
`e0cf63cf1b5f091d123312b426e1d834311301de80b6595d4c889ebff28b6df5` on each runtime.
The table records the final profiler-off repeat after trace analysis. The more
accurate filter and boundary handling cost additional time; the intervals
do not overlap. Only this 70 x 52 input was timed. No improvement or extrapolation
to larger inputs is claimed.

## Profiling and allocations

Separate EventPipe `dotnet-sampled-thread-time` and `gc-verbose` captures cover
20,000 real decodes plus one setup decode for each baseline/candidate/runtime.
The observed median per-thread sampling interval was approximately 2 ms.
`InterpolateWpfChannel` accounted for 217 self / 280 inclusive samples on net10
(approximately 434 / 560 ms), and 204 / 255 samples on net11 (approximately
408 / 510 ms), out of 1,695 and 1,634 total samples respectively. These sampled
thread-time estimates identify filtering as a cost; they are not benchmark timing.

GcVerbose attributes the new retained-line `System.Int32[]` allocations to
`JpegXrPixelWriter.WriteRow` and `InterpolateWpf` depending on JIT inlining:
8,414,928 + 519,440 sampled bytes on net10, and 5,609,952 + 415,032 on net11.
The baseline traces have no allocations at these call sites. Sampling does not
provide exact allocation totals. The two previous-line arrays contain 40 integers
each for this coded width of 80 (184 bytes each on x64), once per image, reused
across rows. The ownership and alternatives are described in the soft-boundary
evidence: the redundant jagged holder was removed, horizontal numerators reuse
existing output slots, and stack storage cannot retain data across row calls.
No benefit from adding pool-return ownership is established. No zero-allocation
claim is made.

Both baseline and changed traces also attribute existing byte/int output arrays
to `JpegXrDecoder.ToBitmapSource`, plane arrays to `JpegXrPlane..ctor`, and Huffman,
bitmap snapshot, event and Freezable state to their respective RPF construction
sites. The operation includes these allocations; setup only reads the encoded
file and creates the caller copy buffer. Startup/JIT events are not counted as
RPF operation allocations. No retained-heap or object-lifetime claim is made.

Raw benchmark reports, native captures and traces are outside the repository under
`%TEMP%/rpf-chroma181/hard-*` and `%TEMP%/rpf-jxr181-native`.
