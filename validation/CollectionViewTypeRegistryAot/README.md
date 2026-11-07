# Collection-view type registry Native AOT fixture

This source-linked TUnit fixture exercises the same collection interface and item-constructor
resolution helpers used by `ListCollectionView`, with the optional registered-only switch
enabled. It checks typed and untyped sources, custom item contracts, missing registrations, and
value-type constructors. It does not exercise the complete collection view or folder dialog.

On a Linux host with the Native AOT toolchain installed:

```sh
dotnet publish validation/CollectionViewTypeRegistryAot/CollectionViewTypeRegistryAot.csproj -c Release -f net10.0 -r linux-x64 --self-contained true -p:IlcTreatWarningsAsErrors=true
validation/CollectionViewTypeRegistryAot/bin/Release/net10.0/linux-x64/publish/CollectionViewTypeRegistryAot
```

Standard reflection behavior remains the default. For trimmed and Native AOT applications, set
the switch at publish time and register the exact runtime collection types and inferred item types.

```xml
<RuntimeHostConfigurationOption Include="RPF.CollectionViewReflectionFallbackEnabled" Value="false" Trim="true" />
```
