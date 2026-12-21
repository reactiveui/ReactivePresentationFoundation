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

BlurEffect and DropShadowEffect remain open. Native software captures were identical between biases at each radius. RPF uses separate quality and half-resolution kernels for radii at least 6. The diagonal zero-blur shadow also differs, so convolution alone does not explain all differences. Box kernels, other shapes, transforms and hardware rendering were not checked.

MTP coverage for SkiaEffectPaints from the capture run is 44/76 lines and 28/48 branches. CreateGaussian, CreateHalfResolution, CreateShadow and GetShadowOffset each have 100 percent reported line and branch coverage. Coverage does not establish parity. No production change was made, so benchmark comparisons are not applicable.
