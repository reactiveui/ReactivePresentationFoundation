# ICollectionView interface

`System.ComponentModel.ICollectionView` is available through the WindowsBase facade. Application code can implement the interface and consume its filtering, sorting, grouping and current-item members with ordinary WPF source.

```csharp
using System.ComponentModel;

static bool SelectItem(ICollectionView view, object item)
{
    using (view.DeferRefresh())
    {
        view.Filter = candidate => candidate is not null;
    }

    return view.MoveCurrentTo(item: item);
}
```

The application supplies `view`. Its implementation decides how filtering, currency, refresh and deferral work. The interface inherits `IEnumerable` and `INotifyCollectionChanged`; it does not require `INotifyPropertyChanged`. It exposes the existing `SortDescriptionCollection`, `GroupDescription` and `CurrentChangingEventHandler` contracts. Public reference positions retain WPF's nullable-oblivious annotations.

This declaration does not supply RPF's `CollectionView` engine, implicit default views, `CollectionViewSource`, slash/current-item binding paths, selector synchronization or a canonical `ItemCollection` base. Existing explicit-source binding and items-source behavior remains governed by those APIs.

Validation uses an unchanged genuine-reference caller and actual RPF SDK caller, an application-owned explicit implementer exercising every member and both inherited interfaces, exact public metadata/forwarding checks, and four focused contract tests. No product storage, method body or default interface implementation is added, so no interface engine performance or lifetime claim is made. Native Windows/macOS validation remains pending.
