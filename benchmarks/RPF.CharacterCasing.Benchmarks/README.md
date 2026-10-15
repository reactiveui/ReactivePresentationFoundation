# TextBox CharacterCasing committed-input observer

This C# executable observes real retained TextBox editing through ordinary references to a completed RPF net10 runtime. It does not mirror implementation or inspect private fields. The [actual Linux receipts](../../docs/validation/textbox-character-casing/committed-input-observer/README.md) record the runtime/source identities, full raw data and precise scope.

Each mode uses one retained TextBox with MaxLength=8 and InvariantCulture. After 256 discarded warmups, five rounds each perform 1000 bounded edits: restore programmatic `seed`, SelectAll, construct a fresh committed `Abg` TextCompositionEventArgs, dispatch the actual TextInput routed event, and verify expected text, caret, selection, event handling, original event payload and owner thread. This is the same public committed-input route as the feature's runtime tests. Text cannot grow without bound.

Timing/allocation windows include reset/property changes, selection, fresh event allocation, routed dispatch and public-result assertions. Control creation, warmup, source/runtime hashing and JSON output are excluded. The observer calls no forced GC. It guards five feature product source files, its own source/project/executable, and all five original/loaded RPF assembly SHA-256/MVIDs before/after execution; mismatches prevent result output.

Build with an actual completed runtime directory containing RPF.Core, RPF.WindowsBase, PresentationCore, PresentationFramework, System.Xaml and their ordinary dependencies:

```sh
dotnet build benchmarks/RPF.CharacterCasing.Benchmarks/CharacterCasingObserver.csproj -c Release -p:RpfRuntimeDirectory=/absolute/completed/runtime/net10
dotnet benchmarks/RPF.CharacterCasing.Benchmarks/bin/Release/net10.0/CharacterCasingObserver.dll /absolute/RPF/source /absolute/RPF/source/benchmarks/RPF.CharacterCasing.Benchmarks /absolute/completed/runtime/net10 /absolute/output/run-1.json
```

For repeated observations, use three fresh processes sequentially during a coordinated quiet interval and retain their separate JSON and process receipts. The recorded strict standalone build enabled warnings-as-errors, XML documentation and standard .NET analyzers; it did not run the repository's private analyzer packages. Builds from inside this repository inherit its additional checks.

These are current-thread managed allocation and whole-operation wall-clock observations. Normal and conversion modes perform different semantic work, so their results do not establish an equal-work ranking. Native memory, other threads, physical keyboard/IME/clipboard, general Unicode/culture workloads, SDK packaging and native WPF/platform performance are outside scope.
