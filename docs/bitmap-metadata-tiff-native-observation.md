# TIFF thumbnail metadata native observation

Observed on Windows x64 with genuine Microsoft.WindowsDesktop.App 11.0.0 PresentationCore, 2026-12-23. The implemented scope is thumbnail metadata addressing; this does not complete BitmapMetadata parity.

- On a fresh `BitmapMetadata("tiff")`, assigning an `ifd` metadata block at `/ifd/thumb` succeeds. The inserted block is immediately readable at `/ifd/{ushort=330}`, with format `ifd` and that numeric location. Reads through `/ifd/thumb` and its nested paths return null.
- Assigning a string at `/ifd/thumb/{ushort=270}` throws `NotSupportedException` both before and after inserting the block. Writing `/ifd/{ushort=330}/{ushort=270}` before inserting a block throws `ArgumentException`; after insertion it updates the block.
- Encoding a TIFF with that explicit block succeeds both with and without a frame thumbnail. Decoding exposes format `sub` and location `/ifd/{ushort=330}`. Native TIFF fixtures use field type 13 (IFD) for the pointer; RPF accepts this and conventional type 4 (LONG) pointers.
- With a 2 by 2 source and thumbnail, the native decoded frame thumbnail width is 2. Without a supplied thumbnail image it is null. This batch does not change pixel thumbnail decoding.
- Supplying an empty TIFF metadata object without first inserting a block made Save throw `ArgumentException`, inner WIC HRESULT 0x88982F40, in the original probe. Further isolation is needed before deriving an encoder rule; this case is unchanged.

RPF now stores explicit thumbnail blocks under numeric tag 330, exposes decoded blocks as `sub`, rejects named nested writes, and preserves the numeric block when re-encoding. Regression tests include a genuine WPF-produced TIFF without thumbnail pixels and RPF encoder round trips. JPEG APP1 thumbnail naming is unchanged.

Release metadata regression suite: Windows x64 and Fedora 45 x64, .NET 10 and .NET 11, each 179 passed, 0 failed, 0 skipped. The focused Imgmeta5 .NET 11 runs passed 24 tests on each platform. Mtpunittestmcp inspected the Windows focused Cobertura report: TiffIfdReader 84/130 lines, 74/145 branches. macOS and Native AOT were not verified. No API inventory count is removed for this bounded behavior fix.

## TIFF metadata round trip

Windows x64, Release, concurrent workstation GC. The [benchmark](../benchmarks/RPF.Tiff.Benchmarks/TiffMetadataBenchmarks.cs) builds a BGRA image and an explicit thumbnail directory, encodes the image and thumbnail, decodes the frame and queries tag 330. The setup registers the Skia host. Both versions use the same workload. The baseline precedes the TIFF changes and the new build includes query handling and directory storage changes.

After profiling, BenchmarkDotNet ran in process with six warmups and sixteen measurement iterations per case. Means and 99.9% confidence interval half-widths are in microseconds.

| Runtime | Side | Baseline | Changed |
| --- | ---: | ---: | ---: |
| .NET 10 | 2 | 31.89 ± 1.466 | 29.31 ± 0.917 |
| .NET 10 | 64 | 83.78 ± 4.041 | 77.15 ± 2.546 |
| .NET 11 | 2 | 28.15 ± 0.768 | 24.61 ± 0.098 |
| .NET 11 | 64 | 67.84 ± 0.449 | 66.68 ± 0.660 |

Changed means were lower in these runs. The 64-pixel intervals almost touch, and machine activity and fixed execution order limit generalization. The comparison cannot isolate the cost of a single edit.

Separate EventPipe sampled-thread-time and GC verbose traces used `--trace-metadata 2 60000`. Analysis required a RoundTrip ancestor and attributed events to the nearest TIFF imaging method. Counts below are inclusive/self CPU samples at about 10 ms per sample and sampled bytes over all iterations. Initialization outside RoundTrip is excluded.

| Build | CPU samples | TiffEntry arrays | Of which AddWithResize | Directory hash entries |
| --- | ---: | ---: | ---: | ---: |
| .NET 10 baseline | 100/30 | 153,394,728 | 109,689,480 | 48,396,904 |
| .NET 10 changed | 134/10 | 67,162,320 | 0 | 28,246,248 |
| .NET 11 baseline | 188/24 | 150,945,808 | 107,773,264 | 48,927,080 |
| .NET 11 changed | 143/18 | 65,883,032 | 0 | 28,355,280 |

StructuralEntries now reserves space for alpha and the thumbnail pointer. Prepare extends its caller-owned buffer. WriteDirectory sizes its set and ordered list from the input count. The latter buffers preserve first-entry precedence for duplicate tags before sorting. Sorting the input directly would risk changing which duplicate wins. Image and directory sizes vary, so assuming a fixed maximum would be unsafe. Encoded stream growth and metadata values still allocate, with 86,982,144 and 84,744,672 sampled byte-array bytes across TIFF methods on the two changed runtimes. Absence of sampled growth is limited to this input. CPU sample counts do not establish a bottleneck.
