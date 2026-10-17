# Initializing-new-item event arguments

`System.Windows.Controls.InitializingNewItemEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its public constructor takes one `object` parameter named `newItem`; there is no parameterless constructor.

`NewItem` has a public getter and no setter. It returns the constructor argument unchanged, including null, an ordinary user-defined object, or an already boxed value. Repeated reads preserve reference identity. This class does not create, validate, convert, initialize, or add an item to a collection.

```csharp
var item = new OrderDraft();
var args = new System.Windows.Controls.InitializingNewItemEventArgs(newItem: item);
bool sameItem = ReferenceEquals(item, args.NewItem); // true
var emptyArgs = new System.Windows.Controls.InitializingNewItemEventArgs(null);
bool isNull = emptyArgs.NewItem is null; // true

class OrderDraft { }
```

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/InitializingNewItemEventArgsParityV1413/Guidance/InitializingNewItemEventArgs.cs.txt), with its retained license in the same Guidance directory. It uses oblivious nullable annotations and an explicit property getter to preserve the canonical public accessor metadata without compiler-generated accessor attributes.

The [validation harness](../validation/InitializingNewItemEventArgsParityV1413/README.md) targets .NET 10.0.13. Its metadata comparison uses genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, and its caller is compiled against those reference assemblies before execution against the candidate implementation. 6 focused cases passed; whole-file executable coverage was 4/4 lines (100%). There were zero executable branch outcomes, so branch coverage is N/A. Raw metadata equality and 65 leaf mutation rejections passed. The genuine-reference caller passed on actual .NET 10.0.13. See the [accepted evidence record](validation/document-data-contracts-2026-10-17/README.md).

This scope covers the standalone event-data primitive only. It does not establish DataGrid `InitializingNewItem` event integration, a DataGrid item-initialization engine, item insertion, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
