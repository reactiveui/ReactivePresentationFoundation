# Managed ICC colour conversion in Native AOT

This TUnit fixture publishes a Linux Native AOT executable and runs the ICC tests of `tests/RPF.Media.Tests`: profile reading (matrix and TRC profiles, parametric curves, lookup table stages, gray, RGB and CMYK profiles, synthetic profiles with malformed data), transforms between input, display and output profile classes, the pipeline stages, and `ColorConvertedBitmap` conversions of Gray8, Gray16, Bgra32, Pbgra32, Rgb24, Bgr24, Rgb48 and Rgba64 pixels (8-bit and 16-bit formats) between gray, matrix and lookup table profiles. It also runs the pixel format tests: `BitmapSource.Create`, `CopyPixels`, `WriteableBitmap` and `CachedBitmap` for all 25 formats, `FormatConvertedBitmap` between every pair of formats, the median cut palette, the decode transform order, and CMYK, premultiplied 64-bit and floating-point `ColorConvertedBitmap` conversions. The genuine `.icc` files of `validation/IccMatrixProfile/Genuine` are copied next to the executable. The tests are linked from `tests/RPF.Media.Tests`, so the fixture and the regular suite run the same code. It does not establish parity or AOT support for the rest of the media APIs, or for XAML loading of colour-converted bitmaps.

The fixture takes the assembly name `RPF.Media.Tests` and the WPF assembly identity, so that it can see the PresentationCore internals the shared tests use. The published executable is therefore called `RPF.Media.Tests`. The optional RPF runtime-registration generator is disabled, and the command line must pass `-p:RPFEnableRuntimeRegistrationGenerator=false` so that it reaches the transitive projects as well; a generator-enabled publish reports IL2026, IL2111 and IL3050 errors in the generated registrations of `RPF.WindowsBase` and `RPF.System.Xaml`, none from the ICC code.

On Linux x64, a publish using SDK `11.0.100` (the ILCompiler package is 10.0.15) produced a native ELF executable without trim or AOT warnings, and all 326 of its test cases passed. Windows and macOS were not tested.

From the repository root, using a working .NET 10 Native AOT toolchain:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-icc-color-aot.XXXXXX")
dotnet publish validation/IccColorAot/IccColorAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
(cd "$artifact_dir/publish/IccColorAot/release_linux-x64" && ./RPF.Media.Tests --progress off --minimum-expected-tests 326)
```
