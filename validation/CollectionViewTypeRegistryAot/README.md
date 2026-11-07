# Collection-view type registry Native AOT fixture

This source-linked TUnit fixture exercises the same collection interface and item-constructor
resolution helpers used by `ListCollectionView`, with the optional registered-only switch
enabled. It checks typed and untyped sources, custom item contracts, missing registrations, and
value-type constructors. A stub view and source APIs exercise generated registrations for direct sources and
initializer items, including nullable boxing and numeric conversion. It also checks the boxed runtime type of a
nullable value-type list passed through stable locals. These checks do not exercise the complete collection view or folder dialog.

On a Linux host with the Native AOT toolchain installed:

```sh
dotnet publish validation/CollectionViewTypeRegistryAot/CollectionViewTypeRegistryAot.csproj -c Release -f net10.0 -r linux-x64 --self-contained true -p:IlcTreatWarningsAsErrors=true
validation/CollectionViewTypeRegistryAot/bin/Release/net10.0/linux-x64/publish/CollectionViewTypeRegistryAot
```

Standard reflection behavior remains the default. For trimmed and Native AOT applications, set
the switch at publish time. Directly constructed sources passed to `ListCollectionView` and ordinary lists
passed to `GetDefaultView` or assigned to `CollectionViewSource.Source`, `ItemsControl.ItemsSource`, `Binding.Source`
or framework `DataContext` properties receive generated registrations for discoverable source and item types.
Stable local initializers and aliases in ordinary blocks can also be discovered when no writes, captures or
by-reference escapes are found. Collection contents can still change; register other runtime types explicitly.
Item property metadata requires separate registration.

```xml
<RuntimeHostConfigurationOption Include="RPF.CollectionViewReflectionFallbackEnabled" Value="false" Trim="true" />
```
