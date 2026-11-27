# Bounded font paths in Native AOT

This TUnit fixture publishes a Linux Native AOT executable and exercises controlled standalone TrueType fonts with English and French names, a CFF OpenType font, a TrueType font with a `.tte` extension, a one-face collection, and an application package font part through `Fonts.GetFontFamilies` and `Fonts.GetTypefaces`. It also exercises single-font filesystem and application content directories, basic `GlyphRun` initialization, `FontEmbeddingManager.RecordUsage`, named and anonymous font-family identity, names and typeface enumeration, read-only physical typeface definitions, physical and simple-map glyph-face resolution, composite typeface selection, anonymous family-map insertion, explicit anonymous family metrics, and signed-gap typographic physical and mapped-family metrics. It does not establish parity or AOT support for the rest of the media APIs, system font discovery, or XAML.

The optional RPF runtime-registration generator is disabled for this focused fixture. A generator-enabled full-project publish in the Linux environment reported existing IL3050 and trim-analysis errors in generated registrations and reflection fallback paths. The focused fixture does not validate that configuration.

On Linux x64, a publish using SDK `11.0.100` produced a native ELF executable with no trim or AOT warnings, and its TUnit tests passed. The fourth test reads CFF outlines with a general font matrix, a bold-simulated outline, a CFF subset, and a name record with a host-dependent language. The fifth test reads a variable font built from bytes (its named instances through `Fonts.GetTypefaces`, the outline and weight of an instance), a font whose `cmap` has a format 14 subtable of variation sequences, and a font whose only map is a Shift-JIS format 2 subtable, which needs the code pages of `System.Text.Encoding.CodePages`. Windows and macOS were not tested.

From the repository root, using a working .NET 10 Native AOT toolchain:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-fonts-aot.XXXXXX")
dotnet publish validation/FontsAot/FontsAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/FontsAot/release_linux-x64/FontsAot" --progress off --minimum-expected-tests 5
```
