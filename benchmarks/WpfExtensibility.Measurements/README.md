# WpfExtensibility.Measurements

These programs measure classes that derive from `ResourceDictionary`, and the `FontFamily` equality and `DrawingContext` paths.

## Run it

Build the helper libraries, which compile against Microsoft's WPF reference pack. Then run a program with a complete built RPF runtime folder and a case name.

```sh
dotnet build benchmarks/WpfExtensibility.Measurements/Genuine/CanonicalFontBinding.csproj -c Release
dotnet run --project benchmarks/WpfExtensibility.Measurements/ExtensibilityBodies.Measurements.csproj -c Release -p:ReferenceDirectory=/absolute/runtime-directory -- /absolute/runtime-directory font-canonical-source-binding

dotnet build benchmarks/WpfExtensibility.Measurements/ResourceDictionary/Genuine/GenuineFactory.csproj -c Release
dotnet run --project benchmarks/WpfExtensibility.Measurements/ResourceDictionary/ResourceDictionary.Measurements.csproj -c Release -p:ReferenceDirectory=/absolute/runtime-directory -- /absolute/runtime-directory /absolute/GenuineFactory.dll derived-construction
```

Case names are listed in each `Source.cs`.

## What to look for

A regression is more bytes per operation, or a weak reference case where the owner is no longer released.

See [measure performance](../../docs/contribute/measure-performance.md).
