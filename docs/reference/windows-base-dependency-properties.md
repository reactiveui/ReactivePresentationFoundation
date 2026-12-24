# WindowsBase: dependency object members

[Docs](../README.md) > [API reference](README.md) > WindowsBase dependency object members

These are the full member lists for the property system types in [WindowsBase](windows-base.md#dependency-properties-and-objects-systemwindows). [Dependency properties](../fundamentals/dependency-properties.md) teaches them. For members that follow a naming pattern, see [member conventions](member-conventions.md).

The `Set...Value` and `Clear...Value` methods that name a layer are for framework code. Application code uses `SetValue`, `ClearValue` and `SetCurrentValue`.

## Members by type

<details>
<summary><code>DependencyObject</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DependencyObjectType` | property | `DependencyObjectType (get only)` | The fast description of this object's class. |
| `IsReadAccessThreadIndependent` | protected property | `bool (get only)` | `true` when other threads may read the object. Override it for objects that never change. |
| `IsSealed` | property | `bool (get only)` | `true` when the object can no longer change. |
| `BeginPropertyChange` | protected method | `(DependencyPropertyChangedEventArgs args) → object?` | Override to run code before a change is stored. Its result goes to `EndPropertyChange`. |
| `ClearInheritedValue` | protected method | `(DependencyProperty property) → void` | Removes a value inherited from a parent. For framework code. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearParentTemplateTriggerValue` | protected method | `(DependencyProperty property) → void` | Removes a value set by a parent template trigger. For framework code. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearStyleTriggerValue` | protected method | `(DependencyProperty property) → void` | Removes a value set by a style trigger. For framework code. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearStyleValue` | protected method | `(DependencyProperty property) → void` | Removes a value set by a style. For framework code. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearTemplateTriggerValue` | protected method | `(DependencyProperty property) → void` | Removes a value set by a template trigger. For framework code. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearTemplateValue` | method | `(DependencyProperty property) → void` | Removes a value set by a template. A `null` property throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `ClearValue` | method | `(DependencyProperty dp) → void`<br>`(DependencyPropertyKey key) → void` | Removes the value set on this object. A read-only property needs its key, or it throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `ClearValueCore` | protected method | `(DependencyProperty dp) → void` | Override to change how a value is removed. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `CoerceValue` | method | `(DependencyProperty dp) → void` | Runs the coerce callback again. A `null` property throws `ArgumentNullException`. Throws `ArgumentException` when the callback returns a value the property does not accept. `CoerceValue` throws `InvalidOperationException` from another thread. |
| `EndPropertyChange` | protected method | `(object? state) → void`<br>`(DependencyPropertyChangedEventArgs args, object? state) → void` | Override to run code after the change is raised, also when a callback failed. |
| `EvaluateEffectiveValue` | protected method | `(DependencyProperty dependencyProperty, object? baseValue) → object?` | Override to change the value before the coerce callback runs. |
| `GetBaseValue` | protected method | `(DependencyProperty property) → object?` | Reads the value before animation and coercion. Call it on the object's thread. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `GetInitializedEffectiveValue` | protected method | `(DependencyProperty property) → object?` | Prepares and reads the value before an animation changes it. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. A frozen object throws `NotSupportedException` for a mutable default it never saw. |
| `GetLocalValueEnumerator` | method | `() → LocalValueEnumerator` | Lists the values set directly on this object. Call it on the object's thread. Another thread throws `InvalidOperationException`. On a frozen object, a coerced value of the wrong type throws `ArgumentException`. |
| `GetValue` | method | `(DependencyProperty dp) → object` | Returns the current value. A `null` property throws `ArgumentNullException`. A wrong thread throws `InvalidOperationException`. On a frozen object, `GetValue` throws `NotSupportedException` for a default object that can still change and was never read before. |
| `GetValueCore` | protected method | `(DependencyProperty dp) → object` | Override to change how a value is read. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. A frozen object throws `NotSupportedException` for a mutable default it never saw. A delayed value of the wrong type throws `ArgumentException`. |
| `HasEffectiveValueModifier` | protected method | `(DependencyProperty dependencyProperty) → bool` | `true` when something such as an animation is changing the value. Override it with `EvaluateEffectiveValue`. |
| `HasEffectiveValueStorage` | protected method | `(DependencyProperty property) → bool` | `true` when the object already tracks the property. Another thread throws `InvalidOperationException`. |
| `HasLocalValue` | method | `(DependencyProperty property) → bool` | `true` when a value was set directly on this object. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `HasTemplateValue` | method | `(DependencyProperty property) → bool` | `true` when a template supplies the value. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `HasValueAboveInheritance` | protected method | `(DependencyProperty property) → bool` | `true` when a style, template or local value beats the inherited one. A `null` argument throws `ArgumentNullException`. |
| `InvalidateEffectiveValue` | protected method | `(DependencyProperty property) → void` | Works out the value again without changing what was set. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. |
| `InvalidateProperty` | method | `(DependencyProperty dp) → void` | Works out the value of the property again. A `null` argument throws `ArgumentNullException`. A bad new value throws `ArgumentException`, and another thread throws `InvalidOperationException`. |
| `ObserveChanges` | method | `(DependencyProperty property) → IObservable<ReactivePropertyChange<object?>>` | Sends each later change of the property. A `null` argument throws `ArgumentNullException`. |
| `ObserveValue` | method | `(DependencyProperty property) → IObservable<object?>` | Sends the current value, then each change. A `null` argument throws `ArgumentNullException`. Another thread throws `InvalidOperationException`. A frozen object throws `NotSupportedException` for a mutable default it never saw. |
| `OnEffectiveValueCommitted` | protected method | `(DependencyPropertyChangedEventArgs args) → void` | Runs after a change, even when an observer failed. Inherited values are passed to children here. |
| `OnPropertyChanged` | protected method | `(DependencyPropertyChangedEventArgs e) → void` | Override to react when any dependency property changes. |
| `ReadLocalValue` | method | `(DependencyProperty dp) → object` | Returns the value set directly, or `DependencyProperty.UnsetValue`. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. On a frozen object, a coerced value of the wrong type throws `ArgumentException`. |
| `ResolveFallbackValue` | protected method | `(DependencyProperty dependencyProperty) → object?` | Override to supply the inherited value or the default. |
| `SetCurrentValue` | method | `(DependencyProperty dp, object value) → void` | Changes the value but keeps a binding in place. A wrong value or thread throws `ArgumentException` or `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `SetCurrentValueCore` | protected method | `(DependencyProperty dp, object value) → void` | Override to change how `SetCurrentValue` stores. Another thread throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. A bad value throws `ArgumentException`. |
| `SetInheritedValue` | protected method | `(DependencyProperty property, object? value) → void` | Stores a value inherited from a parent. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetParentTemplateTriggerValue` | protected method | `(DependencyProperty property, object? value) → void` | Stores a value from a parent template trigger. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetStyleTriggerValue` | protected method | `(DependencyProperty property, object? value) → void` | Stores a value from a style trigger. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetStyleValue` | protected method | `(DependencyProperty property, object? value) → void` | Stores a value from a style. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetTemplateTriggerValue` | protected method | `(DependencyProperty property, object? value) → void` | Stores a value from a template trigger. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetTemplateValue` | method | `(DependencyProperty property, object? value) → void` | Stores a value from a template. For framework code. A value the property does not accept throws `ArgumentException`. |
| `SetValue` | method | `(DependencyProperty dp, object value) → void`<br>`(DependencyPropertyKey key, object value) → void` | Sets a value directly. A read-only property needs its key, or it throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `SetValueCore` | protected method | `(DependencyProperty dp, object value) → void` | Override to change how a value is stored. A `null` argument throws `ArgumentNullException`. A value the property does not accept throws `ArgumentException`, and another thread throws `InvalidOperationException`. |
| `ShouldSerializeProperty` | protected method | `(DependencyProperty dp) → bool` | Override to say whether a saver writes a property. |
| `TryGetDefaultStyleValue` | protected method | `(DependencyProperty dependencyProperty, out object? value) → bool` | Override to supply the value from the default style. |
| `VerifyMutationAccess` | protected method | `() → void` | Checks that a write is allowed. A wrong thread throws `InvalidOperationException`. |

</details>

<details>
<summary><code>DependencyObjectType</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BaseType` | property | `DependencyObjectType (get only)` | The description of the parent class, or `null` for `DependencyObject`. |
| `Id` | property | `int (get only)` | A number that is unique for each class, starting at `0`. |
| `Name` | property | `string (get only)` | The class name. |
| `SystemType` | property | `Type (get only)` | The .NET type. |
| `IsInstanceOfType` | method | `(DependencyObject dependencyObject) → bool` | `true` when the object is this class or a subclass. |
| `IsSubclassOf` | method | `(DependencyObjectType dependencyObjectType) → bool` | `true` when this class derives from the other one. A class is not a subclass of itself. |
| `FromSystemType` | static method | `(Type systemType) → DependencyObjectType` | Returns the description of a class. A type that is not a `DependencyObject` throws `ArgumentException`. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>DependencyProperty</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UnsetValue` | static field | `object` | The marker for "no value". |
| `DefaultMetadata` | property | `PropertyMetadata (get only)` | The metadata given at registration. |
| `GlobalIndex` | property | `int (get only)` | A unique number for this property. |
| `Name` | property | `string (get only)` | The property name. |
| `OwnerType` | property | `Type (get only)` | The class that registered it. |
| `PropertyType` | property | `Type (get only)` | The type of its value. |
| `ReadOnly` | property | `bool (get only)` | `true` when setting it needs a `DependencyPropertyKey`. |
| `ValidateValueCallback` | property | `ValidateValueCallback (get only)` | The check run on every new value, or `null`. |
| `AddOwner` | method | `(Type ownerType) → DependencyProperty`<br>`(Type ownerType, PropertyMetadata typeMetadata) → DependencyProperty` | Lets another class use the property, with new metadata if you give it. A `null` argument throws `ArgumentNullException`. |
| `GetMetadata` | method | `(Type forType) → PropertyMetadata`<br>`(DependencyObject dependencyObject) → PropertyMetadata`<br>`(DependencyObjectType dependencyObjectType) → PropertyMetadata` | Returns the metadata for a class or object. A `null` argument throws `ArgumentNullException`. The `Type` form throws `ArgumentException` for a type that is not a `DependencyObject`. |
| `IsValidType` | method | `(object value) → bool` | `true` when the value's type fits. |
| `IsValidValue` | method | `(object value) → bool` | `true` when the type fits and the check accepts it. |
| `OverrideMetadata` | method | `(Type forType, PropertyMetadata typeMetadata) → void`<br>`(Type forType, PropertyMetadata typeMetadata, DependencyPropertyKey key) → void` | Gives a subclass its own default and callbacks. Metadata already in use throws `ArgumentException`. A read-only property without the key throws `InvalidOperationException`. A `null` argument throws `ArgumentNullException`. |
| `Register` | static method | `(string name, Type propertyType, Type ownerType) → DependencyProperty`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata) → DependencyProperty`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata, ValidateValueCallback validateValueCallback) → DependencyProperty` | Creates a property. A `null` or empty name, or a duplicate, throws `ArgumentException` or `ArgumentNullException`. |
| `RegisterAttached` | static method | `(string name, Type propertyType, Type ownerType) → DependencyProperty`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata) → DependencyProperty`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata, ValidateValueCallback validateValueCallback) → DependencyProperty` | Creates an attached property. A `null` argument throws `ArgumentNullException`. An empty or duplicate name, reused metadata or no valid default throws `ArgumentException`. |
| `RegisterAttachedReadOnly` | static method | `(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata) → DependencyPropertyKey`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata, ValidateValueCallback validateValueCallback) → DependencyPropertyKey` | Creates a read-only attached property and returns its key. A `null` argument throws `ArgumentNullException`. An empty or duplicate name, reused metadata or no valid default throws `ArgumentException`. |
| `RegisterReadOnly` | static method | `(string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata) → DependencyPropertyKey`<br>`(string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata, ValidateValueCallback validateValueCallback) → DependencyPropertyKey` | Creates a read-only property and returns its key. A `null` argument throws `ArgumentNullException`. An empty or duplicate name, reused metadata or no valid default throws `ArgumentException`. |

</details>

<details>
<summary><code>Freezable</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CanFreeze` | property | `bool (get only)` | `true` when the object can be locked. |
| `IsFrozen` | property | `bool (get only)` | `true` after `Freeze`. |
| `Changed` | event | `EventHandler` | Raised when the object or a child object changes. Adding a handler to a frozen object throws `InvalidOperationException`. |
| `Clone` | method | `() → Freezable` | Returns a changeable deep copy. |
| `CloneCore` | protected method | `(Freezable sourceFreezable) → void` | Override to copy your fields for `Clone`. The base method throws `InvalidOperationException` when this object is frozen. |
| `CloneCurrentValue` | method | `() → Freezable` | Returns a changeable copy of the values shown now. |
| `CloneCurrentValueCore` | protected method | `(Freezable sourceFreezable) → void` | Override to copy your fields for `CloneCurrentValue`. The base method throws `InvalidOperationException` when this object is frozen. |
| `CreateInstance` | protected method | `() → Freezable` | Creates a new object of the same class. It calls `CreateInstanceCore`. It throws `InvalidOperationException` when the object is frozen or on another thread. |
| `CreateInstanceCore` | protected method | `() → Freezable` | Override to return a new object of your class. |
| `Freeze` | method | `() → void`<br>`(Freezable freezable, bool isChecking) → bool` | Locks the object. It throws `InvalidOperationException` when `CanFreeze` is `false`. The `static` form is for child fields. |
| `FreezeCore` | protected method | `(bool isChecking) → bool` | Override to check or lock your child objects. Throws `InvalidOperationException` if freezing re-enters the same object without making progress. |
| `GetAsFrozen` | method | `() → Freezable` | Returns a locked copy. |
| `GetAsFrozenCore` | protected method | `(Freezable sourceFreezable) → void` | Override to copy your fields for `GetAsFrozen`. The base method throws `InvalidOperationException` when this object is frozen. |
| `GetCurrentValueAsFrozen` | method | `() → Freezable` | Returns a locked copy of the values shown now. |
| `GetCurrentValueAsFrozenCore` | protected method | `(Freezable sourceFreezable) → void` | Override to copy your fields for that call. The base method throws `InvalidOperationException` when this object is frozen. |
| `OnChanged` | protected method | `() → void` | Override to react before `Changed` is raised. |
| `OnFreezablePropertyChanged` | protected method | `(DependencyObject oldValue, DependencyObject newValue) → void`<br>`(DependencyObject oldValue, DependencyObject newValue, DependencyProperty property) → void` | Call it when a child object field changes. It throws `InvalidOperationException` when the object is frozen. |
| `ReadPreamble` | protected method | `() → void` | Call it before reading your own field. It checks the thread. Another thread throws `InvalidOperationException`. |
| `WritePostscript` | protected method | `() → void` | Call it after changing your own field. It raises the change. It throws `InvalidOperationException` when the object is frozen or on another thread. |
| `WritePreamble` | protected method | `() → void` | Call it before changing your own field. It throws `InvalidOperationException` when frozen or on the wrong thread. |

</details>

<details>
<summary><code>PropertyMetadata</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CoerceValueCallback` | property | `CoerceValueCallback` | The method that adjusts new values. Changing it after registration throws `InvalidOperationException`. |
| `DefaultValue` | property | `object` | The value before anything sets one. The default is `null`. An invalid value throws `ArgumentException`, and a change after registration throws `InvalidOperationException`. |
| `IsSealed` | protected property | `bool (get only)` | `true` after registration, when you can no longer change it. |
| `PropertyChangedCallback` | property | `PropertyChangedCallback` | The method run after a change. Changing it after registration throws `InvalidOperationException`. |
| `Merge` | protected method | `(PropertyMetadata baseMetadata, DependencyProperty dp) → void` | Override to combine your settings with the base class settings. A `null` argument throws `ArgumentNullException`, and locked metadata throws `InvalidOperationException`. |
| `OnApply` | protected method | `(DependencyProperty dp, Type targetType) → void` | Runs just before the metadata is locked. |

</details>

<details>
<summary><code>LocalValueEnumerator</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Count` | property | `int (get only)` | The number of values found. |
| `Current` | property | `LocalValueEntry (get only)` | The entry at the current place. It throws `InvalidOperationException` before the first `MoveNext`. |
| `MoveNext` | method | `() → bool` | Moves to the next entry. Returns `false` at the end. |
| `Reset` | method | `() → void` | Goes back to before the first entry. |

</details>

<details>
<summary><code>WeakEventManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ReadLock` | protected property | `IDisposable (get only)` | A scope that holds the read lock of the listener table. |
| `WriteLock` | protected property | `IDisposable (get only)` | A scope that holds the write lock. |
| `DeliverEvent` | protected method | `(object sender, EventArgs args) → void` | Sends an event to the listeners of a source. |
| `DeliverEventToList` | protected method | `(object sender, EventArgs args, ListenerList list) → void` | Sends an event to a list you give. |
| `NewListenerList` | protected method | `() → ListenerList` | Override to create the list type for your event. |
| `ProtectedAddHandler` | protected method | `(object source, Delegate handler) → void` | Adds a weak handler. Your manager's `AddHandler` calls it. A `null` argument throws `ArgumentNullException`. |
| `ProtectedAddListener` | protected method | `(object source, IWeakEventListener listener) → void` | Adds a weak listener. A `null` argument throws `ArgumentNullException`. |
| `ProtectedRemoveHandler` | protected method | `(object source, Delegate handler) → void` | Removes a weak handler. A `null` argument throws `ArgumentNullException`. |
| `ProtectedRemoveListener` | protected method | `(object source, IWeakEventListener listener) → void` | Removes a weak listener. A `null` argument throws `ArgumentNullException`. |
| `Purge` | protected method | `(object source, object data, bool purgeAll) → bool` | Removes entries whose objects are gone. |
| `Remove` | protected method | `(object source) → void` | Discards all data for a source. |
| `ScheduleCleanup` | protected method | `() → void` | Asks for a cleanup on the owner thread. |
| `StartListening` | protected method | `(object source) → void` | Override to attach to the source event. |
| `StopListening` | protected method | `(object source) → void` | Override to detach from the source event. |
| `GetCurrentManager` | protected static method | `(Type managerType) → WeakEventManager` | Returns the manager of a type for this thread, or `null`. |
| `SetCurrentManager` | protected static method | `(Type managerType, WeakEventManager manager) → void` | Stores the manager of a type for this thread. |
| `AddHandler` | static method | `(TEventSource source, string eventName, EventHandler<TEventArgs> handler) → void` | Adds a handler that does not keep its target alive. A `null` argument throws `ArgumentNullException`. The generic `WeakEventManager` throws `ArgumentException` when the source type has no event of that name. |
| `RemoveHandler` | static method | `(TEventSource source, string eventName, EventHandler<TEventArgs> handler) → void` | Removes the last matching handler. A `null` argument throws `ArgumentNullException`. It throws `ArgumentException` for an unknown event name too. |

</details>

## See also

- [WindowsBase reference](windows-base.md)
- [Threading](../fundamentals/threading.md)
