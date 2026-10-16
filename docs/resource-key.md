# Resource keys

`System.Windows.ResourceKey` is the abstract base for objects that act as resource keys. It derives from `System.Windows.Markup.MarkupExtension`, has a protected parameterless constructor, and is marked with `MarkupExtensionReturnType(typeof(ResourceKey))`. A derived key must implement the getter-only `Assembly` property.

```csharp
using System.Reflection;
using System.Windows;

public sealed class ExampleResourceKey : ResourceKey
{
    public override Assembly Assembly => typeof(ExampleResourceKey).Assembly;
}
```

The base `ProvideValue(IServiceProvider)` implementation returns the same key instance. It does not inspect the provider or evaluate `Assembly`; callers can therefore pass a null provider to this base implementation. A derived class may override this virtual method and provide different behavior.

The canonical public/protected declaration comparison covers type flags, base type, custom attribute constructor and payload, constructor visibility, property and method signatures, parameter names, effective nullable metadata, interfaces, and the complete declared member set. The behavior check uses a public typed subclass compiled against the canonical WindowsDesktop 10.0.13 reference assemblies. Against both null and a provider whose `GetService` throws, `ProvideValue` returned the exact same object, raised no provider error, and did not invoke the subclass's observable `Assembly` getter. The unchanged caller was also run in an isolated context with the official managed WindowsDesktop 10.0.12 runtime.

This documents the abstract base class contract and behavior only. It does not establish behavior for `ComponentResourceKey`, concrete resource-key types, resource dictionary lookup, XAML resource loading, compiler support, or native Windows/macOS WPF.

[Validation details and retained evidence](../validation/ResourceKeyParity/README.md) record the focused results and reproduction inputs. The independent root run passed all **3 focused tests**. Its shared unfiltered actual-DLL coverage gate reported **2/2 executable lines (100%)** and **0/0 branches (N/A)** for the complete [ResourceKey source](../src/RPF.PresentationFramework/ResourceKey.cs). The run's restoration record reports both `restored` and `manifestUnchanged` as true.
