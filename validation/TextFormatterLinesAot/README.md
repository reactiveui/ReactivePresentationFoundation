# Text formatter lines in Native AOT

This TUnit fixture publishes a Linux Native AOT executable and runs the line tests of the portable text formatter through the public API: `TextFormatter.Create`, a `TextSource`, `FormatLine` with wrapping, tabs, alignment, bidirectional text, embedded objects, text modifiers and run caches, line metrics, hit testing and caret navigation, text bounds, glyph runs, and `TextLine.Draw` into a `DrawingGroup` and a `DrawingRecorder`. The font is a TrueType file that the tests build themselves with `ControlledTrueTypeFont` and write to a temporary directory. The tests are the `TextFormatterTests.Line.*.cs` files of `tests/RPF.Presentation.Tests`, linked into the fixture, so the fixture and the regular suite run the same code. It does not establish parity or AOT support for the rest of the media APIs, system font discovery, the terminal text lines, or XAML.

The optional RPF runtime-registration generator is disabled for this fixture, and the command line must pass `-p:RPFEnableRuntimeRegistrationGenerator=false` so that it reaches the transitive projects as well. A generator-enabled publish reports IL2026, IL2111 and IL3050 errors in the generated registrations of `RPF.WindowsBase` and `RPF.System.Xaml` and one IL3050 error in `src/RPF.System.Xaml/Markup/ArrayExtension.cs`; none of them comes from the text formatter. The focused fixture does not validate that configuration.

On Linux x64, a publish using SDK `11.0.100` (the ILCompiler package is 10.0.15) produced a native ELF executable without trim or AOT warnings, and all 128 of its test cases passed. Windows and macOS were not tested.

From the repository root, using a working .NET 10 Native AOT toolchain:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-text-lines-aot.XXXXXX")
dotnet publish validation/TextFormatterLinesAot/TextFormatterLinesAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/TextFormatterLinesAot/release_linux-x64/TextFormatterLinesAot" --progress off --minimum-expected-tests 128
```
