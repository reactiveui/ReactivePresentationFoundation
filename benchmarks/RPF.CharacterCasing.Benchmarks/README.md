# RPF.CharacterCasing.Benchmarks

This measures typing into a `TextBox` with each `CharacterCasing` setting. It raises the real `TextInput` event and checks the resulting text.

## Run it

This is a plain console program that targets `net10.0`. It builds against an already built runtime folder. It takes the source root, this project folder, the runtime folder and an output file.

```sh
dotnet build benchmarks/RPF.CharacterCasing.Benchmarks/CharacterCasingObserver.csproj -c Release -p:RpfRuntimeDirectory=/absolute/runtime/net10
dotnet benchmarks/RPF.CharacterCasing.Benchmarks/bin/Release/net10.0/CharacterCasingObserver.dll /absolute/rpf /absolute/rpf/benchmarks/RPF.CharacterCasing.Benchmarks /absolute/runtime/net10 /absolute/result.json
```

## What to look for

A regression is more time or bytes per edit in the same casing mode. Do not compare one mode with another.

See [measure performance](../../docs/contribute/measure-performance.md).
