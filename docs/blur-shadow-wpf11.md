# Blur and shadow pixel comparison

On 21 December 2026, Windows x64 SDK 11.0.100 rendered matching scenes with genuine WPF RenderTargetBitmap and RPF SkiaVisualRenderer at 36cfe573. Each scene is a black 16 by 16 rectangle at (24,24) on transparent 64 by 64 premultiplied BGRA pixels, 96 DPI. The radii are 0, 2, 6 and 12. Both RenderingBias values are exercised. Shadow uses depth 5, direction 315 degrees and opacity 0.5. WPF RenderTargetBitmap exercises the software path. This does not validate a hardware GPU.

The RPF capture ran as one TUnit test in Release net11.0, passed with no skips and produced all 16 images. Assertions verify capture dimensions. A separate byte comparison measures alpha errors against native output. The TUnit capture passing does not mean pixel parity.

| Scene | Different alpha pixels | Largest absolute alpha difference | Total absolute alpha difference |
|---|---:|---:|---:|
| Blur 0 Performance | 0 | 0 | 0 |
| Blur 0 Quality | 0 | 0 | 0 |
| Blur 2 Performance | 244 | 92 | 6696 |
| Blur 2 Quality | 244 | 92 | 6696 |
| Blur 6 Performance | 688 | 20 | 4076 |
| Blur 6 Quality | 584 | 11 | 2248 |
| Blur 12 Performance | 1088 | 13 | 4272 |
| Blur 12 Quality | 992 | 8 | 2616 |
| Shadow 0 Performance | 120 | 69 | 2735 |
| Shadow 0 Quality | 120 | 69 | 2735 |
| Shadow 2 Performance | 128 | 49 | 2710 |
| Shadow 2 Quality | 128 | 49 | 2710 |
| Shadow 6 Performance | 383 | 17 | 2459 |
| Shadow 6 Quality | 379 | 16 | 2385 |
| Shadow 12 Performance | 912 | 9 | 2683 |
| Shadow 12 Quality | 844 | 9 | 2515 |

At that baseline BlurEffect and DropShadowEffect remained open. Native software captures were identical between biases at each radius. RPF uses separate quality and half-resolution kernels for radii at least 6. The diagonal zero-blur shadow also differs, so convolution alone does not explain all differences. Box kernels, other shapes, transforms and hardware rendering were not checked.

MTP coverage for SkiaEffectPaints from the capture run is 44/76 lines and 28/48 branches. CreateGaussian, CreateHalfResolution, CreateShadow and GetShadowOffset each have 100 percent reported line and branch coverage. Coverage does not establish parity. No production change was made, so benchmark comparisons are not applicable.

## Software rendering follow-up, 23 December 2026

The renderer now uses WPF's full resolution software kernel for both bias settings. The original sixteen captures match byte for byte, including the premultiplied color channels. Eight additional Windows Desktop 11 captures cover a sharp shadow, a quarter turn, a blurred parent with a shadowed child, a colored shadow over opaque and translucent content, a box blur, a fractional radius and a scaled fractional radius. SoftwareEffectPixelTests compares the SHA-256 digest of every 64 by 64 BGRA buffer with the original Windows output. The rotated shadow and the nested shadow tests now check 253 for maximum shadow coverage, as measured on WPF.

The implementation follows [WPF BlurEffect](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/BlurEffect.cpp) and [WPF DropShadowEffect](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/resources/DropShadowEffect.cpp). The Gaussian distributes residual mass over the finite kernel and rounds the vertical result before the horizontal pass. Box blur uses a moving sum with one final rounding step. Shadow displacement uses the smaller device scale and integer truncation. WPF converts linear color channels to bytes and combines source and shadow through a fixed point opacity calculation. The software rotation length follows [DirectXMath XMScalarSinCos](https://github.com/microsoft/DirectXMath/blob/main/Inc/DirectXMathMisc.inl). A retained RotateTransform and an explicit MatrixTransform produced different shadow extents at 90 degrees in WPF.

A separate weakly keyed image cache holds one output per affected visual. Subtree invalidation or a scale change forces a new render. A layer with live content is never reused. Including nested halos in render bounds preserves the geometric hit test. Very large or nonfinite layers outside the existing bounded raster grid retain the Skia filter fallback. Hardware WPF rendering and arbitrary transforms are outside this software comparison.

Windows x64 Release net11.0 passed 1,417 Skia tests with 38 environment or platform skips and no failures. The 48 focused cases passed without skips. The software kernel covered 135 of 136 lines and 57 of 58 branches. Fedora 45 x64 passed 126 selected rendering, cache and shader tests without skips.

### Profile and allocation evidence

Separate CPU and GC verbose traces covered 8,000 radius changes alternating 6 and 12 for each effect on a 64 DIP square, each change followed by one retained draw. For .NET 10, samples with a Skia renderer frame (inclusive/self) changed from 2,359/1,921 to 4,106/4,051. On .NET 11 the counts were 3,099/204 and 3,963/3,897. Native filter time and managed kernel time have different sampling visibility. These counts alone cannot establish throughput.

GC allocation ticks attributed to RPF Skia frames totaled approximately 16.97 to 7.44 MB on .NET 10 and 16.30 to 7.76 MB on .NET 11. The original half-resolution filter alone sampled 3.72 and 3.94 MB of SKImageFilter. The replacement rents the intermediate pixel storage and retains the output until invalidation. Rebuilding a layer still creates a bitmap, canvas and image wrapper per changed layer. For example, SKBitmap and SKCanvas at CreateSoftwareLayer sampled 0.85 and 0.95 MB on .NET 10, 0.96 and 0.85 MB on .NET 11. Bounds measurement also records drawing commands. Sharing a writable layer across draws would allow a later change to modify a previously returned immutable image. The unchanged path reuses the image and skips measurement. Two warmed-up 128-frame TUnit checks measured zero managed bytes on the calling thread for unchanged layers. The mixed traces include initialization and changed layers, so they cannot establish zero allocation for all rendering.

### Timing

SoftwareEffectBenchmarks used the same Release in-process BenchmarkDotNet workload and default GC on Windows x64, six warmups and 18 measurement iterations, with profilers disabled. The baseline used 936d8536 and identical benchmark source. Retained draws reuse a radius of 12. Changed draws alternate radii 6 and 12. Results are microseconds per render, mean ± half the 99.9% confidence interval.

| Effect, square edge and workload | .NET 10 baseline | .NET 10 updated | .NET 11 baseline | .NET 11 updated |
| --- | ---: | ---: | ---: | ---: |
| Blur 16 Retained | 47.33 ± 0.507 | 1.723 ± 0.5477 | 50.35 ± 1.368 | 1.263 ± 0.1601 |
| Blur 16 Changed | 68.43 ± 9.197 | 113.734 ± 7.0688 | 59.85 ± 1.513 | 122.628 ± 8.2253 |
| Shadow 16 Retained | 78.60 ± 1.214 | 1.325 ± 0.2485 | 79.00 ± 0.585 | 1.540 ± 0.2175 |
| Shadow 16 Changed | 86.72 ± 2.777 | 79.322 ± 15.7644 | 85.25 ± 1.512 | 57.651 ± 5.9220 |
| Blur 128 Retained | 224.50 ± 7.949 | 8.592 ± 0.5826 | 222.26 ± 2.382 | 7.433 ± 0.7045 |
| Blur 128 Changed | 242.08 ± 19.197 | 1,947.187 ± 123.5634 | 226.39 ± 11.799 | 1,665.899 ± 114.3128 |
| Shadow 128 Retained | 461.26 ± 30.995 | 10.077 ± 1.4155 | 430.03 ± 43.266 | 7.976 ± 1.1975 |
| Shadow 128 Changed | 437.70 ± 9.987 | 652.177 ± 101.6328 | 438.31 ± 40.385 | 542.483 ± 46.2779 |

The retained path was faster for both effects at both sizes. Changing the radius forces a new full-resolution layer. Changing a 128-pixel blur cost about 1.7–1.9 ms compared with 0.23–0.24 ms for the original approximate filter. The original lower-resolution kernel failed the WPF comparisons. The changed 16-pixel shadow on .NET 10 has overlapping intervals and is inconclusive. Concurrent work on this machine limits interpretation of small differences. These results do not establish overall frame rates or GPU performance.
