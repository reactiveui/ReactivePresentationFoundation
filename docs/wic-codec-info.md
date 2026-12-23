# WIC decoder codec information

On 22 December 2026, a Windows x64 program pinned to .NET 11 Windows Desktop generated one-pixel BMP, GIF, JPEG, PNG, TIFF and WMP images. An ICO directory embedded the PNG image. WPF decoded each file and recorded all twelve public BitmapCodecInfo properties. RPF decoded the same files with its metadata fixture host. All 84 values matched.

[WPF 11 reads codec metadata through WIC](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapCodecInfo.cs). The RPF descriptors now snapshot installed Windows WIC metadata using the existing Native AOT COM function-table helpers. The codec's COM pointers are released on the calling thread before the managed snapshot escapes. Successful apartment initialization is balanced, including when a factory or codec cannot be created. This avoids retaining apartment-bound objects or invoking native code again during repeated property reads.

Portable decoder descriptors carry the observed built-in properties when WIC is unavailable, including the Microsoft author, JPEG extension ordering and the ICO MIME aliases. Encoder descriptors keep their previous values. Installed third-party codecs and operating-system-specific additions remain dependent on the actual Windows registry.

The seven full descriptor regressions include the encoded reference images in source. They run on every platform. The lifetime case accesses the descriptor after its decoder stream is disposed. Windows x64 and Fedora 45 x64 each passed all 64 selected Release net11.0 tests without skips. The selection includes decoder creation options, global properties, image load failures and JPEG XR containers. MTP reports 45 of 49 lines and 7 of 12 branches covered in NativeBitmapCodecInfo; unavailable WIC and large-string fallback paths were not exercised. WPF capture sources remain outside the repository. The catalog records this comparison as WicDecoderCodecInfoWpf11.

HTTP response caching is a separate open BitmapDecoder item. This batch changes no API type or member totals. macOS has not been run locally.

## Measurements

The paired BenchmarkDotNet run used Windows x64, Release, .NET 10.0.15 and .NET 11.0.0, the default GC settings, six warmups and eighteen measured iterations. Both builds used identical workloads. Baseline 936d8536 retains the original descriptor implementation. LoadCodecInfo includes loading and decoding the PNG before querying the descriptor. CachedCodecInfo reads the descriptor after construction. The PNG sides are 128 and 1,024 pixels. The profiler was off during timing.

Load times below are microseconds. Cached property times are nanoseconds. Error is half the 99.9 percent confidence interval.
| Operation | Side | .NET 10 baseline | Updated | .NET 11 baseline | Updated |
| --- | ---: | ---: | ---: | ---: | ---: |
| LoadCodecInfo | 128 | 43.889 ± 1.098 | 49.321 ± 1.279 | 39.410 ± 0.582 | 44.001 ± 0.228 |
| LoadCodecInfo | 1024 | 1993.983 ± 88.214 | 1797.307 ± 26.166 | 1725.843 ± 4.230 | 1737.169 ± 11.138 |
| CachedCodecInfo | 128 | 14.000 ± 0.570 | 4.084 ± 0.286 | 13.340 ± 0.203 | 4.046 ± 0.047 |
| CachedCodecInfo | 1024 | 14.220 ± 0.514 | 4.240 ± 0.049 | 13.290 ± 0.180 | 3.932 ± 0.097 |

Reading installed metadata adds work during construction. The 128-pixel load measurements increased by roughly five microseconds on both runtimes. Larger loads are dominated by decoding. Their comparison is inconclusive because concurrent development builds affected the earlier measurements, and the .NET 11 intervals overlap. Cached reads return copied values and avoid formatting the friendly name repeatedly. These numbers establish no improvement in overall image loading.

Separate EventPipe CPU and GcVerbose captures ran 8,000 repetitions of LoadCodecInfo plus CachedCodecInfo at side 128, including setup. Imaging/native inclusive and self sample counts were 276/4 baseline and 301/72 updated on .NET 10, and 249/2 versus 306/57 on .NET 11. These are sampled managed attribution counts, not normalized native CPU times, and identify no bottleneck.

In the updated .NET 10 allocation trace, NativeBitmapCodecInfo.ReadString accounted for approximately 2.34 MB of sampled strings, its constructor for 0.85 MB of Version objects, and Create for 0.75 MB of descriptor objects. The corresponding .NET 11 string sample was about 2.77 MB. The baseline .NET 10 friendly-name getter accounted for 1.39 MB of sampled strings. The baseline .NET 11 trace did not sample that call site, which does not prove zero allocations. Image decoding and harness allocations are separate from these attributed totals. The sampled amounts are approximate and cannot be converted into precise allocation counts per descriptor.

The retained strings, two Version values and descriptor hold the installed metadata after the COM interfaces are released. Retaining COM pointers would impose apartment lifetime constraints. A process-wide cache would retain stale registry metadata. Temporary property buffers use bounded stack space with a pooled fallback for larger strings. Raw traces and one-off comparison programs are outside the repository.
