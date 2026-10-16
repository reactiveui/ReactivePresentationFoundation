# XamlDesignerSerializationManager and XamlWriterMode

`System.Windows.Markup.XamlDesignerSerializationManager` is a public `System.Xaml`-style serialization context in `PresentationFramework`. It derives from `ServiceProviders` in the repository's WindowsBase implementation and implements `IServiceProvider`. Its constructor accepts an `XmlWriter` (including `null`); the `XamlWriterMode` property controls whether the writer emits expression or value output.

```csharp
public class XamlDesignerSerializationManager : ServiceProviders, IServiceProvider
{
    public XamlDesignerSerializationManager(XmlWriter xmlWriter);
    public XamlWriterMode XamlWriterMode { get; set; }
}

public enum XamlWriterMode
{
    Expression = 0,
    Value = 1
}
```

The property defaults to `Value`. Assigning either defined enum member succeeds. Assigning any tested undefined integer, including negative values and the integer extremes, throws `InvalidEnumArgumentException` with parameter name `value` and leaves the previous mode unchanged. A derived manager retains the same property behavior.

The constructor accepts and internally retains its writer, but exposes no public writer property. That retained writer is separate from the inherited service-provider map, which begins empty: construction does not automatically register the writer or the manager itself. After explicitly registering an `XmlWriter`, a consumer can retrieve it from the manager and write XML. Registering a second distinct writer for the same service type fails with `ArgumentException` and parameter name `serviceType`; the original registered writer remains available.

## Evidence and scope

The accepted independent root run is in [`validation/XamlDesignerSerializationManagerParity/records/root-v25`](../validation/XamlDesignerSerializationManagerParity/records/root-v25/). Its genuine public oracle and candidate agree across all 33 canonical caller rows. Selected public/protected declarations also match completely, including constructor-aware metadata, member flags and names, defaults, modifiers, and recursive nullable metadata. The only normalization is the inherited base type's assembly owner: the RPF WindowsBase implementation owner is compared to the canonical WindowsBase owner while the raw metadata is retained.

The focused gate reports 7/7 executable lines and 4/4 branches (100%) for the manager source. The declaration-only `XamlWriterMode` enum has zero method definitions and zero sequence points, so executable coverage does not apply to it. The run verified runtime assembly paths and MVIDs for all seven loaded assemblies. Its restoration record confirms that all 54 actor, runner, and canonical-caller inputs were restored byte-identically.

This evidence covers the manager's own public contract and inherited service-provider behavior exercised by the canonical caller. It does not establish the full `XamlWriter` pipeline or complete serialization behavior.

The strict product-build logs are retained as compressed files under `validation/XamlDesignerSerializationManagerParity/records/product-build/`: [PresentationFramework retry](../validation/XamlDesignerSerializationManagerParity/records/product-build/RPF.PresentationFramework-retry-build.log.gz) (48.20 seconds), [PresentationCore](../validation/XamlDesignerSerializationManagerParity/records/product-build/RPF.PresentationCore-build.log.gz) (22.53 seconds), [WindowsBase](../validation/XamlDesignerSerializationManagerParity/records/product-build/RPF.WindowsBase-build.log.gz) (15.05 seconds), and [WindowsBase facade](../validation/XamlDesignerSerializationManagerParity/records/product-build/RPF.WindowsBase.Facade-build.log.gz) (5.61 seconds). All four final builds succeeded with zero warnings and errors. The initial PresentationFramework analyzer failure is also preserved in [its compressed log](../validation/XamlDesignerSerializationManagerParity/records/product-build/initial-pf-analyzer-failure.log.gz); the retry is the accepted build record.

The manager implementation resides in `RPF.PresentationFramework`; the mode enum is declared with it. The details and retained validation results are documented in the [focused validation guide](../validation/XamlDesignerSerializationManagerParity/README.md).
