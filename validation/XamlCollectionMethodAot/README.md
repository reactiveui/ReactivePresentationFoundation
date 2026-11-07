# Registered XAML collection method lookup

When reading a read-only collection property, `XamlObjectReader` checks whether its declared collection type has a public instance `Add` method with the appropriate parameter count. Non-generic `IList` and `IDictionary` declarations take their existing shortcut. Ordinary reflection remains enabled by default.

Trimmed and Native AOT applications can opt into registered-only lookup at publish time:

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlCollectionMethodReflectionFallbackEnabled" Value="false" Trim="true" />
```

Before such a collection is read, register its exact declared CLR type:

```csharp
RPF.XamlCollectionMethodRegistry.Register(typeof(MyCollection));
```

Registration preserves public methods; a missing registration throws when this lookup is needed. It does not affect normal reflection mode. For directly constructed default-schema reader roots, stable local roots and supported nested initializer owners, the generator registers statically declared, get-only collection property types that can be enumerated and have a possible collection or dictionary `Add` contract, excluding non-generic `IList` and `IDictionary` implementations. Its initializer runs only when the fallback is disabled. Runtime-selected roots, writable properties, custom schemas, different runtime schema types and custom type projections can require explicit registration. Register explicitly if the switch changes after module initialization. The check preserves the existing name, visibility, instance and arity rules; it does not guarantee that an `Add` overload will accept a particular value. Preserving public methods may expose additional trim or Native AOT diagnostics in those methods.

The source-linked fixture checks manual and generated method metadata with strict Linux Native AOT; its macOS x64 target cross-builds but has not been run. The `XamlCollectionMethodIntegration` fixture exercises manual, generated and unregistered lookup through a real reader on Windows and Linux. The `XamlCollectionMethodFallback` fixture checks the default reflection path. These fixtures do not demonstrate complete Native AOT support for the reader or folder dialog.

An incremental Fedora source snapshot with this change and the collection-method fallback disabled at publish time still failed the strict folder-dialog publish with 354 emitted analysis-error lines. The former `CanPopulateCollection` method-discovery diagnostic was absent. Other reflection and dynamic-code diagnostics remained; no new dialog executable was verified. The snapshot includes other overlaid changes and retained managed build caches, so its count is not directly comparable with a clean revision.
