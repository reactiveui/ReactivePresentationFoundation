# Registered XAML serialization-method lookup

XAML serialization can discover public or nonpublic `ShouldSerialize` methods. Ordinary reflection remains enabled by default to preserve WPF behavior. A trimmed or Native AOT application can instead set `RPF.XamlShouldSerializeReflectionFallbackEnabled` to `false` at publish time and register the exact declaring type of each XAML member before its serialization method is first looked up:

```csharp
RPF.XamlShouldSerializeRegistry.Register(typeof(MyControl));
```

```xml
<RuntimeHostConfigurationOption Include="RPF.XamlShouldSerializeReflectionFallbackEnabled" Value="false" Trim="true" />
```

Registration preserves public and nonpublic methods and does not alter ordinary reflection mode. Missing registrations throw when a lookup is attempted. Each invoker caches its first successful lookup, including an absent method, so register before use. The generator registers types declaring instance properties or events on the inheritance chain of a directly constructed root passed to a default-schema `XamlObjectReader`, including its settings overload. It also follows stable local initializers and aliases when flow analysis finds no reassignment, capture, or by-reference escape. For these roots it additionally registers objects in property and collection initializer chains, including existing collection members and target-typed constructions, and entry types for exact BCL dictionaries in those paths or at the root. Setters, collection add methods, or later mutations may substitute different runtime types that require explicit registration. Its initializer runs only when reflection fallback is disabled. Other indirect or runtime-selected roots, other nested object-graph forms, custom schemas, attachable-member owners, and types that cannot be named from generated code still require explicit registration. Register explicitly if the switch is changed after module initialization. Preserving all methods of a declaring type can expose additional trim or Native AOT diagnostics in those methods.

The source-linked TUnit fixture checks generated registration and method lookup under strict Linux Native AOT and managed Windows execution; its macOS x64 target has been cross-built but not run. The separate `XamlShouldSerializeIntegration` fixture exercises both real XAML invokers, direct and stable-local reader roots, and dictionaries nested in property and collection initializers with both serialization fallbacks disabled on Windows and Linux. These fixtures do not establish Native AOT support for complete XAML serialization or the folder dialog.
