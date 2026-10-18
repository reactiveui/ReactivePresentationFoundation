# IReceiveMarkupExtension compatibility contract

`System.Windows.Markup.IReceiveMarkupExtension` is a deprecated compatibility interface, declared directly in the canonical `WindowsBase` assembly by `RPF.WindowsBase.Facade`. It has exactly one declared abstract method and three parameters:

```csharp
[Obsolete("IReceiveMarkupExtension has been deprecated. This interface is no longer in use.")]
public interface IReceiveMarkupExtension
{
    void ReceiveMarkupExtension(string property, MarkupExtension markupExtension, IServiceProvider serviceProvider);
}
```

The interface has no inherited interfaces, constructors, fields, properties, events or executable method body. `MarkupExtension` is the existing `System.Windows.Markup.MarkupExtension` owned by `System.Xaml`; the exact reference metadata identifies `IServiceProvider`'s owner as `System.ComponentModel`, version `10.0.0.0`, public key token `b03f5f7f11d50a3a`. This is a direct declaration, not a type forwarder. The parameter names, order and types are part of the compatibility contract. All three parameters retain the genuine reference's nullable-oblivious (`Unknown`) metadata; the declaration supplies no runtime null policy.

Retain this interface only where existing consumers require compatibility with its legacy contract. It is obsolete and is not recommended for new code. The exact obsolete message above is preserved from Microsoft.WindowsDesktop.App.Ref 10.0.13.

This addition supplies the interface declaration only. It does not connect `IReceiveMarkupExtension` to a XAML parser or writer, invoke `ProvideValue`, retrieve services, assign properties, or introduce a receiver engine. The separate [XAML markup-extension receiver guide](xaml-markup-receiver.md) describes the existing `SetMarkupExtensionHandler` path; its evidence does not establish integration of this obsolete interface.

The [contract fixture](../validation/ReceiveMarkupExtensionContractParityV1857/README.md) retains public WPF source and its MIT license, genuine 10.0.13 unfiltered reference metadata, provenance and hashes, and the frozen declaration worklist row. Root verification recorded a strict product build with zero warnings and zero errors; raw candidate/reference metadata comparison passed all 56 leaf checks and 34 array-cardinality checks. Exact PE checks passed for both official and candidate assemblies, confirming the direct canonical owner, signature, prerequisite owners and zero executable production method bodies. Fifteen named negative metadata controls failed as required, and the whitespace positive control passed.

The genuine-SDK caller compiled against the official references and its unchanged binary passed candidate host execution, checking direct consumer interface dispatch and null forwarding without invoking extension or service-provider methods. An incomplete implementation failed compilation with CS0535. Fifteen separate damaged-closure cases were rejected before dispatch; the pristine guard passed and its DLL/PDB hashes remained unchanged. This does not exercise runtime XAML dispatch or execute genuine Windows WPF. The [retained evidence](validation/receive-markup-extension-2026-10-18/README.md) binds these results to the frozen source and physical assemblies.

The declaration has zero executable product IL, confirmed by the PE checks: the sole method is abstract with RVA zero and no executable body. Line and branch coverage are not applicable. These results establish this interface's declaration contract and the bounded consumer scenario above; they do not establish broader WPF parity.
