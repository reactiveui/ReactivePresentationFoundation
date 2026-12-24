# System.Windows.Data and System.ComponentModel

[Docs](../README.md) > [API reference](README.md) > System.Windows.Data and System.ComponentModel

`System.Windows.Data` holds the types for data binding, collection views and data providers. `System.ComponentModel` in this assembly holds one design-time helper. Start with [data binding](../data/data-binding.md). For naming patterns, see [member conventions](member-conventions.md).

## Bindings



| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BindingBase` | class | Is the base of all binding types. | `StringFormat`, `FallbackValue`, `TargetNullValue`, `Delay`, `BindingGroupName` |
| `Binding` | class | Links a target property to one source value. | `Path`, `Source`, `ElementName`, `RelativeSource`, `Mode`, `Converter`, `UpdateSourceTrigger`, `DoNothing` |
| `MultiBinding` | class | Builds one target value from several bindings. | `Bindings`, `Converter`, `ConverterParameter`, `Mode` |
| `PriorityBinding` | class | Uses the first binding in a list that can supply a value. | `Bindings` |
| `RelativeSource` | class | Picks a source relative to the target element. | `Mode`, `Self`, `TemplatedParent`, `PreviousData`, `AncestorType`, `AncestorLevel` |
| `RelativeSourceMode` | enum | Names the kind of relative source. | Values: `PreviousData`, `TemplatedParent`, `Self`, `FindAncestor` |
| `BindingMode` | enum | Says which way values flow. | Values: `TwoWay`, `OneWay`, `OneTime`, `OneWayToSource`, `Default` |
| `UpdateSourceTrigger` | enum | Says when a changed target value is saved to the source. | Values: `Default`, `PropertyChanged`, `LostFocus`, `Explicit` |
| `BindingOperations` | class | Creates, reads and removes bindings from code. | `SetBinding`, `ClearBinding`, `GetBindingExpression`, `IsDataBound`, `EnableCollectionSynchronization` |

<details>
<summary><code>BindingBase</code> members: shared by every binding type</summary>

Setting `StringFormat`, `FallbackValue`, `TargetNullValue`, `Delay` or `BindingGroupName` throws `InvalidOperationException` after the binding is in use.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StringFormat` | property | `string` | A format string applied to the value. Default `null`. |
| `FallbackValue` | property | `object` | Shown when the source gives no value. Default `DependencyProperty.UnsetValue`. |
| `TargetNullValue` | property | `object` | Shown when the source value is `null`. Default `DependencyProperty.UnsetValue`. |
| `Delay` | property | `int` | Milliseconds to wait before writing to the source. Default `0`. A negative value throws `ArgumentOutOfRangeException`. |
| `BindingGroupName` | property | `string` | The group this binding joins. Default empty. |

</details>

<details>
<summary><code>Binding</code> members</summary>

A setter throws `InvalidOperationException` after the binding is in use. A `null` argument to a static method throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Path` | property | `PropertyPath` | Which property of the source to read. An empty path means the source itself. |
| `Source` | property | `object?` | An explicit source object. Throws `InvalidOperationException` if `ElementName` or `RelativeSource` is already set. |
| `ElementName` | property | `string?` | The `x:Name` of the source element. The same conflict rule applies. |
| `RelativeSource` | property | `RelativeSource?` | A source found relative to the target. The same conflict rule applies. |
| `BindsDirectlyToSource` | property | `bool` | Binds to a `CollectionViewSource` itself, not to its view. Default `false`. |
| `Mode` | property | `BindingMode` | The direction of updates. Default `Default`. |
| `UpdateSourceTrigger` | property | `UpdateSourceTrigger` | When edits are written back. Default `Default`. |
| `Converter` | property | `IValueConverter?` | Changes the value on the way through. Default `null`. |
| `ConverterParameter` | property | `object?` | An extra value for the converter. |
| `ConverterCulture` | property | `CultureInfo?` | The culture for the converter. |
| `IsAsync` | property | `bool` | Reads the source on a background thread. Default `false`. |
| `AsyncState` | property | `object?` | A value given to an asynchronous data source. |
| `XPath` | property | `string?` | The query for an XML source. |
| `ValidationRules` | property | `Collection<ValidationRule>`, get only | Your own checks on values going to the source. Starts empty. |
| `ValidatesOnExceptions` | property | `bool` | Turns a setter exception into a validation error. Default `false`. |
| `ValidatesOnDataErrors` | property | `bool` | Reads `IDataErrorInfo` after a write. Default `false`. |
| `ValidatesOnNotifyDataErrors` | property | `bool` | Watches `INotifyDataErrorInfo`. Default `true`. |
| `UpdateSourceExceptionFilter` | property | `UpdateSourceExceptionFilterCallback?` | Your function that turns a write error into error content. |
| `NotifyOnSourceUpdated` | property | `bool` | Raises `SourceUpdated`. Default `false`. |
| `NotifyOnTargetUpdated` | property | `bool` | Raises `TargetUpdated`. Default `false`. |
| `NotifyOnValidationError` | property | `bool` | Raises `Validation.Error`. Default `false`. |
| `DoNothing` | field | `static object` | Return this from a converter to leave the value alone. |
| `IndexerName` | field | `string` | The property name `Item[]` that a source raises when an indexer changes. |
| `AddSourceUpdatedHandler`, `RemoveSourceUpdatedHandler` | method | `static void (DependencyObject element, EventHandler<DataTransferEventArgs> handler)` | Add or remove a handler for `SourceUpdatedEvent`. An element that cannot take handlers throws `ArgumentException`. |
| `AddTargetUpdatedHandler`, `RemoveTargetUpdatedHandler` | method | `static void (DependencyObject element, EventHandler<DataTransferEventArgs> handler)` | The same for `TargetUpdatedEvent`, and it throws `ArgumentException` for the same elements. |
| `GetXmlNamespaceManager`, `SetXmlNamespaceManager` | method | `GetXmlNamespaceManager`: `static XmlNamespaceManager? (DependencyObject target)`<br>`SetXmlNamespaceManager`: `static void (DependencyObject target, XmlNamespaceManager? value)` | Read or set the XML prefixes of an element, held in `XmlNamespaceManagerProperty`. |

</details>

<details>
<summary><code>MultiBinding</code> members</summary>

A setter throws `InvalidOperationException` after the binding is in use.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Bindings` | property | `Collection<BindingBase>`, get only | The child bindings, in order. Only `Binding` objects are allowed. |
| `Converter` | property | `IMultiValueConverter?` | Combines the child values into one. |
| `ConverterParameter` | property | `object?` | An extra value for the converter. |
| `ConverterCulture` | property | `CultureInfo?` | The culture for the converter. |
| `Mode` | property | `BindingMode` | The direction of updates. Default `Default`. |
| `UpdateSourceTrigger` | property | `UpdateSourceTrigger` | When edits are written back. |
| `ValidationRules` | property | `Collection<ValidationRule>`, get only | Your own checks on values going to the sources. Starts empty. |
| `ValidatesOnExceptions` | property | `bool` | Turns a setter exception into a validation error. Default `false`. |
| `ValidatesOnDataErrors` | property | `bool` | Reads `IDataErrorInfo` after a write. Default `false`. |
| `ValidatesOnNotifyDataErrors` | property | `bool` | Watches `INotifyDataErrorInfo`. Default `true`. |
| `UpdateSourceExceptionFilter` | property | `UpdateSourceExceptionFilterCallback?` | Your function that turns a write error into error content. |
| `NotifyOnSourceUpdated` | property | `bool` | Raises `SourceUpdated`. Default `false`. |
| `NotifyOnTargetUpdated` | property | `bool` | Raises `TargetUpdated`. Default `false`. |
| `NotifyOnValidationError` | property | `bool` | Raises `Validation.Error`. Default `false`. |

</details>

<details>
<summary><code>BindingOperations</code> members</summary>

Every member is static. A `null` argument throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SetBinding` | method | `static BindingExpressionBase (DependencyObject target, DependencyProperty dp, BindingBase binding)`<br>`static BindingExpression (FrameworkElement target, string property, Binding binding)` | Binds a property. A two-way binding with an empty path on a non-element target throws `InvalidOperationException`. A custom binding class on such a target throws `NotSupportedException`. |
| `ClearBinding` | method | `static void (DependencyObject target, DependencyProperty dp)` | Removes the binding from a property. |
| `ClearAllBindings` | method | `static void (DependencyObject target)` | Removes every binding from an object. |
| `IsDataBound` | method | `static bool (DependencyObject target, DependencyProperty dp)` | Says whether a property is bound. |
| `GetBinding` | method | `static Binding? (DependencyObject target, DependencyProperty dp)` | The `Binding` of a property, or `null`. |
| `GetBindingBase` | method | `static BindingBase? (DependencyObject target, DependencyProperty dp)` | The binding of any type, or `null`. |
| `GetMultiBinding` | method | `static MultiBinding? (DependencyObject target, DependencyProperty dp)` | The `MultiBinding`, or `null`. |
| `GetPriorityBinding` | method | `static PriorityBinding (DependencyObject target, DependencyProperty dp)` | The `PriorityBinding`, or `null`. |
| `GetBindingExpression` | method | `static BindingExpression? (DependencyObject target, DependencyProperty dp)` | The live `Binding` link, or `null`. |
| `GetBindingExpressionBase` | method | `static BindingExpressionBase? (DependencyObject target, DependencyProperty dp)` | The live link of any type, or `null`. |
| `GetMultiBindingExpression` | method | `static MultiBindingExpression? (DependencyObject target, DependencyProperty dp)` | The live `MultiBinding` link, or `null`. |
| `GetPriorityBindingExpression` | method | `static PriorityBindingExpression (DependencyObject target, DependencyProperty dp)` | The live `PriorityBinding` link, or `null`. |
| `GetSourceUpdatingBindings` | method | `static ReadOnlyCollection<BindingExpressionBase> (DependencyObject root)` | Bindings under an object that have unsaved edits or errors. |
| `GetSourceUpdatingBindingGroups` | method | `static ReadOnlyCollection<BindingGroup> (DependencyObject root)` | Binding groups under an object with unsaved edits or errors. |
| `EnableCollectionSynchronization` | method | `static void (IEnumerable collection, object lockObject)`<br>`static void (IEnumerable collection, object context, CollectionSynchronizationCallback synchronizationCallback)` | Registers a lock or callback for a list changed on other threads. |
| `DisableCollectionSynchronization` | method | `static void (IEnumerable collection)` | Removes that registration. |
| `AccessCollection` | method | `static void (IEnumerable collection, Action accessMethod, bool writeAccess)` | Runs your action under the registered lock or callback. |
| `CollectionRegistering` | event | `static EventHandler<CollectionRegisteringEventArgs>` | Raised when this thread first binds a list. |
| `CollectionViewRegistering` | event | `static EventHandler<CollectionViewRegisteringEventArgs>` | Raised when a new view is made on this thread. |
| `DisconnectedSource` | property | `static object`, get only | The marker object shown when a source is gone. |

</details>

See [binding sources](../data/binding-sources.md) and [multi and priority bindings](../data/multi-and-priority-bindings.md). RPF also has [compiled bindings](../data/compiled-bindings.md), which check paths when you build.

<details>
<summary><code>RelativeSource</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RelativeSource` | constructor | `()`<br>`(RelativeSourceMode mode)`<br>`(RelativeSourceMode mode, Type ancestorType, int ancestorLevel)` | Throws `ArgumentException` for a `mode` that is not a defined value. |
| `Mode` | property | `RelativeSourceMode` | Throws `ArgumentException` for an undefined value, and `InvalidOperationException` when you change a mode that is already set. |

</details>

> [!WARNING]
> **Watch out: only `Binding` children.** A `MultiBinding` accepts only `Binding` objects in `Bindings`. Other binding types throw `NotSupportedException`.

## Binding expressions

Use a [binding expression](../data/data-binding.md) to read errors or to copy a value now. See [debugging bindings](../data/debugging-bindings.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BindingExpressionBase` | class | Is the base of the live links. | `UpdateSource`, `UpdateTarget`, `Status`, `HasError`, `IsDirty`, `ValidationError` |
| `BindingExpression` | class | Is the live link of a `Binding`. | `DataItem`, `ResolvedSource`, `ResolvedSourcePropertyName`, `ParentBinding`, `Refresh` |
| `MultiBindingExpression` | class | Is the live link of a `MultiBinding`. | `BindingExpressions`, `ParentMultiBinding` |
| `PriorityBindingExpression` | class | Is the live link of a `PriorityBinding`. | `ActiveBindingExpression`, `BindingExpressions`, `ParentPriorityBinding` |
| `BindingStatus` | enum | Says what state a live link is in. | Values: `Unattached`, `Inactive`, `Active`, `Detached`, `AsyncRequestPending`, `PathError`, `UpdateTargetError`, `UpdateSourceError` |
| `DataTransferEventArgs` | class | Holds the element whose value was copied. | `TargetObject` |
| `DataChangedEventManager` | class | Listens for data source changes without keeping the listener in memory. | `AddHandler`, `RemoveHandler`, `AddListener`, `RemoveListener` (for an `IWeakEventListener`) |

<details>
<summary><code>BindingExpressionBase</code> members</summary>

`UpdateSource` and `UpdateTarget` throw `InvalidOperationException` on a detached expression.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Status` | property | `BindingStatus`, get only | The state of the link. |
| `Target` | property | `DependencyObject`, get only | The object that receives the value. |
| `TargetProperty` | property | `DependencyProperty?`, get only | The property that receives it, or `null` for the RPF string-property form. |
| `ParentBindingBase` | property | `BindingBase`, get only | The binding that made this link. |
| `BindingGroup` | property | `BindingGroup?`, get only | The group that manages this link, or `null`. |
| `UpdateSource` | method | `void ()` | Writes the target value to the source now. |
| `UpdateTarget` | method | `void ()` | Reads the source again now. |
| `ValidateWithoutUpdate` | method | `bool ()` | Runs the checks without writing. Returns whether they passed. |
| `HasError`, `HasValidationError` | property | `bool`, get only | Says whether there is a validation error. |
| `ValidationError` | property | `ValidationError?`, get only | The first current error, or `null`. |
| `ValidationErrors` | property | `ReadOnlyCollection<ValidationError>?`, get only | All current errors, or `null`. |
| `IsDirty` | property | `bool`, get only | The target holds an edit the source has not accepted. |
| `Dispose` | method | `void ()`<br>`protected void (bool disposing)` | Ends the link and its subscriptions. |

</details>

## Converters and validation

See [value converters](../data/value-converters.md) and [validation](../data/validation.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IValueConverter` | interface | Converts one value for a `Binding`. | `Convert`, `ConvertBack` |
| `IMultiValueConverter` | interface | Converts several values for a `MultiBinding`. | `Convert`, `ConvertBack` |
| `ValueConversionAttribute` | class | Documents the source and target types of a converter. | `SourceType`, `TargetType`, `ParameterType` |
| `ValueUnavailableException` | class | Reports that a value could not be read. | Constructor |
| `BindingGroup` | class | Checks and saves several bindings together. | `BeginEdit`, `CommitEdit`, `CancelEdit`, `UpdateSources`, `ValidationRules`, `GetValue` |
| `UpdateSourceExceptionFilterCallback` | delegate | Handles an error thrown while a value is saved. | Takes the binding expression and the exception, and returns an object |

<details>
<summary><code>BindingGroup</code> members</summary>

Members need the UI thread, else `InvalidOperationException`. A `null` argument throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BeginEdit` | method | `void ()` | Starts an edit on every editable item. |
| `CommitEdit` | method | `bool ()` | Checks and writes all values, then ends the edit. Returns `false` on failure. |
| `CancelEdit` | method | `void ()` | Throws away the edit. |
| `UpdateSources` | method | `bool ()` | Checks and writes all values without ending the edit. Throws `InvalidOperationException` if a validation rule returns `null`. |
| `ValidateWithoutUpdate` | method | `bool ()` | Runs the checks without writing. Throws `InvalidOperationException` if a validation rule returns `null`. |
| `ValidationRules` | property | `Collection<ValidationRule>`, get only | Checks over several values together. Starts empty. |
| `BindingExpressions` | property | `Collection<BindingExpressionBase>`, get only | The live links in the group. |
| `Items` | property | `IList`, get only | The source objects in the group. |
| `Name` | property | `string?` | A name that bindings can ask for. Default `null`. |
| `Owner` | property | `DependencyObject?`, get only | The element that the group belongs to. |
| `GetValue` | method | `object? (object item, string propertyName)` | The proposed value for a property. Throws `ValueUnavailableException` if the group has none. |
| `TryGetValue` | method | `bool (object item, string propertyName, out object? value)` | The same, returning `false` instead of throwing. |
| `IsDirty` | property | `bool`, get only | There is an uncommitted edit. |
| `HasValidationError` | property | `bool`, get only | The group or a member has an error. |
| `ValidationErrors` | property | `ReadOnlyCollection<ValidationError>?`, get only | The group errors, or `null`. |
| `NotifyOnValidationError` | property | `bool` | Raises `Validation.Error` for group errors. Default `false`. |
| `CanRestoreValues` | property | `bool`, get only | Every item can undo an edit. |
| `SharesProposedValues` | property | `bool` | Keeps the latest values of rows that scrolled away. Default `false`. |
| `ValidatesOnNotifyDataError` | property | `bool` | Watches item-level `INotifyDataErrorInfo` errors. |

</details>

## Collection views

See [collection views](../data/collection-views.md) and [collections](../data/collections.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CollectionView` | class | Is the base view over a list. | `Filter`, `SortDescriptions`, `GroupDescriptions`, `CurrentItem`, `MoveCurrentToNext`, `Refresh`, `DeferRefresh` |
| `ListCollectionView` | class | Is the view for lists, with editing and custom sorting. | `CustomSort`, `AddNew`, `CommitNew`, `EditItem`, `CommitEdit`, `IsLiveSorting` |
| `BindingListCollectionView` | class | Is the view for lists that implement `IBindingList`. | `CustomFilter`, `AddNew`, `EditItem`, `CommitEdit` |
| `CollectionViewSource` | class | Makes a view from XAML or code. | `Source`, `View`, `SortDescriptions`, `GroupDescriptions`, `Filter`, `GetDefaultView` |
| `CollectionViewGroup` | class | Holds one group of items in a grouped view. | `Name`, `Items`, `ItemCount`, `IsBottomLevel`; a derived group uses the protected `ProtectedItems` and `ProtectedItemCount` |
| `PropertyGroupDescription` | class | Groups items by the value of one property. | `PropertyName`, `Converter`, `StringComparison`, `CompareNameAscending`, `CompareNameDescending` |
| `GroupDescriptionSelectorCallback` | delegate | Picks how to group each level. | Takes a group and a level, and returns a `GroupDescription` |
| `FilterEventArgs` | class | Lets a handler keep or drop one item. | `Item`, `Accepted` |
| `FilterEventHandler` | delegate | Handles `CollectionViewSource.Filter`. | Takes the sender and a `FilterEventArgs` |
| `CompositeCollection` | class | Joins single items and several lists into one list. | `Add`, `Insert`, `Remove`, `Count`, indexer `[int index]`, `CollectionChanged`, `ReceiveWeakEvent` (protected: handles a change in an inner list) |
| `CollectionContainer` | class | Puts a whole list inside a `CompositeCollection`. | `Collection`, `CollectionChanged`, `ReceiveWeakEvent` (protected: receives the change notice of that list) |

<details>
<summary><code>CollectionView</code> members: view and current item</summary>

Calls during a `DeferRefresh` block throw `InvalidOperationException`. A position below -1 or above `Count` throws `ArgumentOutOfRangeException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `SourceCollection` | property | `IEnumerable`, get only | The list under the view. |
| `Count` | property | `int`, get only | The number of items in the view. |
| `IsEmpty` | property | `bool`, get only | The view has no items. |
| `Contains` | method | `bool (object item)` | Says whether the view holds an item. |
| `IndexOf` | method | `int (object item)` | The index of an item in the view. |
| `GetItemAt` | method | `object (int index)` | The item at an index. |
| `CurrentItem` | property | `object`, get only | The current item. |
| `CurrentPosition` | property | `int`, get only | The index of the current item. |
| `IsCurrentAfterLast`, `IsCurrentBeforeFirst` | property | `bool`, get only | The current position is past an end. |
| `MoveCurrentTo` | method | `bool (object item)` | Makes an item current. Throws `InvalidOperationException` during a deferred refresh. It throws `ArgumentOutOfRangeException` when a derived view's `IndexOf` returns a position below `-1` or above `Count`. |
| `MoveCurrentToPosition` | method | `bool (int position)` | Makes an index current. Throws `ArgumentOutOfRangeException` below `-1` or above `Count`, and `InvalidOperationException` during a deferred refresh. |
| `MoveCurrentToFirst`, `MoveCurrentToLast` | method | `bool ()` | Moves to the first or last item. Each throws `InvalidOperationException` during a deferred refresh. Each throws `ArgumentOutOfRangeException` when a derived view's `Count` is negative. |
| `MoveCurrentToNext` | method | `bool ()` | Moves forward. Throws `ArgumentOutOfRangeException` when already after the last item, and `InvalidOperationException` during a deferred refresh. |
| `MoveCurrentToPrevious` | method | `bool ()` | Moves back. Throws `ArgumentOutOfRangeException` when already before the first item, and `InvalidOperationException` during a deferred refresh. |
| `CurrentChanging` | event | `CurrentChangingEventHandler` | Raised before the current item changes. You can cancel. |
| `CurrentChanged` | event | `EventHandler` | Raised after it changes. |

</details>

<details>
<summary><code>CollectionView</code> members: filter, sort and refresh</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Filter` | property | `Predicate<object>` | A function that says which items to show. Default `null`. |
| `CanFilter` | property | `bool`, get only | Filtering works. `true` on this class. |
| `PassesFilter` | method | `bool (object item)` | Says whether an item passes the filter. |
| `SortDescriptions` | property | `SortDescriptionCollection`, get only | Sort rules. The base class has none, and its list cannot change. |
| `CanSort` | property | `bool`, get only | Sorting works. `false` on the base class. |
| `Comparer` | property | `IComparer`, get only | The comparer in use, or `null`. |
| `GroupDescriptions` | property | `ObservableCollection<GroupDescription>`, get only | Group rules. `null` on the base class. |
| `CanGroup` | property | `bool`, get only | Grouping works. `false` on the base class. |
| `Groups` | property | `ReadOnlyObservableCollection<object>`, get only | The groups, or `null`. |
| `Culture` | property | `CultureInfo` | The culture used to compare. A `null` value throws `ArgumentNullException`. |
| `Refresh` | method | `void ()` | Builds the view again now. Throws `InvalidOperationException` during an add or edit. |
| `DeferRefresh` | method | `IDisposable ()` | Returns a token. The view refreshes once when you dispose it. It throws during an add or edit. |
| `NeedsRefresh` | property | `bool`, get only | The view is out of date. |
| `IsInUse` | property | `bool`, get only | Something listens to the view. |
| `DetachFromSourceCollection` | method | `void ()` | Stops listening to the list. |
| `NewItemPlaceholder` | property | `static object`, get only | Static: the object shown as the "new row". |

</details>

<details>
<summary><code>CollectionView</code> members: for derived views</summary>

These are protected. `OnCollectionChanged` and `RefreshOverride` throw `NotSupportedException` off the UI thread unless cross-thread changes are allowed.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllowsCrossThreadChanges`, `UpdatedOutsideDispatcher` | property | `protected bool`, get only | Changes may come from other threads. |
| `IsDynamic` | property | `protected bool`, get only | The list reports its changes. |
| `IsRefreshDeferred` | property | `protected bool`, get only | A deferred refresh is open. |
| `IsCurrentInSync` | property | `protected bool`, get only | The current item matches the current position. Throws `InvalidOperationException` during a deferred refresh. |
| `OKToChangeCurrent` | method | `protected bool ()` | Asks handlers whether the current item may change. |
| `SetCurrent` | method | `protected void (object newItem, int newPosition)`<br>`protected void (object newItem, int newPosition, int count)` | Sets the current item without raising events. |
| `RefreshOrDefer` | method | `protected void ()` | Refreshes now, or later if deferred. |
| `RefreshOverride` | method | `protected void ()` | Override to rebuild the view. |
| `ProcessCollectionChanged` | method | `protected void (NotifyCollectionChangedEventArgs args)` | Override to handle one change of the list. |
| `ProcessPendingChanges` | method | `protected void ()` | Applies waiting changes. |
| `ClearChangeLog`, `ClearPendingChanges` | method | `protected void ()` | Discard waiting changes. |
| `GetEnumerator` | method | `protected IEnumerator ()` | Walks the view. |
| `CollectionChanged` | event | `protected NotifyCollectionChangedEventHandler` | The view items changed. |
| `PropertyChanged` | event | `protected PropertyChangedEventHandler` | A view property changed. |

</details>

<details>
<summary><code>ListCollectionView</code> members: editing</summary>

Each call throws `InvalidOperationException` during a deferred refresh, or if the matching `Can...` property is `false`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddNew` | method | `object ()` | Creates an item with a parameterless constructor and starts adding it. Throws `ArgumentOutOfRangeException` in the live grouping case below. |
| `AddNewItem` | method | `object (object newItem)` | Starts adding an item that you give. Throws `InvalidOperationException` when `CanAddNewItem` is `false`, and `ArgumentOutOfRangeException` in the live grouping case below. |
| `CommitNew` | method | `void ()` | Finishes the add. Throws `InvalidOperationException` during an edit. |
| `CancelNew` | method | `void ()` | Cancels the add and removes the item. Throws `InvalidOperationException` during an edit. |
| `EditItem` | method | `void (object item)` | Starts an edit. The placeholder throws `ArgumentException`. Throws `ArgumentOutOfRangeException` in the live grouping case below. |
| `CommitEdit` | method | `void ()` | Finishes the edit. Throws `InvalidOperationException` during an add, and `ArgumentOutOfRangeException` in the live grouping case below. |
| `CancelEdit` | method | `void ()` | Undoes the edit. Throws `InvalidOperationException` if the item cannot undo, or during an add. |
| `Remove`, `RemoveAt` | method | `Remove`: `void (object item)`<br>`RemoveAt`: `void (int index)` | Removes an item. Throws `InvalidOperationException` during an add or edit, or for the placeholder. |
| `CanAddNew` | property | `bool`, get only | The view can create items. |
| `CanAddNewItem` | property | `bool`, get only | The view accepts your own items. |
| `CanRemove` | property | `bool`, get only | Items can be removed. |
| `CanCancelEdit` | property | `bool`, get only | The current edit can be undone. |
| `IsAddingNew`, `IsEditingItem` | property | `bool`, get only | An add or edit is open. |
| `CurrentAddItem`, `CurrentEditItem` | property | `object`, get only | The item being added or edited. |
| `ItemProperties` | property | `ReadOnlyCollection<ItemPropertyInfo>`, get only | The properties of the items. Throws `InvalidOperationException` during a deferred refresh. |
| `NewItemPlaceholderPosition` | property | `NewItemPlaceholderPosition` | Where the "new row" shows. It throws `InvalidOperationException` during an add. |

The live grouping case: the view is grouped with `IsLiveGrouping` on, and saving an edit brings a filtered-out item back into the view.

</details>

<details>
<summary><code>ListCollectionView</code> members: sorting, grouping and live updates</summary>

Setting a live switch to `null` throws `ArgumentNullException`. The `ListCollectionView` constructor and `IsLiveGrouping` throw `InvalidOperationException` if your filter, sort or property callbacks keep changing the list.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CustomSort` | property | `IComparer` | Your comparer. It beats sort descriptions. Setting it during an add or edit throws `InvalidOperationException`. |
| `GroupBySelector` | property | `GroupDescriptionSelectorCallback` | A function that picks the grouping per level. Throws `InvalidOperationException` during an add or edit. |
| `IsDataInGroupOrder` | property | `bool` | A promise that the list is already in group order. Default `false`. |
| `IsLiveSorting`, `IsLiveFiltering`, `IsLiveGrouping` | property | `bool?` | Update order, filter or groups when item properties change. |
| `CanChangeLiveSorting`, `CanChangeLiveFiltering`, `CanChangeLiveGrouping` | property | `bool`, get only | The live switches can be set. Always `true` here. |
| `LiveSortingProperties`, `LiveFilteringProperties`, `LiveGroupingProperties` | property | `ObservableCollection<string>`, get only | The property names to watch. |

</details>

<details>
<summary><code>ListCollectionView</code> members: for derived views</summary>

These are protected.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `InternalList` | property | `protected IList`, get only | The items in view order. |
| `InternalCount` | property | `protected int`, get only | The number of items. |
| `InternalContains` | method | `protected bool (object item)` | Says whether an item is in the view. |
| `InternalIndexOf` | method | `protected int (object item)` | The index of an item. |
| `InternalItemAt` | method | `protected object (int index)` | The item at an index. A negative index throws `ArgumentOutOfRangeException` in a grouped view. |
| `InternalGetEnumerator` | method | `protected IEnumerator ()` | Walks the items. |
| `ActiveComparer` | property | `protected IComparer` | The comparer in use. |
| `ActiveFilter` | property | `protected Predicate<object>` | The filter in use. |
| `IsGrouping` | property | `protected bool`, get only | The view is grouped. |
| `UsesLocalArray` | property | `protected bool`, get only | The view keeps its own list because it sorts or filters. |
| `Compare` | method | `protected int (object left, object right)` | Compares two items with the current sort. |

</details>

<details>
<summary><code>BindingListCollectionView</code> members: editing</summary>

An edit call that does not fit the current state throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddNew` | method | `object ()` | Adds an item to the list. Throws if `CanAddNew` is `false`. |
| `CommitNew` | method | `void ()` | Finishes the add. |
| `CancelNew` | method | `void ()` | Cancels the add and removes the item. |
| `EditItem` | method | `void (object item)` | Starts an edit. The placeholder throws `ArgumentException`. |
| `CommitEdit` | method | `void ()` | Finishes the edit. |
| `CancelEdit` | method | `void ()` | Undoes the edit. Throws `InvalidOperationException` if `CanCancelEdit` is `false`. |
| `Remove`, `RemoveAt` | method | `Remove`: `void (object item)`<br>`RemoveAt`: `void (int index)` | Removes an item. Throws during an add or edit, or for the placeholder. |
| `CanAddNew` | property | `bool`, get only | The list allows new items. |
| `CanRemove` | property | `bool`, get only | The list allows removal. |
| `CanCancelEdit` | property | `bool`, get only | The item supports `IEditableObject`. |
| `IsAddingNew`, `IsEditingItem` | property | `bool`, get only | An add or edit is open. |
| `CurrentAddItem`, `CurrentEditItem` | property | `object`, get only | The item being added or edited. |
| `ItemProperties` | property | `ReadOnlyCollection<ItemPropertyInfo>`, get only | The properties of the items. |
| `NewItemPlaceholderPosition` | property | `NewItemPlaceholderPosition` | Where the "new row" shows. It throws `InvalidOperationException` during an add. |

</details>

<details>
<summary><code>BindingListCollectionView</code> members: filtering, grouping and live updates</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CustomFilter` | property | `string` | The filter text for the list. Throws `NotSupportedException` if `CanCustomFilter` is `false`, and `InvalidOperationException` during an add or edit. |
| `CanCustomFilter` | property | `bool`, get only | The list supports filter text. |
| `GroupBySelector` | property | `GroupDescriptionSelectorCallback` | A function that picks the grouping per level. Throws `InvalidOperationException` during an add or edit. |
| `IsDataInGroupOrder` | property | `bool` | A promise that the list is already in group order. Default `false`. |
| `CanChangeLiveGrouping` | property | `bool`, get only | Always `true`. |
| `CanChangeLiveSorting`, `CanChangeLiveFiltering` | property | `bool`, get only | Limit: always `false`. |
| `IsLiveGrouping` | property | `bool?` | Regroup when watched properties change. `null` throws `ArgumentNullException`. |
| `IsLiveSorting`, `IsLiveFiltering` | property | `bool?` | Limit: setting either throws `InvalidOperationException`. |
| `LiveGroupingProperties`, `LiveSortingProperties`, `LiveFilteringProperties` | property | `ObservableCollection<string>`, get only | The property names to watch. They start empty. |

</details>

<details>
<summary><code>CollectionViewSource</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Source` | property | `object` | The list or provider to show. Default `null`. |
| `View` | property | `ICollectionView`, get only | The view built from `Source`. |
| `CollectionViewType` | property | `Type` | The view class to build. Set it only during initialization. Default `null`. |
| `Culture` | property | `CultureInfo` | The culture passed to the view. Setting it applies all settings again, and throws `InvalidOperationException` if the view cannot sort, filter or group as asked. |
| `SortDescriptions` | property | `SortDescriptionCollection`, get only | Sort rules passed to the view. |
| `GroupDescriptions` | property | `ObservableCollection<GroupDescription>`, get only | Group rules passed to the view. |
| `Filter` | event | `FilterEventHandler` | Raised for each item, so you can keep or drop it. Adding a `Filter` handler throws `InvalidOperationException` if the view cannot filter, sort or group as asked. |
| `DeferRefresh` | method | `IDisposable ()` | Waits to apply settings until you dispose the token. |
| `GetDefaultView` | method | `static ICollectionView (object source)` | Static: the shared view of a list. |
| `IsDefaultView` | method | `static bool (ICollectionView view)` | Static: says whether a view is a shared one. |
| `IsLiveSortingRequested`, `IsLiveFilteringRequested`, `IsLiveGroupingRequested` | property | `bool` | Asks for live updates. Default `false`. |
| `CanChangeLiveSorting`, `CanChangeLiveFiltering`, `CanChangeLiveGrouping` | property | `bool`, get only | The view can switch live updates. |
| `IsLiveSorting`, `IsLiveFiltering`, `IsLiveGrouping` | property | `bool?`, get only | What the view does now, or `null` if unknown. |
| `LiveSortingProperties`, `LiveFilteringProperties`, `LiveGroupingProperties` | property | `ObservableCollection<string>`, get only | The property names to watch. |
| `ReceiveWeakEvent` | method | `protected bool (Type managerType, object sender, EventArgs e)` | Protected: receives change notices without keeping the view alive. |

</details>

<details>
<summary><code>CompositeCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Insert` | method | `void (int insertIndex, object insertItem)` | Puts an item at a position. Throws `ArgumentOutOfRangeException` below `0` or above `Count`. |
| `CollectionContainer.Collection` | property | `IEnumerable` | The list that a `CollectionContainer` puts in. The default for `Collection` is `null`. |

</details>

> [!IMPORTANT]
> **Limit: `IBindingList` views.** A `BindingListCollectionView` allows custom filtering only if the list supports it. Some lists also support only one sort description. Both cases throw `NotSupportedException`.

### Changes from other threads



| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `CollectionSynchronizationCallback` | delegate | Protects a shared list while RPF reads or changes it. | Takes the collection, a context, the work to run and a write flag |
| `CollectionRegisteringEventArgs` | class | Tells you a list is about to be bound. | `Collection`, `Parent` |
| `CollectionViewRegisteringEventArgs` | class | Tells you a view is about to be bound. | `CollectionView` |

> [!WARNING]
> **Watch out: background changes.** A view can throw `NotSupportedException` if you change its list off the UI thread. Call `BindingOperations.EnableCollectionSynchronization` first. See [collections](../data/collections.md).

## Data providers

Most apps load data in a view model instead. See [data providers](../data/data-providers.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ObjectDataProvider` | class | Creates an object or calls a method to supply data. | `ObjectType`, `MethodName`, `MethodParameters`, `ConstructorParameters`, `IsAsynchronous` |
| `XmlDataProvider` | class | Supplies XML nodes to bindings. | `Source`, `XPath`, `Document`, `XmlNamespaceManager`, `IsAsynchronous`, `XmlSerializer` (saves the inline XML), `BaseUri` (protected: the XAML base address) |
| `XmlNamespaceMapping` | class | Pairs a short prefix with an XML namespace. | `Prefix`, `Uri` |
| `XmlNamespaceMappingCollection` | class | Holds the prefix pairs used by XPath queries. | `Add`, `Remove`, `Count`, and the protected `AddChild`, `AddText` (used by XAML) and `ProtectedGetEnumerator` |

`ObjectDataProvider` looks up methods by name at run time. Trimming can remove code that is found this way.

<details>
<summary><code>XmlNamespaceMapping</code> and <code>XmlNamespaceMappingCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Prefix`, `Uri` | property | `string`, `Uri` | Set them only between `BeginInit` and `EndInit`, once. Otherwise they throw `InvalidOperationException`. |
| `Contains` | method | `bool (XmlNamespaceMapping mapping)` | Whether the prefix maps to that address. Throws `ArgumentException` when `Uri` is `null`. |
| `Remove` | method | `bool (XmlNamespaceMapping mapping)` | Takes a pair out. `Remove` throws `ArgumentException` when `Uri` is `null`. |
| `CopyTo` | method | `void (XmlNamespaceMapping[] array, int arrayIndex)` | Copies the pairs. Throws `ArgumentException` when the array is too small. |
| `Clear` | method | `void ()` | Removes the pairs. It throws `ArgumentException` when a derived collection's `GetEnumerator` returns more pairs while clearing than it first counted. |
| `AddChild` | method | `void (object value)` | Protected. Throws `ArgumentException` for anything but an `XmlNamespaceMapping` with a `Uri`. |
| `AddText` | method | `void (string text)` | Protected. Accepts blank text only, and throws `ArgumentException` for other text. |

</details>

## Design-time help

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DesignerProperties` | class | Says whether a XAML design tool is showing your element. | `GetIsInDesignMode`, `SetIsInDesignMode`, over `IsInDesignModeProperty` |

`DesignerProperties` is in the `System.ComponentModel` namespace.

## See also

- [Data templates](../data/data-templates.md)
- [Observables in five minutes](../reactive/observables-in-five-minutes.md)
