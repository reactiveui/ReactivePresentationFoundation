# Collection-view type metadata

`ListCollectionView` normally uses reflection to discover a collection's item type and its
parameterless constructor, preserving the WPF-compatible default. Applications that publish
with trimming or Native AOT can opt into registered-only discovery at publish time:

```xml
<ItemGroup>
  <RuntimeHostConfigurationOption Include="RPF.CollectionViewReflectionFallbackEnabled"
                                  Value="false" Trim="true" />
</ItemGroup>
```

Before a view needs type inference or `AddNew`, register each exact runtime collection type
and each inferred item type whose parameterless constructor may be used:

```csharp
RPF.CollectionViewTypeRegistry.RegisterCollectionType(typeof(MyCollection));
RPF.CollectionViewTypeRegistry.RegisterItemType(typeof(MyItem));
```

Property metadata uses the separate `RuntimeTypeRegistry` registrations. A missing collection
or item registration in registered-only mode raises an `InvalidOperationException`. The
[focused Native AOT fixture](../validation/CollectionViewTypeRegistryAot/README.md) tests
these registry helpers; it does not establish Native AOT support for the complete collection view.
