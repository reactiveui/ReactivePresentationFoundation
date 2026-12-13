# BAML localizer benchmarks

`BamlUpdateBenchmarks` measures `BamlLocalizer.UpdateBaml` for a document of 10 or 200 buttons, each with a string content, a boolean, an enumeration value and a brush; the boolean, enumeration value and brush are stored as `PropertyCustom` records. `UpdateUnchanged` applies the resources as extracted (every record is copied); `UpdateChangedCustomValues` changes the three custom values of every button, so the localizer compiles them to the binary records of WPF's `BamlWriter` (`BamlCustomPropertyWriter`); `UpdateChangedExtensions` replaces the content of every button with `{Binding Path=Name, Mode=TwoWay}`, so the localizer compiles it to the records of a binding element (`BamlMarkupExtensionScanner`, `BamlMarkupExtensionCompiler`, `BamlExtensionEmitter`). The document is built with the record level test builder (`tests/RPF.Baml.Tests/BamlTestDocument.cs`, linked), and the localizer and the extracted resources are made once in setup.

```sh
dotnet build benchmarks/RPF.BamlLocalizer.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.BamlLocalizer.Benchmarks/bin/Release/net10.0/RPF.BamlLocalizer.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime; BenchmarkDotNet has no `net11.0` moniker, so the run is `--inProcess`.

## Results

The baseline was built from the unchanged tree (the commit before the markup extension compiler, with this benchmark file copied in) and the change from the working tree, both in Release and run one after the other in the same session with `--inProcess` on Linux x64 (Intel Xeon 2.10 GHz, 4 logical CPUs, other builds and test runs on the machine took turns under a shared lock), SDK 11.0.101, .NET 10.0.16 and .NET 11.0.1. Mean with the 99.9% error of the mean; a pair whose intervals overlap is inconclusive. Allocation is the `MemoryDiagnoser` figure, which is not an allocation audit.

| Runtime | Buttons | Case | Baseline | Change | Result |
| --- | ---: | --- | ---: | ---: | --- |
| net10.0 | 10 | `UpdateUnchanged` | 17.29 us +/- 0.33 | 16.66 us +/- 0.33 | inconclusive, 21.42 KB to 21.44 KB |
| net10.0 | 10 | `UpdateChangedCustomValues` | 30.34 us +/- 0.59 | 29.71 us +/- 0.59 | inconclusive |
| net10.0 | 10 | `UpdateChangedExtensions` | 22.68 us +/- 0.45 | 62.90 us +/- 1.26 | 2.8 times slower, 25.3 KB to 65.6 KB |
| net10.0 | 200 | `UpdateUnchanged` | 323.14 us +/- 6.41 | 308.64 us +/- 5.95 | 4% faster, the code of this path is unchanged, so this is run to run drift |
| net10.0 | 200 | `UpdateChangedCustomValues` | 467.60 us +/- 8.56 | 470.69 us +/- 9.29 | inconclusive |
| net10.0 | 200 | `UpdateChangedExtensions` | 384.36 us +/- 7.57 | 1,132.61 us +/- 21.40 | 2.9 times slower, 407.5 KB to 1,159.8 KB |
| net11.0 | 10 | `UpdateUnchanged` | 16.90 us +/- 0.34 | 16.25 us +/- 0.32 | inconclusive |
| net11.0 | 10 | `UpdateChangedCustomValues` | 29.46 us +/- 0.59 | 28.82 us +/- 0.58 | inconclusive |
| net11.0 | 10 | `UpdateChangedExtensions` | 21.19 us +/- 0.42 | 57.72 us +/- 1.14 | 2.7 times slower, 25.3 KB to 65.6 KB |
| net11.0 | 200 | `UpdateUnchanged` | 306.33 us +/- 6.09 | 309.56 us +/- 6.09 | inconclusive |
| net11.0 | 200 | `UpdateChangedCustomValues` | 438.88 us +/- 8.74 | 445.87 us +/- 8.57 | inconclusive |
| net11.0 | 200 | `UpdateChangedExtensions` | 357.23 us +/- 6.45 | 1,028.54 us +/- 20.25 | 2.9 times slower, 407.5 KB to 1,159.8 KB |

The change for `UpdateChangedExtensions`: the unchanged source wrote the text as a string record, where the change scans the text, resolves the type of the extension and the names of its properties, and writes the records of the element (about 3.7 us and 3.8 KB more per extension in the 200 button case, 6 records each). The work an unchanged update does is the same: the compiler is created when the first value that starts with a brace is written, so an update without such a value does not pay for it. A first version that created the compiler for every update allocated 0.36 KB more for `UpdateChangedCustomValues` and `UpdateUnchanged` and gave 172.88 us and 3,316.54 us for `UpdateChangedExtensions` (10 and 200 buttons, net10.0); caching the constructors and bracket characters of an extension type, the lookups of types by namespace and name, and the lookups of the members and property types of the extension took the changed case to the figures above. No EventPipe `GcVerbose` allocation trace and no CPU sampling profile were taken, so the remaining cost per extension is not attributed to call sites; likely sources are the token list and strings of the scanner, the node objects and the reflection lookups of the first use of each extension type in a call.

Verified on Linux. Not verified on Windows or macOS.
