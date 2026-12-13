# BAML localizer benchmarks

`BamlUpdateBenchmarks` measures `BamlLocalizer.UpdateBaml` for a document of 10 or 200 buttons, each with a string content, a boolean, an enumeration value and a brush; the boolean, enumeration value and brush are stored as `PropertyCustom` records. `UpdateUnchanged` applies the resources as extracted (every record is copied); `UpdateChangedCustomValues` changes the three custom values of every button, so the localizer compiles them to the binary records of WPF's `BamlWriter` (`BamlCustomPropertyWriter`); `UpdateChangedExtensions` replaces the content of every button with `{Binding Path=Name, Mode=TwoWay}`, so the localizer compiles it to the records of a binding element (`BamlMarkupExtensionScanner`, `BamlMarkupExtensionCompiler`, `BamlExtensionEmitter`). `UpdateChangedText` replaces the content with a plain string, which is written as `PropertyWithConverter` with `StringConverter` as in WPF; `UpdateChangedSystemResourceKeys` replaces it with `{x:Static SystemColors.ControlBrushKey}`, written with the negative system resource key identifier; `UpdateChangedDeferredStaticResources` changes the value of each entry of a `ResourceDictionary` (200 or 10 entries, deferred content) to `{StaticResource Brush}`, which `BamlDeferredContent` hoists into the header of the key of the entry. The button document is built with the record level test builder (`tests/RPF.Baml.Tests/BamlTestDocument.cs`, linked), and the localizer and the extracted resources are made once in setup.

```sh
dotnet build benchmarks/RPF.BamlLocalizer.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.BamlLocalizer.Benchmarks/bin/Release/net10.0/RPF.BamlLocalizer.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime; BenchmarkDotNet has no `net11.0` moniker, so the run is `--inProcess`.

## Results

The baseline was built from the unchanged tree (the commit before the converter, serializer, system key and deferred content work, with this benchmark file copied in) and the change from the working tree, both in Release and run one after the other in the same session with `--inProcess` on Linux x64 (Intel Xeon 2.10 GHz, 4 logical CPUs, other builds and test runs on the machine took turns under a shared lock), SDK 11.0.101, .NET 10.0.16 and .NET 11.0.1. Mean with the 99.9% error of the mean; a pair whose intervals overlap is inconclusive. Allocation is the `MemoryDiagnoser` figure, which is not an allocation audit. The cases that write new records do more work: the baseline writes `Property` records where the change writes `PropertyWithConverter` records and declares the converter types and serializers in the map table, so the two outputs differ and the slowdown is the cost of writing what WPF writes.

| Runtime | Buttons | Case | Baseline | Change | Result |
| --- | ---: | --- | ---: | ---: | --- |
| net10.0 | 10 | `UpdateUnchanged` | 18.72 us +/- 0.36 | 19.92 us +/- 0.39 | 6% slower, 21.44 KB to 21.80 KB |
| net10.0 | 10 | `UpdateChangedCustomValues` | 33.95 us +/- 0.65 | 35.97 us +/- 0.69 | 6% slower, 30.47 KB to 30.88 KB |
| net10.0 | 10 | `UpdateChangedExtensions` | 68.71 us +/- 1.37 | 76.72 us +/- 1.36 | 12% slower, 65.64 KB to 69.67 KB |
| net10.0 | 10 | `UpdateChangedText` | 23.28 us +/- 0.39 | 25.78 us +/- 0.21 | 11% slower, 23.63 KB to 25.82 KB |
| net10.0 | 10 | `UpdateChangedSystemResourceKeys` | 53.50 us +/- 1.04 | 52.20 us +/- 1.02 | inconclusive, 46.36 KB to 42.52 KB |
| net10.0 | 10 | `UpdateChangedDeferredStaticResources` | 39.86 us +/- 0.80 | 47.69 us +/- 0.95 | 20% slower, 30.41 KB to 43.72 KB |
| net10.0 | 200 | `UpdateUnchanged` | 359.00 us +/- 7.03 | 369.69 us +/- 7.19 | inconclusive, 345.71 KB to 346.07 KB |
| net10.0 | 200 | `UpdateChangedCustomValues` | 509.31 us +/- 9.34 | 538.40 us +/- 8.84 | 6% slower, 477.95 KB to 478.36 KB |
| net10.0 | 200 | `UpdateChangedExtensions` | 1,216.08 us +/- 22.60 | 1,333.33 us +/- 26.13 | 10% slower, 1,159.78 KB to 1,196.47 KB |
| net10.0 | 200 | `UpdateChangedText` | 415.38 us +/- 8.29 | 442.87 us +/- 8.67 | 7% slower, 373.14 KB to 390.18 KB |
| net10.0 | 200 | `UpdateChangedSystemResourceKeys` | 1,040.02 us +/- 20.63 | 960.41 us +/- 18.91 | 8% faster, 795.19 KB to 736.42 KB |
| net10.0 | 200 | `UpdateChangedDeferredStaticResources` | 723.07 us +/- 14.38 | 817.59 us +/- 15.35 | 13% slower, 499.92 KB to 742.99 KB |
| net11.0 | 10 | `UpdateUnchanged` | 18.36 us +/- 0.25 | 18.85 us +/- 0.35 | inconclusive |
| net11.0 | 10 | `UpdateChangedCustomValues` | 31.59 us +/- 0.51 | 32.63 us +/- 0.64 | inconclusive |
| net11.0 | 10 | `UpdateChangedExtensions` | 66.69 us +/- 1.32 | 70.79 us +/- 1.34 | 6% slower |
| net11.0 | 10 | `UpdateChangedText` | 22.67 us +/- 0.22 | 24.86 us +/- 0.38 | 10% slower |
| net11.0 | 10 | `UpdateChangedSystemResourceKeys` | 50.54 us +/- 0.91 | 47.49 us +/- 0.88 | 6% faster |
| net11.0 | 10 | `UpdateChangedDeferredStaticResources` | 36.22 us +/- 0.72 | 44.01 us +/- 0.87 | 21% slower |
| net11.0 | 200 | `UpdateUnchanged` | 346.14 us +/- 6.83 | 354.63 us +/- 6.90 | inconclusive |
| net11.0 | 200 | `UpdateChangedCustomValues` | 490.01 us +/- 7.19 | 514.57 us +/- 9.71 | 5% slower |
| net11.0 | 200 | `UpdateChangedExtensions` | 1,113.69 us +/- 21.16 | 1,247.92 us +/- 24.85 | 12% slower |
| net11.0 | 200 | `UpdateChangedText` | 392.80 us +/- 7.77 | 418.24 us +/- 8.21 | 6% slower |
| net11.0 | 200 | `UpdateChangedSystemResourceKeys` | 923.19 us +/- 16.80 | 887.24 us +/- 11.55 | 4% faster |
| net11.0 | 200 | `UpdateChangedDeferredStaticResources` | 665.36 us +/- 13.12 | 767.56 us +/- 14.71 | 15% slower |

Reading the figures. `UpdateChangedText`, `UpdateChangedExtensions` and `UpdateChangedCustomValues` write more records than before (a converter record and the map table entries of the converter types), and every `Emit` now follows the written record in `BamlDeferredContent.Advance`, which adds about 0.4 KB per update that has no deferred content; `UpdateUnchanged` is inconclusive on three of the four runtime and size pairs, and the one pair that does not overlap (net10.0, 10 buttons, 1.2 us) is within the run to run drift that the unchanged 200 button pair shows on the same code. `UpdateChangedSystemResourceKeys` is faster and allocates less (the system key is now written from the table of `BamlSystemResourceKeys` as one record); the reason was not profiled. `UpdateChangedDeferredStaticResources` is the case that pays for the new work: each changed entry adds an `OptimizedStaticResource` group to its key, so the records are read back, laid out and renumbered when the dictionary closes (`BamlDeferredContent.Layout`: lists of keys, groups and values), about 1.2 KB more per entry. No EventPipe `GcVerbose` allocation trace and no CPU sampling profile were taken, so the cost is not attributed to call sites; entry points for a later pass are `BamlConverterResolver.Resolve` (one dictionary lookup per changed property, the cache is per localizer), `BamlTree.EnsureType` (a type search on a miss), `BamlCustomPropertyWriter._properties` and the lists of `BamlDeferredContent.Layout`, which allocate for every closed dictionary that had a changed value.

Verified on Linux. Not verified on Windows or macOS.
