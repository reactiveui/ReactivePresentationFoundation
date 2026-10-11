# Nullable Boolean converter Native AOT check

This source-linked TUnit fixture publishes `NullableBoolConverter` with strict trim and Native AOT analysis. It checks true and empty-string conversion, the three standard values, the public constructor's reflected attributes, and a custom Boolean `TypeDescriptionProvider`.

On Fedora 45, the managed fixture and a .NET 10 Native AOT executable both passed. The same fixture reported `IL2026` for the required `NullableConverter` base constructor before the metadata preservation and narrowly targeted suppression were added. The type and default `BooleanConverter` are preserved explicitly; an application's custom provider remains responsible for preserving its own code and metadata. The fixture does not establish Native AOT support for the full folder dialog, Windows runtime behavior or visual parity.

```sh
dotnet publish validation/NullableBoolConverterAot/NullableBoolConverterAot.csproj -c Release -r linux-x64
validation/NullableBoolConverterAot/bin/Release/net10.0/linux-x64/publish/NullableBoolConverterAot
```
