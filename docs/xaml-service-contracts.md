# XAML type and root-object services

RPF supplies the canonical `System.Windows.Markup.IXamlTypeResolver` and `System.Xaml.IRootObjectProvider` interfaces in System.Xaml. Existing `IProvideValueTarget` and `IUriContext` retain their WPF contracts. Ordinary implementations and custom markup extensions can use these interfaces without changing their WPF source.

A markup consumer supplies its service context through `IServiceProvider`. A custom extension can obtain a resolver and the current root:

```csharp
public override object ProvideValue(IServiceProvider serviceProvider)
{
    var resolver = serviceProvider.GetService(typeof(IXamlTypeResolver))
        as IXamlTypeResolver ?? throw new InvalidOperationException("A resolver is required.");
    var root = serviceProvider.GetService(typeof(System.Xaml.IRootObjectProvider))
        as System.Xaml.IRootObjectProvider ?? throw new InvalidOperationException("A root is required.");
    Type resolved = resolver.Resolve(qualifiedTypeName: "local:Root");
    return root.RootObject;
}
```

The provider controls its namespace mappings and root identity. These plain CLR service interfaces add no dispatcher ownership, storage or caching policy. Their public reference-type positions preserve WPF's legacy nullable metadata, so nullable forwarding code continues to compile with warnings treated as errors.

The [runnable validation example](../validation/XamlServiceContracts/README.md) includes a real user provider and `MarkupExtension` subclass that exchange all four services. It verifies resolver input, root/target/property identities and URI context. The unchanged example compiles against genuine WPF references and RPF, and its genuine-reference binary runs through RPF's compatibility host. Additional checks cover a physical worker thread and provider/extension lifetime.

RPF's current compiler lowers supported `x:Type` literals separately into generated `typeof(...)` code. This feature supplies the public service boundaries; it does not add a framework-owned runtime XAML reader or namespace-map provider. Subsequent deliveries add [TypeExtension state, resolver and descriptor behavior](type-extension.md) and [namespace declaration/resolver contracts](xaml-namespaces.md). These consumers and service interfaces do not establish framework-owned runtime service production.

Validation uses .NET10 on Linux, selected public WPF10.0.13 metadata and the full available managed regression suite. Native Windows and macOS execution remains pending. No extra migration API or façade forwarding is required for these System.Xaml contracts.
