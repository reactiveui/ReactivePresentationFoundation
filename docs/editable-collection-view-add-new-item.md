# IEditableCollectionViewAddNewItem

`System.ComponentModel.IEditableCollectionViewAddNewItem` extends `IEditableCollectionView` with a contract for adding an item supplied by the caller:

```csharp
public interface IEditableCollectionViewAddNewItem : IEditableCollectionView
{
    bool CanAddNewItem { get; }
    object AddNewItem(object newItem);
}
```

The interface is defined directly by the `WindowsBase` facade in `src/RPF.WindowsBase.Facade/IEditableCollectionViewAddNewItem.cs`. Its base is the real `System.ComponentModel.IEditableCollectionView` interface, so an implementation must also provide that interface's editing, removal, and add-transaction members. The additional declaration contains one read-only property and one method; the property getter and method are abstract and have no executable production bodies.

`CanAddNewItem` reports whether the implementing view supports adding a caller-supplied item. `AddNewItem` accepts the item, begins an add transaction, and returns the added item according to the implementing view's behavior. The inherited `CommitNew` and `CancelNew` members provide the contract for completing or canceling that transaction. This declaration supplies no collection storage, insertion logic, transaction state, or concrete editable view.

For example, a caller that already has an implementing view can use the inherited transaction contract:

```csharp
using System.ComponentModel;

static object AddAndCommit(IEditableCollectionViewAddNewItem view, object item)
{
    if (!view.CanAddNewItem)
        throw new System.InvalidOperationException("The view cannot add a supplied item.");

    object addedItem = view.AddNewItem(item);
    view.CommitNew();
    return addedItem;
}
```

The example depends on a consumer-supplied implementation. The interface declaration itself does not enforce capability checks, define rejection exceptions, guarantee argument/result identity, or implement rollback. Its `object` parameter and return type use the reference contract's oblivious nullability; this does not establish that a particular view accepts null.

## Validation scope

The retained authority is dotnet/wpf v10.0.0 source and genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 `WindowsBase` metadata. The validation harness is in `validation/EditableCollectionViewAddNewItemContractParityV1785`. Exact raw metadata comparison passed, with 75 leaf mutations and 45 cardinality mutations rejected. The additional exact PE comparison and controls passed, rejecting 75 leaf mutations and 50 cardinality mutations. The checks confirm the direct defining assembly, real inherited interface, two abstract methods with RVA zero, one property, and raw method signatures.

An unchanged caller compiled against the genuine SDK passed against the actual product closure, and all five negative closure controls passed. The caller's private consumer implements the inherited interface; its demonstrated acceptance and rejection policies belong to that consumer. A separate genuine-SDK negative compilation with an incorrect `AddNewItem` signature failed with CS0535 as expected. The strict root build passed with zero warnings and zero errors. See the [joint validation record](validation/collection-view-contracts-2026-10-18/README.md) for retained evidence and closure sealing.

Executable production coverage is **N/A** because this interface has zero executable production bodies; a 100% execution-coverage claim would not apply. This addition establishes the interface contract only and makes no claim of production collection-view functionality or full WPF editing behavior.
