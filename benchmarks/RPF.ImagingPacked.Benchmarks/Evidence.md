# BGRA packed and Gray16 conversion measurements

Windows 11 x64, Intel Core Ultra 9 185H, .NET SDK 11.0.100. BenchmarkDotNet 0.15.8 runs the public `FormatConvertedBitmap` constructor followed by `CopyPixels`, with a reusable source and output buffer. Corpus channels cycle independently; alpha also varies. The matrix covers Bgr555, Bgr565 and Gray16 at widths 32 and 1024 (one row). Setup is outside the timed method; format lookup and production conversion remain inside it.

Both unchanged and changed Release binaries run on net10.0 and net11.0 on this host with the same workload, default workstation GC, five warmups and ten actual iterations. The in-process toolchain is necessary because this BenchmarkDotNet release does not recognize net11.0 in its runtime CLI. Error columns are half of the 99.9% confidence interval. Overlapping intervals are inconclusive. Some repository builds ran concurrently; these measurements have host contention and should not be interpreted as isolated microarchitectural limits. No profiler was active during timed measurements.

Native WPF 11 observations establish Bgr555 and Bgr565 truncation of low byte bits, rather than rounded normalized scaling. The 256-color corpus uses B=i, G=255-i, R=(73*i)%256. Both opaque alpha and alpha=(17*i)%256 produce identical packed bytes. Frozen output digests are regression checked in `ImagingPackedNativeTests`. The special path applies only to BGRA32 sources; other source formats retain their existing conversion behavior.

Raw benchmark outputs, trace files, the native observer and trace reader remain outside the repository under `C:/Temp/rpf-packed-*` and `C:/Temp/rpf-imaging194`. Results and trace findings follow after paired runs finish.

## Timing

Mean ± 99.9% interval half-width, microseconds.

| Runtime | Width | Format | Unchanged | Changed |
| --- | ---: | --- | ---: | ---: |
| net10 | 32 | Bgr555 | 8.103 ± 0.5437 | 8.819 ± 0.7147 |
| net10 | 32 | Bgr565 | 8.009 ± 0.4483 | 9.408 ± 1.7629 |
| net10 | 32 | Gray16 | 9.412 ± 0.3346 | 9.130 ± 1.8115 |
| net10 | 1024 | Bgr555 | 14.102 ± 0.3627 | 13.664 ± 5.0725 |
| net10 | 1024 | Bgr565 | 14.201 ± 0.3440 | 10.445 ± 0.5565 |
| net10 | 1024 | Gray16 | 58.431 ± 2.0862 | 20.369 ± 0.8405 |
| net11 | 32 | Bgr555 | 7.952 ± 0.2944 | 8.462 ± 0.7034 |
| net11 | 32 | Bgr565 | 7.668 ± 0.3684 | 9.751 ± 3.3097 |
| net11 | 32 | Gray16 | 9.077 ± 0.2759 | 9.281 ± 0.7762 |
| net11 | 1024 | Bgr555 | 14.065 ± 0.5155 | 8.800 ± 0.1654 |
| net11 | 1024 | Bgr565 | 13.965 ± 0.3779 | 9.422 ± 0.4617 |
| net11 | 1024 | Gray16 | 56.732 ± 1.6618 | 18.797 ± 1.0987 |

Intervals overlap for every 32-pixel case and for net10 Bgr555 at 1024 pixels, so those comparisons are inconclusive. Other 1024-pixel intervals are separated in these observations; contention limits causal performance claims.

## EventPipe CPU and allocation audit

Separate net11 trace runs execute 100,000 complete public operations at width 1024, independently for Bgr565 and Gray16. The collector uses `dotnet-sampled-thread-time,gc-verbose` (the .NET 10 collector names corresponding to sampled stacks and verbose allocation ticks). TraceEvent converts each trace and attributes allocation ticks to the nearest RPF frame. Allocation amounts are sampled estimates, not exact object totals. Cold setup and runtime/harness allocations are identified separately; no zero-allocation or retained-heap claim is made.

For Bgr565 the baseline contains 1,719 sampled stacks. Its packed writer delegate has 55 self / 93 inclusive samples; `PixelRowCodec.Convert` has 0 / 95, and `FormatConvertedBitmap.FinalizeSnapshot` has 7 / 760. The changed run has 936 sampled stacks: the specialized packed helper has 1 / 1, and FinalizeSnapshot has 4 / 330. These are sampled thread-time counts, not isolated elapsed CPU milliseconds; inlining and differing total durations limit direct percentages.

For Gray16 the baseline has 3,652 samples, including `WriteGray16` 438 self / 500 inclusive and FinalizeSnapshot 13 / 2,751. The changed run has 1,323 samples, including `GrayBitmapConversion.ToGray16` 4 / 56, `WideSample` 42 / 48 and FinalizeSnapshot 1 / 795.

The Bgr565 baseline samples 709,781,512 bytes of `Single[]` at PixelRowCodec.Convert (6,407 ticks), in addition to 2,946,674,464 bytes attributed to FinalizeSnapshot (26,600 ticks). Changed captures instead attribute 63,631,568 sampled bytes of `Byte[]` to the packed helper (597 ticks). The Gray16 baseline samples 440,888,024 bytes of `Single[]` at PixelRowCodec.Convert (3,978 ticks), 3,087,550,904 at FinalizeSnapshot (27,878 ticks) and 114,661,264 at GetDestinationPixels (1,035 ticks). The changed Gray16 helper samples 50,198,168 bytes of `Byte[]` (471 ticks). The changed paths bypass the float intermediate and allocate the owned converted pixel buffer. This direct byte path was selected over rounding normalized float lanes because native byte high-bit behavior is exact and the float scratch array is unnecessary.

The full public workload still allocates: the changed packed capture samples about 413 MB of Byte[] at ColorConvertedBitmap.GetStraightPixels, 246 MB at BitmapSource.CopyPixels, 165 MB at generic PixelRowCodec.Convert, 136 MB at FinalizeSnapshot, and snapshot/dependency-property/event storage. Gray16 has similar surrounding allocations. These are construction, source pixel copies, intermediate initialization snapshots, dependency-property state, and event wiring; they are not steady-state frame rendering. Returned conversion buffers and snapshot ownership cannot share the caller's source array without changing mutation behavior. Reusing a single converted instance would change this workload's public constructor contract; pooling returned buffers has no lifetime-return mechanism. Those broader allocations remain and were not optimized by this correction. Setup bitmap/context creation and benchmark result retention are outside the timed operation; trace samples from that setup are excluded from the call-site statements above. The traces contain sufficient repeated allocation ticks for these dominant sites; unsampled types and retained lifetimes remain unresolved.

## ColorConvertedBitmap system sRGB premultiplication

A separate `ColorConversionBenchmarks` workload creates a system standard ColorContext outside timing using `new ColorContext(PixelFormats.Bgra32)`. Each measured operation constructs ColorConvertedBitmap from the BGRA source to Pbgra32 using that same source/destination context, then copies the output. It covers widths 32 and 1024. The baseline is the saved assembly before the WIC premultiplied destination correction, with the identical runner copied into the saved binary folder. It is distinct from the earlier packed/Gray16 baseline. Five warmups, ten actual iterations, Release, same host/toolchain/GC settings apply.

| Runtime | Width | Before WIC correction (us) | After WIC correction (us) |
| --- | ---: | ---: | ---: |
| net10 | 32 | 13.37 ± 1.162 | 675.8 ± 7.58 |
| net10 | 1024 | 14.80 ± 0.405 | 678.8 ± 6.71 |
| net11 | 32 | 15.39 ± 1.945 | 657.9 ± 7.81 |
| net11 | 1024 | 17.19 ± 2.813 | 686.0 ± 26.98 |

These intervals are separated and show a material slowdown in this workload. Correct native output now incurs substantially more native transform work. This is a correctness/performance tradeoff requiring explicit review; it is not an optimization result. Host contention remains a limit, but does not explain away a roughly 40-50 times increase seen on both runtimes.

Separate net11 EventPipe runs perform 10,000 operations at width 1024 (`--trace-color`), with timing profilers off during all BDN comparisons. The baseline has 750 sampled stacks; WicColorTransform.TryConvert has 25 self / 47 inclusive samples. The changed trace has 3,986 sampled stacks, with TryConvert at 3,424 self / 3,446 inclusive. Native activity is collapsed to the managed WIC boundary by this sampler, so these counts identify that boundary as the observed bottleneck but cannot distinguish COM factory, profile initialization, native transform creation, and native pixel processing costs. A native profiler would be needed to attribute them further.

Verbose allocation ticks attribute baseline Byte[] estimates of 41,023,768 bytes (385 ticks) to TryConvert, 40,920,920 (384) to GetStraightPixels and 40,716,904 (382) to CopyPixels. Changed estimates are 32,718,216 (307) at TryConvert, 7,772,016 (73) at TryCopy, 40,818,000 (383) at CopyPixels, and 33,149,288 (311) at FinalizeSnapshot. Pixel snapshots, caller-visible conversion ownership, dependency properties and event wiring remain allocations in both versions. Native allocation totals and retention are outside this managed allocation trace. No zero-allocation, retained-heap or allocation reduction claim follows from these sampled site estimates. Source/context setup is outside the timed operation; creation samples represent a mixture of initial setup and internal production snapshots and are not counted as exact per-operation costs.

## Initialized COM control

`InitializedColorConversionBenchmarks` explicitly calls CoInitializeEx(MTA) in GlobalSetup before creating the source and color context, and balances that successful reference with CoUninitialize in GlobalCleanup. Neither call is measured. The measured constructor/copy operation is identical to the color workload above. This keeps an initialized apartment alive across all operations to test whether repeated apartment teardown explains the native cost. Production code is unchanged by this control.

The in-process BDN thread has MTA apartment mode: an initial attempt to force STA failed with RPC_E_CHANGED_MODE before any benchmark cases ran. That failed run is excluded entirely. Final control runs use successful explicit MTA initialization, with both unchanged and changed assemblies, on each runtime.

Reproduction: build this project in Release with `-p:TargetFramework=net10.0` or `net11.0` and `-p:RPFWithoutAppleTargets=true`. Run the resulting DLL with `--filter '*PackedConversionBenchmarks*' --inProcess --warmupCount 5 --iterationCount 10`, or filter `*ColorConversionBenchmarks*` / `*InitializedColorConversionBenchmarks*` as required. Keep baseline and changed dependency assemblies in separate folders. Trace modes are `--trace`, `--trace-gray` (100,000 operations each), and `--trace-color` (10,000). Capture with `dotnet-trace collect --profile dotnet-sampled-thread-time,gc-verbose --output <scratch-path> -- dotnet <runner.dll> <trace-mode>`; keep traces outside the repository. The broad color filter also matches the initialized variant; use an exact class selection when comparing those independently.

| Runtime | Width | Initialized baseline (us) | Initialized changed (us) |
| --- | ---: | ---: | ---: |
| net10 | 32 | 14.33 ± 0.540 | 689.2 ± 8.30 |
| net10 | 1024 | 16.97 ± 0.707 | 694.8 ± 11.00 |
| net11 | 32 | 15.59 ± 2.723 | 691.2 ± 13.89 |
| net11 | 1024 | 18.39 ± 2.394 | 692.4 ± 7.37 |

All initialized baseline/changed confidence intervals are separated. Keeping COM initialized does not remove the observed slowdown. The profiler boundary attribution above and this control support native WIC transform work as the remaining cost; they do not resolve individual native subcalls. No production optimization or suppression was introduced for this control. Raw successful control results are under `C:/Temp/rpf-color-initialized-*` (the successful net11 baseline uses the `-final` suffix); earlier failed STA attempts have no timing evidence.
