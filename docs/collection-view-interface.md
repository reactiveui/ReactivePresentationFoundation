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

The interface declaration remains independently implementable; the portable presentation stack now supplies the concrete `CollectionView` engine, stable implicit default views, `CollectionViewSource`, slash/current-item binding paths, selector synchronization and the canonical `ItemCollection` surface. A `CollectionViewSource` used as a binding source supplies its `View` by default and follows view replacement; `BindsDirectlyToSource=True` opts into addressing the source object itself. Resource-inherited `CollectionViewSource.Source` bindings also follow their owning element's data context, including sources in composed resource dictionaries.

The interface contract validation still uses an unchanged genuine-reference caller and actual RPF SDK caller, an application-owned explicit implementer exercising every member and both inherited interfaces, exact public metadata/forwarding checks, and four focused contract tests. The concrete master-detail behavior is separately validated with unchanged application sources on Windows WPF, Windows Portable RPF, WSL2 X11/XWayland and WSL2 native Wayland; see the [2026-10-19 evidence](validation/collection-view-master-detail-2026-10-19/README.md). That evidence proves deterministic collection, currency, binding and rendered-state parity, but does not claim physical Linux keyboard/pointer input or execution on an external native Linux desktop.
