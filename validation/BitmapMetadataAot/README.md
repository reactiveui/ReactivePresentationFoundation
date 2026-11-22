# Bitmap metadata in Native AOT

This TUnit fixture publishes a Linux Native AOT executable and runs the bitmap metadata tests of `tests/RPF.Media.Tests` through the public API. The tests assemble JPEG, TIFF, PNG and GIF files in memory with EXIF, XMP, IPTC, comment, text and GIF extension metadata, decode them through a host that returns blank frames, and check metadata queries, the policy properties (rating, title, keywords and the other `BitmapMetadata` properties), `CopyTo`-style value handling, writing with every encoder followed by decoding the result again, and `InPlaceBitmapMetadataWriter` for JPEG. XMP is read and written with `XmlReader` and `XmlWriter` in this executable. The tests are linked from `tests/RPF.Media.Tests`, so the fixture and the regular suite run the same code. The fixture does not establish parity or AOT support for pixel decoding, the other media APIs, or XAML.

The shared test helper `BitmapMetadataTestImages.cs` replaces its reflection over the private decoder field with a plain assignment when the `NATIVE_AOT_FIXTURE` symbol is defined, because a Native AOT executable cannot reach that field by reflection. The array parser of `BitmapMetadataTestValues.cs` builds typed arrays with a generic method instead of `Array.CreateInstance`, which the first publish reported as IL3050.

The fixture takes the assembly name `RPF.Media.Tests` and the WPF assembly identity, so that it can see the PresentationCore internals the shared tests use. The published executable is therefore called `RPF.Media.Tests`. The optional RPF runtime-registration generator is disabled, and the command line must pass `-p:RPFEnableRuntimeRegistrationGenerator=false` so that it reaches the transitive projects as well; a generator-enabled publish reports IL2026, IL2111 and IL3050 errors in the generated registrations of `RPF.WindowsBase` and `RPF.System.Xaml`, none from the metadata code.

On Linux x64, a publish using SDK `11.0.100` (the ILCompiler package is 10.0.15) produced a native ELF executable without trim or AOT warnings, and all 117 of its test cases passed. Windows and macOS were not tested.

From the repository root, using a working .NET 10 Native AOT toolchain:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-bitmap-metadata-aot.XXXXXX")
dotnet publish validation/BitmapMetadataAot/BitmapMetadataAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/BitmapMetadataAot/release_linux-x64/RPF.Media.Tests" --progress off --minimum-expected-tests 117
```
