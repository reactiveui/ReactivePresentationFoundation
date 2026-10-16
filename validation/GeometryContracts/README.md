# Geometry public API oracle

This probe compiles once against official .NET 10 WPF reference assemblies and calls only public APIs. The same compiled actor runs against the official managed WindowsBase runtime and the RPF WindowsBase facade. No implementation bodies, private members or native APIs are inspected.

The official WindowsDesktop runtime asset is the locally retained package documented in [ReferenceExtension](../ReferenceExtension/README.md). Linux runs its portable managed geometry paths with ReadyToRun disabled; the receipt does not establish native Windows behavior.

## Reproduce

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/GeometryContracts/Probe.csproj \
  -c Release -m:1 -p:UseSharedCompilation=false \
  -p:ReferencePath=/absolute/path/to/official/ref/net10.0
```

Stage official `WindowsBase.dll` and `System.Xaml.dll` beside `Probe.dll`, then run:

```sh
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 dotnet \
  validation/GeometryContracts/bin/Release/net10.0/Probe.dll > official.json
```

For the candidate run, replace staged dependencies with the freshly built RPF facade, RPF.WindowsBase, RPF.Core and System.Xaml. Keep the probe unchanged. The copied `Probe.deps.json` also needs the `RPF.Core` and `RPF.WindowsBase` target/library entries from the product's dependency manifest, because those forwarded assemblies were absent from the official reference compilation. The retained `records/candidate-probe.deps.json` records this staging configuration; the compiled actor is unchanged.

Compare ordered scenario/result/error/parameter records. Floating-point components include their exact IEEE bit patterns, exposing signed zero, normalization rounding and NaN results. There are 422 ordered records, including separate null and empty input cases with identical scenario labels.

## Scope

The oracle covers Size construction/mutation/Empty, numeric token and conversion errors, Point/Rect parsing and converters, serializer null handling, descriptor conversion, numeric formatting, NaN equality, vector normalization and division, and Matrix inversion edge cases. It does not claim comprehensive geometry or rendering parity.

`records/official-initial.json` retains the initial Size/Vector oracle observations that drove behavior corrections. `records/official-inputs.sha256` identifies their official assembly inputs. Later records expand the scope without overwriting this initial evidence.

## Custom formatting and rotation coefficients

`Formatting/Probe.csproj` is a second, small reference-compiled actor. It records custom formatter argument types and numeric formats, sentinel formatting bypass, and public rotation coefficients. Build and stage it using the same reference/runtime process. `records/formatting-official.txt` and `records/formatting-official-trace.txt` retain official observations. Its custom formatter receives the separator as a character with no numeric format; numbers receive the requested format. Empty sizes/rectangles and identity matrices bypass the formatter.

The first candidate run matched 421 of 422 ordered records. The retained `differences-before-matrix-rounding.json` isolates the remaining rotation result: official point transformation adds the translation offset before the second product. Additional public constructor/cancellation cases in the formatting actor establish this as a general arithmetic-order contract.

The final candidate matches all **422 ordered records**, byte for byte. The separate formatting actor's output and callback trace also match byte for byte, including explicit rotation coefficients and large-coordinate cancellation cases. `records/summary.json` records these scoped results, and `records/candidate-inputs.sha256` identifies the tested candidate binaries. This is evidence for the exercised managed contracts, not a percentage of total WPF behavior.

A further repeat after public header metadata cleanup also matches all 422 records and both formatting receipts byte for byte. Its separate results, dependency manifest and candidate hashes are under `records/after-headers`; all earlier receipts remain unchanged. The tested RPF.WindowsBase SHA256 is `58b45f3c42072a5e31ceab804e153af6cb3fd1052ea00ff0dffe7905522450f7`.
