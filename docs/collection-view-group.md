# CollectionViewGroup

`System.Windows.Data.CollectionViewGroup` is the base contract for a named group
inside a collection view. It stores the supplied name as-is, exposes the group's
items through a stable read-only observable collection, and lets derived grouping
implementations mutate those items and maintain the leaf-item count.

```csharp
using System.Windows.Data;

public sealed class RegionGroup(object name) : CollectionViewGroup(name)
{
    public override bool IsBottomLevel => true;

    public void Add(object item) => ProtectedItems.Add(item);
    public void SetLeafCount(int count) => ProtectedItemCount = count;
}
```

`Name` preserves object identity and does not compare or convert the value.
`Items` returns the same `ReadOnlyObservableCollection<object>` instance for the
life of the group. Its collection changes follow the protected mutable
`ProtectedItems` collection; callers cannot add or replace entries through
`Items`. `ItemCount` is independent of collection size and represents the number
of leaf items, so subclasses set it through `ProtectedItemCount`. The setter
accepts negative and repeated values and raises `PropertyChanged` for
`ItemCount` on every assignment.

`CollectionViewGroup` implements `INotifyPropertyChanged`. Interface subscriptions
are forwarded through the protected virtual `PropertyChanged` event, allowing a
derived group to observe or customize add/remove behavior. `OnPropertyChanged`
is virtual and dispatches the supplied event arguments through that event. It
accepts null event arguments; subscribed handlers receive null. With no
subscribers, notification is a no-op.

This class supplies the group data and notification contract only. It is
abstract, requires subclasses to define `IsBottomLevel`, and does not implement
a collection-view grouping engine. The implementation is in
[`CollectionViewGroup.cs`](../src/RPF.PresentationFramework/Data/CollectionViewGroup.cs).
Its complete runtime and metadata parity evidence is in
[the validation record](../validation/CollectionViewGroupParity/README.md).
