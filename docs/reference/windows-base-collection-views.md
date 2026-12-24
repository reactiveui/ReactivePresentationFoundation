# WindowsBase: collection view members

[Docs](../README.md) > [API reference](README.md) > WindowsBase collection view members

These are the full member lists for the main [collection view types](windows-base.md#collection-views-systemcomponentmodel). [Collection views](../data/collection-views.md) teaches them. For members that follow a naming pattern, see [member conventions](member-conventions.md).

## Members by type

<details>
<summary><code>ICollectionView</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanFilter` | property | `bool (get only)` | `true` when `Filter` works. |
| `CanGroup` | property | `bool (get only)` | `true` when grouping works. |
| `CanSort` | property | `bool (get only)` | `true` when sorting works. |
| `Culture` | property | `CultureInfo` | The language rules used to sort. |
| `CurrentItem` | property | `object (get only)` | The selected item of the view, or `null`. |
| `CurrentPosition` | property | `int (get only)` | The index of the current item. |
| `Filter` | property | `Predicate<object>` | A function that says which items to show. `null` shows all. |
| `GroupDescriptions` | property | `ObservableCollection<GroupDescription> (get only)` | The grouping rules. |
| `Groups` | property | `ReadOnlyObservableCollection<object> (get only)` | The top-level groups. |
| `IsCurrentAfterLast` | property | `bool (get only)` | `true` when the position is past the last item. |
| `IsCurrentBeforeFirst` | property | `bool (get only)` | `true` when the position is before the first item. |
| `IsEmpty` | property | `bool (get only)` | `true` when no item is shown. |
| `SortDescriptions` | property | `SortDescriptionCollection (get only)` | The sort rules. |
| `SourceCollection` | property | `IEnumerable (get only)` | The list behind the view. |
| `CurrentChanged` | event | `EventHandler` | Raised after the current item changes. |
| `CurrentChanging` | event | `CurrentChangingEventHandler` | Raised before the change, so you can cancel it. |
| `Contains` | method | `(object item) → bool` | `true` when the item is in the view. |
| `DeferRefresh` | method | `() → IDisposable` | Delays refreshes until you dispose the result. |
| `MoveCurrentTo` | method | `(object item) → bool` | Makes an item current. Returns `false` when it is not in the view. |
| `MoveCurrentToFirst` | method | `() → bool` | Makes the first item current. |
| `MoveCurrentToLast` | method | `() → bool` | Makes the last item current. |
| `MoveCurrentToNext` | method | `() → bool` | Moves to the next item. |
| `MoveCurrentToPosition` | method | `(int position) → bool` | Makes the item at an index current. |
| `MoveCurrentToPrevious` | method | `() → bool` | Moves to the previous item. |
| `Refresh` | method | `() → void` | Builds the view again. |

</details>

<details>
<summary><code>ICollectionViewLiveShaping</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanChangeLiveFiltering` | property | `bool (get only)` | `true` when `IsLiveFiltering` can be set. |
| `CanChangeLiveGrouping` | property | `bool (get only)` | `true` when `IsLiveGrouping` can be set. |
| `CanChangeLiveSorting` | property | `bool (get only)` | `true` when `IsLiveSorting` can be set. |
| `IsLiveFiltering` | property | `bool?` | Filters again when a property changes. `null` means unsupported. |
| `IsLiveGrouping` | property | `bool?` | Groups again when a property changes. `null` means unsupported. |
| `IsLiveSorting` | property | `bool?` | Sorts again when a property changes. `null` means unsupported. |
| `LiveFilteringProperties` | property | `ObservableCollection<string> (get only)` | The property names that trigger filtering. |
| `LiveGroupingProperties` | property | `ObservableCollection<string> (get only)` | The property names that trigger grouping. |
| `LiveSortingProperties` | property | `ObservableCollection<string> (get only)` | The property names that trigger sorting. |

</details>

<details>
<summary><code>IEditableCollectionView</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanAddNew` | property | `bool (get only)` | `true` when `AddNew` works. |
| `CanCancelEdit` | property | `bool (get only)` | `true` when the edit can be undone. |
| `CanRemove` | property | `bool (get only)` | `true` when items can be removed. |
| `CurrentAddItem` | property | `object (get only)` | The item being added, or `null`. |
| `CurrentEditItem` | property | `object (get only)` | The item being edited, or `null`. |
| `IsAddingNew` | property | `bool (get only)` | `true` during an add. |
| `IsEditingItem` | property | `bool (get only)` | `true` during an edit. |
| `NewItemPlaceholderPosition` | property | `NewItemPlaceholderPosition` | Where the empty new row is shown. |
| `AddNew` | method | `() → object` | Starts an add and returns the new item. |
| `CancelEdit` | method | `() → void` | Undoes the edit. |
| `CancelNew` | method | `() → void` | Drops the item being added. |
| `CommitEdit` | method | `() → void` | Saves the edit. |
| `CommitNew` | method | `() → void` | Keeps the item being added. |
| `EditItem` | method | `(object item) → void` | Starts an edit of an item. |
| `Remove` | method | `(object item) → void` | Removes an item. |
| `RemoveAt` | method | `(int index) → void` | Removes the item at a view index. |

</details>

<details>
<summary><code>GroupDescription</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CustomSort` | property | `IComparer` | Your comparer for group names. Setting it clears `SortDescriptions`. |
| `GroupNames` | property | `ObservableCollection<object> (get only)` | Group names you list yourself. |
| `SortDescriptions` | property | `SortDescriptionCollection (get only)` | Sort rules for the groups. |
| `PropertyChanged` | protected event | `PropertyChangedEventHandler` | Raised when a setting changes. |
| `GroupNameFromItem` | method | `(object item, int level, CultureInfo culture) → object` | Override to return the group name of an item. |
| `NamesMatch` | method | `(object groupName, object itemName) → bool` | Compares two group names. Override it for your own rules. |
| `ShouldSerializeGroupNames` | method | `() → bool` | `true` when names are listed. A saver calls it. |
| `ShouldSerializeSortDescriptions` | method | `() → bool` | `true` when sort rules exist. A saver calls it. |

</details>

<details>
<summary><code>SortDescription</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Direction` | property | `ListSortDirection` | `Ascending` or `Descending`. |
| `IsSealed` | property | `bool (get only)` | `true` once the rule is used and can no longer change. |
| `PropertyName` | property | `string` | The property to sort by. |

</details>

## See also

- [WindowsBase reference](windows-base.md)
- [Collection views](../data/collection-views.md)
