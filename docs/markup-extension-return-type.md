# Markup extension return-type metadata

RPF provides WPF's `System.Windows.Markup.MarkupExtensionReturnTypeAttribute` in `System.Xaml`. Existing declarations can stay unchanged when switching SDKs:

```csharp
[MarkupExtensionReturnType(typeof(string))]
public class GreetingExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider? serviceProvider) => "Hello";
}
```

The attribute records a markup extension's declared return type. Reflection and `TypeDescriptor` can retrieve it; it does not convert or constrain the value returned by `ProvideValue`. It applies once per class, is inherited by derived classes, and a declaration on the derived class replaces inherited metadata. The attribute class itself is sealed, matching WPF.

Use the single-`Type` constructor for new declarations. The parameterless constructor remains available. The legacy two-`Type` constructor and `ExpressionType` property remain callable and carry WPF's exact warning-only obsolete messages. `ReturnType` and `ExpressionType` are read-only. Their types and constructor arguments retain WPF's oblivious nullable contract, so strict nullable callers do not acquire new nullability diagnostics solely from this API.

RPF retains the supplied type values, including explicit null. An unset return or expression type is null. Preserving these values is the cleanroom interpretation of the public constructor/property contracts; native Windows comparison of unspecified legacy/null behavior remains outstanding. This change adds return-type metadata only. It does not complete the XAML parser or add annotations to every existing markup extension.

The [C# validation fixtures](../validation/MarkupReturnType/README.md) cover inherited and replacement metadata, component-model lookup, nullable source compatibility, exact obsolete messages, and invalid attribute usage. [Recorded evidence](validation/markup-extension-return-type/README.md) includes an unchanged genuine WPF-reference caller executing against the RPF assembly on Linux. Native Windows and macOS execution is unverified.

The [current composition record](validation/markup-extension-return-type-current/README.md)
adds actual RPF SDK admission of the same caller, separately from the older
explicit-reference source fixture, and preserves the exact execution epoch.
