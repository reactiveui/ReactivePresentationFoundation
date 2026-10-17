# Adding-new-item event arguments

`System.Windows.Controls.AddingNewItemEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. It is publicly constructible with no arguments, and `NewItem` initially returns null. The implicit public parameterless constructor preserves the canonical constructor API.

`NewItem` has public get and set accessors. It stores and returns any supplied object unchanged, including null, an ordinary user-defined object, or an already boxed value. Assignments preserve reference identity; this class does not create, validate, convert, or add an item to a collection.

```csharp
var item = new OrderDraft();
var args = new System.Windows.Controls.AddingNewItemEventArgs();
args.NewItem = item;
bool sameItem = ReferenceEquals(item, args.NewItem); // true
args.NewItem = null;

class OrderDraft { }
```

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/AddingNewItemEventArgsParityV1376/Guidance/AddingNewItemEventArgs.cs.txt), with its retained license and source pins in the same Guidance directory. It uses oblivious nullable annotations and explicit property accessors to preserve the canonical public accessor metadata without compiler-generated accessor attributes.

The [2026-10-17 data-contract evidence seal](validation/data-contracts-2026-10-17/README.md) records the supporting acceptance evidence. Six focused tests passed on .NET 10.0.13, and a caller compiled against Microsoft.WindowsDesktop.App.Ref 10.0.13 passed against the candidate implementation. Raw and semantic public/protected metadata match that reference, with 111 leaf mutation controls rejected. The strict framework-fifth build reported zero warnings/errors, and PDB/source verification covered 1,061 source documents. Whole-class coverage evidence is recorded in the shared seal.

This acceptance covers the event-data primitive only. It does not establish DataGrid `AddingNewItem` event integration, item insertion, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
