# Registered XAML serialization-method lookup

XAML serialization can discover public or nonpublic `ShouldSerialize` methods. Ordinary reflection remains enabled by default to preserve WPF behavior. A trimmed or Native AOT application can instead set `RPF.XamlShouldSerializeReflectionFallbackEnabled` to `false` at publish time and register the exact declaring type of each XAML member before its serialization method is first looked up:

```csharp
RPF.XamlShouldSerializeRegistry.Register(typeof(MyControl));
```

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlShouldSerializeReflectionFallbackEnabled" Value="false" Trim="true" />
```

Registration preserves public and nonpublic methods and does not alter ordinary reflection mode. Missing registrations throw when a lookup is attempted. Each invoker caches its first successful lookup, including an absent method, so register before use. Runtime-selected types and types whose member declaring type differs from the registered type must be registered explicitly; this registry does not automatically register XAML types.

The source-linked TUnit fixture checks method lookup under strict Linux Native AOT and managed Windows execution. The separate `XamlShouldSerializeIntegration` fixture exercises both real XAML invokers with the switch disabled on Windows and Linux. macOS execution has not been verified. These fixtures do not establish Native AOT support for complete XAML serialization or the folder dialog.
