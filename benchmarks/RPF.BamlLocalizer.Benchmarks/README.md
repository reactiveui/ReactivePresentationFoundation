# BAML localizer benchmarks

`BamlUpdateBenchmarks` measures `BamlLocalizer.UpdateBaml` for a document of 10 or 200 buttons, each with a boolean, an enumeration value and a brush stored as `PropertyCustom` records. `UpdateUnchanged` applies the resources as extracted (every record is copied); `UpdateChangedCustomValues` changes the three values of every button, so the localizer compiles them to the binary records of WPF's `BamlWriter` (`BamlCustomPropertyWriter`). The document is built with the record level test builder (`tests/RPF.Baml.Tests/BamlTestDocument.cs`, linked), and the localizer and the extracted resources are made once in setup.

```sh
dotnet build benchmarks/RPF.BamlLocalizer.Benchmarks -c Release -f net10.0
dotnet benchmarks/RPF.BamlLocalizer.Benchmarks/bin/Release/net10.0/RPF.BamlLocalizer.Benchmarks.dll --inProcess --filter '*'
```

Use `-f net11.0` for the second runtime; BenchmarkDotNet has no `net11.0` moniker, so the run is `--inProcess`.

## Results

The change: a changed value is written as a `PropertyCustom` record with the binary form of its type, where the unchanged source wrote the text as a string record. The baseline was built from the unchanged tree and the change from the same tree with the encoders, both in Release and run in the same session with `--inProcess` on Linux x64 (4 logical CPUs, other builds running on the machine), SDK 11.0.101, .NET 10.0.16 and .NET 11.0.1. Mean with the 99.9% error of the mean; allocation is the `MemoryDiagnoser` figure, which is not an allocation audit.

| Runtime | Buttons | Case | Baseline | Change | Result |
| --- | ---: | --- | ---: | ---: | --- |
| net10.0 | 10 | `UpdateUnchanged` | 14.91 us +/- 0.10 | 14.64 us +/- 0.28 | inconclusive |
| net10.0 | 10 | `UpdateChangedCustomValues` | 18.27 us +/- 0.35 | 27.45 us +/- 0.55 | 50% slower, 23.8 KB to 27.2 KB |
| net10.0 | 200 | `UpdateUnchanged` | 276.39 us +/- 4.18 | 265.46 us +/- 5.21 | inconclusive |
| net10.0 | 200 | `UpdateChangedCustomValues` | 334.18 us +/- 2.99 | 411.49 us +/- 8.13 | 23% slower, 403.8 KB to 420.6 KB |
| net11.0 | 10 | `UpdateUnchanged` | 13.71 us +/- 0.26 | 14.30 us +/- 0.25 | inconclusive |
| net11.0 | 10 | `UpdateChangedCustomValues` | 16.48 us +/- 0.33 | 27.36 us +/- 0.54 | 66% slower, 23.8 KB to 27.2 KB |
| net11.0 | 200 | `UpdateUnchanged` | 254.27 us +/- 5.07 | 258.73 us +/- 5.16 | inconclusive |
| net11.0 | 200 | `UpdateChangedCustomValues` | 307.77 us +/- 6.14 | 400.84 us +/- 8.01 | 30% slower, 403.8 KB to 420.6 KB |

The slowdown of the changed case is the work that the unchanged source did not do: the lookup of the owner type and the property type (cached for each distinct property in a call, which took the 200 button case from 4.2 times the baseline to 1.2 to 1.3 times), the parse of the text and the binary record. An unchanged update is not slower. A first variant without the property type cache cost 1,424 us (net10.0) and 1,314 us (net11.0) for 200 buttons and 817 KB. No EventPipe `GcVerbose` allocation trace and no CPU sampling profile were taken.

Verified on Linux. Not verified on Windows or macOS.
