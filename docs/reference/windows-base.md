# WindowsBase

[Docs](../README.md) > [API reference](README.md) > WindowsBase

The `WindowsBase` assembly holds the base types that the rest of RPF builds on. It contains dependency properties, the dispatcher, points and rectangles, collection view contracts and package files. Most apps use these types through controls, so start with [fundamentals](../fundamentals/README.md) and come here to look up a type.

Each collapsed block lists the members of one type. For members that follow a naming pattern, see [member conventions](member-conventions.md).

Some member lists have their own pages:

- [Dependency object members](windows-base-dependency-properties.md)
- [Collection view members](windows-base-collection-views.md)
- [Package file members](windows-base-packaging.md)
- [Rights management members](windows-base-rights-management.md)
- [`Key` values](windows-base-keys.md)

## Dependency properties and objects (`System.Windows`)

Use these types to declare properties that work with binding and styling. [Dependency properties](../fundamentals/dependency-properties.md) teaches them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DependencyObject` | class | Base class for any object that has dependency properties. | `GetValue`, `SetValue`, `ClearValue`, `SetCurrentValue`, `CoerceValue`, `OnPropertyChanged`, `ObserveValue`, `ObserveChanges` |
| `DependencyProperty` | class | Identifies one dependency property and holds its rules. | `Register`, `RegisterAttached`, `RegisterReadOnly`, `OverrideMetadata`, `AddOwner`, `UnsetValue` |
| `DependencyPropertyKey` | class | Lets only its owner set a read-only property. | `DependencyProperty`, `OverrideMetadata` |
| `PropertyMetadata` | class | Holds the default value and callbacks of a property. | `DefaultValue`, `PropertyChangedCallback`, `CoerceValueCallback` |
| `PropertyChangedCallback` | delegate | Runs after a value changes. It takes the object and the change details, and returns nothing. | |
| `CoerceValueCallback` | delegate | Adjusts a new value before it is used. It takes the object and the value, and returns the value to use. | |
| `ValidateValueCallback` | delegate | Rejects bad values. It takes a value and returns `true` if the value is allowed. | |
| `DependencyPropertyChangedEventArgs` | struct | Describes one change. | `Property`, `OldValue`, `NewValue` |
| `DependencyPropertyChangedEventHandler` | delegate | Handles a change event. It takes the sender and the change details. | |
| `DependencyObjectType` | class | Describes a `DependencyObject` class in a form that is fast to compare. | `FromSystemType`, `IsSubclassOf`, `SystemType` |
| `LocalValueEntry` | struct | One property and the value set directly on an object. | `Property`, `Value` |
| `LocalValueEnumerator` | struct | Walks every value set directly on an object. | `MoveNext`, `Current`, `Count` |
| `Expression` | class | Base type for a value that is calculated instead of stored, such as a binding. You rarely use it directly. | |

`ObserveValue` and `ObserveChanges` are RPF additions. Each returns a stream you can subscribe to. See [observe properties](../reactive/observe-properties.md).

## Freezable objects

A [freezable](../fundamentals/dependency-properties.md) object that you lock is safe to share between threads. Brushes and geometry are common examples.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Freezable` | class | Base class for objects that can be locked against changes. | `Freeze`, `CanFreeze`, `IsFrozen`, `Clone`, `CloneCurrentValue`, `GetAsFrozen`, `Changed` |

> [!WARNING]
> **Watch out: changing a frozen object.** A change to a frozen object throws an exception. Call `Clone` and change the copy.

See [threading](../fundamentals/threading.md) for an example.

## Attached property tooling

These attributes tell a designer or editor where an attached property makes sense. They do not change how your app runs.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AttachedPropertyBrowsableAttribute` | class | Base class for the attributes in this table. | |
| `AttachedPropertyBrowsableForTypeAttribute` | class | Shows the property for objects of one type. | `TargetType` |
| `AttachedPropertyBrowsableWhenAttributePresentAttribute` | class | Shows the property for objects whose class has a given attribute. | `AttributeType` |

## Geometry and matrices (`System.Windows`, `System.Windows.Media`)

These value types describe positions and sizes. A **value type** is copied when you assign it. Units are device-independent units, which are 1/96 of an inch at 100 percent scale.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Point` | struct | A position with `X` and `Y`. | `Offset`, `Parse`, `+` and `-` with a `Vector` |
| `Vector` | struct | A direction with a length. | `Length`, `Normalize`, `AngleBetween`, `CrossProduct` |
| `Size` | struct | A width and a height. | `Width`, `Height`, `Empty`, `IsEmpty`, `Parse` |
| `Rect` | struct | A rectangle with a position and a size. | `Contains`, `IntersectsWith`, `Union`, `Intersect`, `Inflate` |
| `Int32Rect` | struct | A rectangle in whole numbers, used for pixel areas. | `X`, `Y`, `Width`, `Height`, `HasArea` |
| `Matrix` | struct | A 2D transform that moves, turns, stretches and skews points. | `Translate`, `Rotate`, `Scale`, `Skew`, `Invert`, `Transform` |

<details>
<summary><code>Point</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X` | property | `double` | The distance across. |
| `Y` | property | `double` | The distance down. |
| `Deconstruct` | method | `(out double X, out double Y) → void` | Lets you write `var (x, y) = point`. This is an RPF extra. |
| `Equals` | method | `(Point value) → bool`<br>`(Point point1, Point point2) → bool` | `true` when both coordinates match. `NaN` equals `NaN`. |
| `Offset` | method | `(double offsetX, double offsetY) → void` | Moves the point in place. |
| `ToString` | method | `(IFormatProvider provider) → string` | Writes the two numbers with the culture you give. |
| `Add` | static method | `(Point point, Vector vector) → Point` | Moves a point by a vector. |
| `Multiply` | static method | `(Point point, Matrix matrix) → Point` | Transforms a point with a matrix. |
| `Parse` | static method | `(string source) → Point` | Reads two numbers, with `.` as the decimal mark. |
| `Subtract` | static method | `(Point point1, Point point2) → Vector`<br>`(Point point, Vector vector) → Point` | Subtracts a vector or another point. |

</details>

<details>
<summary><code>Vector</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Length` | property | `double (get only)` | The length. |
| `LengthSquared` | property | `double (get only)` | The length times itself. It avoids a square root. |
| `X` | property | `double` | The part across. |
| `Y` | property | `double` | The part down. |
| `Equals` | method | `(Vector value) → bool`<br>`(Vector vector1, Vector vector2) → bool` | `true` when both parts match. |
| `Negate` | method | `() → void` | Turns the vector around in place. |
| `Normalize` | method | `() → void` | Makes the length `1` in place. |
| `ToString` | method | `(IFormatProvider provider) → string` | Writes the two numbers with the culture you give. |
| `Add` | static method | `(Vector vector, Point point) → Point`<br>`(Vector vector1, Vector vector2) → Vector` | Adds a vector to a point or vector. |
| `AngleBetween` | static method | `(Vector vector1, Vector vector2) → double` | The signed angle between two vectors, in degrees. |
| `CrossProduct` | static method | `(Vector vector1, Vector vector2) → double` | The signed area that two vectors span. |
| `Determinant` | static method | `(Vector vector1, Vector vector2) → double` | The same value as a 2 by 2 determinant. |
| `Divide` | static method | `(Vector vector, double scalar) → Vector` | Divides both parts by a number. |
| `Multiply` | static method | `(Vector vector, Matrix matrix) → Vector`<br>`(Vector vector1, Vector vector2) → double`<br>`(Vector vector, double scalar) → Vector`<br>`(double scalar, Vector vector) → Vector` | Scales by a number or matrix, or gives the dot product of two vectors. |
| `Parse` | static method | `(string source) → Vector` | Reads two numbers. Bad text throws `InvalidOperationException`. |
| `Subtract` | static method | `(Vector vector1, Vector vector2) → Vector` | Subtracts two vectors. |

</details>

<details>
<summary><code>Size</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Height` | property | `double` | The height. It has the same rules as `Width`. A negative value throws `ArgumentException`, and `Empty` throws `InvalidOperationException`. |
| `IsEmpty` | property | `bool (get only)` | `true` for `Empty`. |
| `Width` | property | `double` | The width. A negative value throws `ArgumentException`, and setting it on `Empty` throws `InvalidOperationException`. |
| `Empty` | static property | `Size (get only)` | A size that holds nothing. |
| `Deconstruct` | method | `(out double width, out double height) → void` | Lets you write `var (width, height) = size`. An RPF extra. |
| `Equals` | method | `(Size value) → bool`<br>`(Size size1, Size size2) → bool` | `true` when both match. |
| `ToString` | method | `(IFormatProvider provider) → string` | Writes the numbers with the culture you give. |
| `Parse` | static method | `(string source) → Size` | Reads two numbers or `Empty`. Bad text throws `ArgumentException`. |

</details>

<details>
<summary><code>Rect</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Bottom` | property | `double (get only)` | The bottom edge. |
| `BottomLeft` | property | `Point (get only)` | The bottom-left corner. |
| `BottomRight` | property | `Point (get only)` | The bottom-right corner. |
| `Height` | property | `double` | The height. A negative value throws `ArgumentException`. On `Empty` the setter throws `InvalidOperationException`. |
| `IsEmpty` | property | `bool (get only)` | `true` for `Empty`. |
| `Left` | property | `double (get only)` | The left edge. |
| `Location` | property | `Point` | The top-left position. On `Empty` the setter throws `InvalidOperationException`. |
| `Right` | property | `double (get only)` | The right edge. |
| `Size` | property | `Size` | The width and height. On `Empty` the setter throws `InvalidOperationException`. |
| `Top` | property | `double (get only)` | The top edge. |
| `TopLeft` | property | `Point (get only)` | The top-left corner. |
| `TopRight` | property | `Point (get only)` | The top-right corner. |
| `Width` | property | `double` | The width. A negative value throws `ArgumentException`. On `Empty` the setter throws `InvalidOperationException`. |
| `X` | property | `double` | The left edge. Setting it on `Empty` throws `InvalidOperationException`. |
| `Y` | property | `double` | The top edge. It has the same rule as `X`. On `Empty` the setter throws `InvalidOperationException`. |
| `Empty` | static property | `Rect (get only)` | A rectangle that holds nothing. |
| `Contains` | method | `(Point point) → bool`<br>`(Rect rect) → bool`<br>`(double x, double y) → bool` | `true` when a point or rectangle is inside. The edges count. |
| `Deconstruct` | method | `(out double x, out double y, out double width, out double height) → void` | Lets you write `var (x, y, width, height) = rect`. An RPF extra. |
| `Equals` | method | `(Rect value) → bool`<br>`(Rect rect1, Rect rect2) → bool` | `true` when all values match. |
| `Inflate` | method | `(Size size) → void`<br>`(double width, double height) → void`<br>`(Rect rect, Size size) → Rect`<br>`(Rect rect, double width, double height) → Rect` | Grows the rectangle. It throws `InvalidOperationException` on `Empty`. |
| `Intersect` | method | `(Rect rect) → void`<br>`(Rect rect1, Rect rect2) → Rect` | Keeps the shared area. |
| `IntersectsWith` | method | `(Rect rect) → bool` | `true` when two rectangles overlap or touch. |
| `Offset` | method | `(Vector offsetVector) → void`<br>`(double offsetX, double offsetY) → void`<br>`(Rect rect, Vector offsetVector) → Rect`<br>`(Rect rect, double offsetX, double offsetY) → Rect` | Moves the rectangle. It throws `InvalidOperationException` on `Empty`. |
| `Scale` | method | `(double scaleX, double scaleY) → void` | Multiplies sizes and positions. |
| `ToString` | method | `(IFormatProvider provider) → string` | Writes the numbers with the culture you give. |
| `Transform` | method | `(Matrix matrix) → void`<br>`(Rect rect, Matrix matrix) → Rect` | Gives the box around the result of a matrix. |
| `Union` | method | `(Point point) → void`<br>`(Rect rect) → void`<br>`(Rect rect, Point point) → Rect`<br>`(Rect rect1, Rect rect2) → Rect` | Grows to cover a point or rectangle. |
| `Parse` | static method | `(string source) → Rect` | Reads four numbers or `Empty`. Bad text throws `ArgumentException`. |

</details>

<details>
<summary><code>Matrix</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Determinant` | property | `double (get only)` | How much the matrix scales areas. |
| `HasInverse` | property | `bool (get only)` | `true` when `Invert` works. |
| `IsIdentity` | property | `bool (get only)` | `true` when the matrix changes nothing. |
| `M11` | property | `double` | The first diagonal number. |
| `M12` | property | `double` | The second number of the first row. |
| `M21` | property | `double` | The first number of the second row. |
| `M22` | property | `double` | The second diagonal number. |
| `OffsetX` | property | `double` | The move across. |
| `OffsetY` | property | `double` | The move down. |
| `Identity` | static property | `Matrix (get only)` | The matrix that changes nothing. |
| `Append` | method | `(Matrix matrix) → void` | Adds a transform after this one. |
| `Equals` | method | `(Matrix value) → bool`<br>`(Matrix matrix1, Matrix matrix2) → bool` | `true` when all numbers match. |
| `Invert` | method | `() → void` | Reverses the transform. It throws `InvalidOperationException` when there is no inverse. |
| `Prepend` | method | `(Matrix matrix) → void` | Adds a transform before this one. |
| `Rotate` | method | `(double angle) → void` | Turns, in degrees. |
| `RotateAt` | method | `(double angle, double centerX, double centerY) → void` | Turns around a point. |
| `RotateAtPrepend` | method | `(double angle, double centerX, double centerY) → void` | Turns around a point, before the current transform. |
| `RotatePrepend` | method | `(double angle) → void` | Turns before the current transform. |
| `Scale` | method | `(double scaleX, double scaleY) → void` | Stretches from the origin. |
| `ScaleAt` | method | `(double scaleX, double scaleY, double centerX, double centerY) → void` | Stretches from a point. |
| `ScaleAtPrepend` | method | `(double scaleX, double scaleY, double centerX, double centerY) → void` | Stretches from a point, before the current transform. |
| `ScalePrepend` | method | `(double scaleX, double scaleY) → void` | Stretches before the current transform. |
| `SetIdentity` | method | `() → void` | Resets to `Identity`. |
| `Skew` | method | `(double skewX, double skewY) → void` | Slants, in degrees. |
| `SkewPrepend` | method | `(double skewX, double skewY) → void` | Slants before the current transform. |
| `ToString` | method | `(IFormatProvider provider) → string` | Writes the numbers with the culture you give. |
| `Transform` | method | `(Point point) → Point`<br>`(Point[] points) → void`<br>`(Vector vector) → Vector`<br>`(Vector[] vectors) → void` | Applies the matrix to points or vectors. Vectors ignore the offset. |
| `Translate` | method | `(double offsetX, double offsetY) → void` | Moves. |
| `TranslatePrepend` | method | `(double offsetX, double offsetY) → void` | Moves before the current transform. |
| `Multiply` | static method | `(Matrix trans1, Matrix trans2) → Matrix` | Returns the first matrix followed by the second. |
| `Parse` | static method | `(string source) → Matrix` | Reads six numbers or `Identity`. |

</details>

```csharp
var area = new Rect(0, 0, 100, 50);
var click = new Point(20, 10);
var inside = area.Contains(click);
```

## Type converters and value serializers

[Type converters and value serializers](../fundamentals/xaml.md) turn text into objects and back. You rarely call them. To read text in code, call `Parse` on the value type.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PointConverter` | class | Converts `Point` and text. | `ConvertFrom`, `ConvertTo` |
| `VectorConverter` | class | Converts `Vector` and text. | `ConvertFrom`, `ConvertTo` |
| `SizeConverter` | class | Converts `Size` and text. | `ConvertFrom`, `ConvertTo` |
| `RectConverter` | class | Converts `Rect` and text. | `ConvertFrom`, `ConvertTo` |
| `Int32RectConverter` | class | Converts `Int32Rect` and text. | `ConvertFrom`, `ConvertTo` |
| `MatrixConverter` | class | Converts `Matrix` and text. | `ConvertFrom`, `ConvertTo` |
| `ExpressionConverter` | class | The converter attached to `Expression`. | `CanConvertFrom` |
| `PointValueSerializer` | class | Writes and reads a `Point` as XAML text. | `ConvertToString`, `ConvertFromString` |
| `VectorValueSerializer` | class | Writes and reads a `Vector` as XAML text. | `ConvertToString`, `ConvertFromString` |
| `SizeValueSerializer` | class | Writes and reads a `Size` as XAML text. | `ConvertToString`, `ConvertFromString` |
| `RectValueSerializer` | class | Writes and reads a `Rect` as XAML text. | `ConvertToString`, `ConvertFromString` |
| `Int32RectValueSerializer` | class | Writes and reads an `Int32Rect` as XAML text. | `ConvertToString`, `ConvertFromString` |
| `MatrixValueSerializer` | class | Writes and reads a `Matrix` as XAML text. | `ConvertToString`, `ConvertFromString` |

The `*ValueSerializer` types are in `System.Windows.Converters`, except `MatrixValueSerializer`, which is in `System.Windows.Media.Converters`.

## Names, splash screen and settings (`System.Windows`, `System.Windows.Media`)

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `NameScope` | class | Keeps the table of names, such as the `x:Name` values of one window. | `RegisterName`, `FindName`, `UnregisterName`, `GetNameScope`, `SetNameScope` |
| `SplashScreen` | class | Shows a picture in a window with no border while your app starts. `Show` throws `IOException` when it cannot find the picture resource. | `Show`, `Close` |
| `BaseCompatibilityPreferences` | class | Switches that change how the dispatcher behaves. Set them when your app starts. | `FlowDispatcherSynchronizationContextPriority`, `InlineDispatcherSynchronizationContextSend`, `ReuseDispatcherSynchronizationContextInstance`, `HandleDispatcherRequestProcessingFailure` |
| `TextFormattingMode` | enum | Chooses how text is measured. | Values: `Ideal`, `Display` |
| `DisableDpiAwarenessAttribute` | class | Kept so WPF code compiles. RPF does not read it. | |

<details>
<summary><code>NameScope</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `NameScopeProperty` | static field | `DependencyProperty` | The attached property that holds an object's name table. |
| `Count` | property | `int (get only)` | The number of names. |
| `IsReadOnly` | property | `bool (get only)` | Always `false`. |
| `Keys` | property | `ICollection<string> (get only)` | The names. |
| `Values` | property | `ICollection<object> (get only)` | The objects. |
| `Add` | method | `(KeyValuePair<string, object> item) → void`<br>`(string key, object value) → void` | Adds a name. It is the same as `RegisterName`. A `null` argument throws `ArgumentNullException`. `Add` throws `ArgumentException` for an empty, invalid or duplicate name, or a pair with a `null` key or value. |
| `Clear` | method | `() → void` | Removes all names. |
| `Contains` | method | `(KeyValuePair<string, object> item) → bool` | `true` when the pair is in the table. A bad pair throws `ArgumentException`. |
| `ContainsKey` | method | `(string key) → bool` | `true` when the name exists. `null` throws `ArgumentNullException`. |
| `CopyTo` | method | `(KeyValuePair<string, object>[] array, int arrayIndex) → void` | Copies the pairs to an array. |
| `FindName` | method | `(string name) → object` | Returns the object with a name, or `null`. |
| `RegisterName` | method | `(string name, object scopedElement) → void` | Adds a name. A `null` or invalid argument, or a duplicate name, throws `ArgumentException` or `ArgumentNullException`. |
| `Remove` | method | `(KeyValuePair<string, object> item) → bool`<br>`(string key) → bool` | Removes a name. A `null` argument throws `ArgumentNullException`. `Remove` throws `ArgumentException` for a pair with a `null` key. |
| `TryGetValue` | method | `(string key, out object value) → bool` | Reads an object by name. Returns `false` when missing. A `null` argument throws `ArgumentNullException`. |
| `UnregisterName` | method | `(string name) → void` | Removes a name. A name that is not there throws `ArgumentException`. A `null` argument throws `ArgumentNullException`. |
| `GetNameScope` | static method | `(DependencyObject dependencyObject) → INameScope` | Reads the name table set on an object. A `null` object throws `ArgumentNullException`. |
| `SetNameScope` | static method | `(DependencyObject dependencyObject, INameScope value) → void` | Puts a name table on an object. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>BaseCompatibilityPreferences</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FlowDispatcherSynchronizationContextPriority` | static property | `bool` | Setting it after RPF has read the switches throws `InvalidOperationException`. |
| `InlineDispatcherSynchronizationContextSend` | static property | `bool` | Setting it after RPF has read the switches throws `InvalidOperationException`. |
| `ReuseDispatcherSynchronizationContextInstance` | static property | `bool` | Setting it after RPF has read the switches throws `InvalidOperationException`. |

</details>

> [!IMPORTANT]
> **Limit: splash screen needs the presentation framework.** `SplashScreen.Show` throws `PlatformNotSupportedException` if no screen presenter is registered. Apps that use RPF windows register one. In a portable app, the simpler choice is the `SplashScreen` [project item](../getting-started/project-options.md).

## The dispatcher (`System.Windows.Threading`)

Only one thread may touch a window. Use these types to send work back to that thread. [Threading](../fundamentals/threading.md) teaches them. For new code, `InvokeAsync` is the recommended way to queue work.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Dispatcher` | class | Runs queued work on its thread, in priority order. | `InvokeAsync`, `Invoke`, `BeginInvoke`, `CheckAccess`, `Yield`, `CurrentDispatcher`, `UnhandledException`, `InvokeShutdown` |
| `DispatcherObject` | class | Base class for objects that belong to one dispatcher. | `Dispatcher`, `CheckAccess`, `VerifyAccess` |
| `DispatcherTimer` | class | Raises an event on the dispatcher thread after each interval. | `Interval`, `Tick`, `Start`, `Stop`, `IsEnabled` |
| `DispatcherPriority` | enum | Says how soon queued work should run. A higher value runs sooner. | From low to high: `Inactive`, `SystemIdle`, `ApplicationIdle`, `ContextIdle`, `Background`, `Input`, `Loaded`, `Render`, `DataBind`, `Normal`, `Send`. `Invalid` is not a usable priority. |
| `DispatcherOperation` | class | Tracks one queued piece of work. `DispatcherOperation<TResult>` also returns a value. | `Task`, `Status`, `Result`, `Priority`, `Abort`, `Completed`, `Aborted` |
| `DispatcherOperationStatus` | enum | The state of queued work. | Values: `Pending`, `Aborted`, `Completed`, `Executing` |
| `DispatcherOperationCallback` | delegate | Old style of queued work. It takes one object and returns one object. | |
| `DispatcherFrame` | class | A nested loop that keeps the dispatcher working until you stop it. | `Continue`, used with `Dispatcher.PushFrame` |
| `DispatcherPriorityAwaitable` | struct | The value you `await` from `Dispatcher.Yield`. | `GetAwaiter` |
| `DispatcherPriorityAwaiter` | struct | Supports `await` for `Dispatcher.Yield`. `OnCompleted` throws `InvalidOperationException` on a `default` awaiter. | `IsCompleted`, `OnCompleted`, `GetResult` |
| `DispatcherProcessingDisabled` | struct | Pauses processing until you dispose it. Comes from `DisableProcessing`. | `Dispose` |
| `DispatcherSynchronizationContext` | class | Makes `await` come back to the dispatcher thread. RPF sets it for you. The `DispatcherSynchronizationContext` constructor throws `InvalidEnumArgumentException` for a value that is not a priority. | `Post`, `Send` |

<details>
<summary><code>Dispatcher</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HasShutdownFinished` | property | `bool (get only)` | `true` after shutdown ends. |
| `HasShutdownStarted` | property | `bool (get only)` | `true` once shutdown begins. |
| `Hooks` | property | `DispatcherHooks (get only)` | Events about queued work. |
| `Thread` | property | `Thread (get only)` | The thread that owns it. |
| `TimeProvider` | property | `TimeProvider (get only)` | The clock it uses, for tests. |
| `CurrentDispatcher` | static property | `Dispatcher (get only)` | The dispatcher of the calling thread. It is created on first use. |
| `ShutdownFinished` | event | `EventHandler?` | Raised on the owner thread when shutdown ends. |
| `ShutdownStarted` | event | `EventHandler?` | Raised on the owner thread when shutdown begins. |
| `UnhandledException` | event | `DispatcherUnhandledExceptionEventHandler?` | Raised for an error from a queued callback that nothing caught. |
| `UnhandledExceptionFilter` | event | `DispatcherUnhandledExceptionFilterEventHandler?` | Raised first, to decide whether to catch it. |
| `BeginInvoke` | method | `(Action action) → DispatcherOperation`<br>`(Action action, DispatcherPriority priority) → DispatcherOperation`<br>`(Delegate method, params object[] args) → DispatcherOperation`<br>`(DispatcherPriority priority, Delegate method) → DispatcherOperation`<br>`(Delegate method, DispatcherPriority priority, params object[] args) → DispatcherOperation`<br>`(DispatcherPriority priority, Delegate method, object arg) → DispatcherOperation`<br>`(DispatcherPriority priority, Delegate method, object arg, params object[] args) → DispatcherOperation` | Queues work. Old style. Use `InvokeAsync`. A `null` argument throws `ArgumentNullException`. |
| `BeginInvokeShutdown` | method | `(DispatcherPriority priority) → void` | Queues a shutdown at a priority. A bad priority throws `InvalidEnumArgumentException`. |
| `CheckAccess` | method | `() → bool` | `true` on the dispatcher thread. |
| `DisableProcessing` | method | `() → DispatcherProcessingDisabled` | Stops queue processing until disposed. Another thread throws `InvalidOperationException`. |
| `Invoke` | method | `(Action callback) → void`<br>`(Action callback, DispatcherPriority priority) → void`<br>`(Delegate method, params object[] args) → object`<br>`(DispatcherPriority priority, Delegate method) → object`<br>`(Action callback, DispatcherPriority priority, CancellationToken cancellationToken) → void`<br>`(Delegate method, TimeSpan timeout, params object[] args) → object`<br>`(Delegate method, DispatcherPriority priority, params object[] args) → object`<br>`(DispatcherPriority priority, Delegate method, object arg) → object`<br>`(DispatcherPriority priority, TimeSpan timeout, Delegate method) → object`<br>`(Action callback, DispatcherPriority priority, CancellationToken cancellationToken, TimeSpan timeout) → void`<br>`(Delegate method, TimeSpan timeout, DispatcherPriority priority, params object[] args) → object`<br>`(DispatcherPriority priority, Delegate method, object arg, params object[] args) → object`<br>`(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg) → object`<br>`(DispatcherPriority priority, TimeSpan timeout, Delegate method, object arg, params object[] args) → object`<br>`<TResult>(Func<TResult> callback) → TResult`<br>`<TResult>(Func<TResult> callback, DispatcherPriority priority) → TResult`<br>`<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken) → TResult`<br>`<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken, TimeSpan timeout) → TResult` | Runs work and waits. It throws `ArgumentNullException` for `null`, and `TimeoutException` when the timeout passes. A bad priority or timeout throws `ArgumentOutOfRangeException`. `Invoke` throws `ArgumentException` for the `Inactive` priority. |
| `InvokeAsync` | method | `(Action callback) → DispatcherOperation`<br>`(Action callback, CancellationToken cancellationToken) → DispatcherOperation`<br>`(Action callback, DispatcherPriority priority) → DispatcherOperation`<br>`(Action callback, DispatcherPriority priority, CancellationToken cancellationToken) → DispatcherOperation`<br>`<TResult>(Func<TResult> callback) → DispatcherOperation<TResult>`<br>`<TResult>(Func<TResult> callback, DispatcherPriority priority) → DispatcherOperation<TResult>`<br>`<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken) → DispatcherOperation<TResult>` | Queues work and returns an operation you can await. `null` throws `ArgumentNullException`. |
| `InvokeShutdown` | method | `() → void` | Shuts down on the owner thread. It throws `InvalidOperationException` while an operation prevents shutdown. |
| `Pump` | method | `() → void` | Runs due timers and queued work once. Another thread throws `InvalidOperationException`. |
| `VerifyAccess` | method | `() → void` | Throws `InvalidOperationException` on another thread. |
| `ExitAllFrames` | static method | `() → void` | Asks every nested loop to end. |
| `FromThread` | static method | `(Thread thread) → Dispatcher` | Returns a thread's dispatcher, or `null`. It does not create one. A `null` argument throws `ArgumentNullException`. |
| `PushFrame` | static method | `(DispatcherFrame frame) → void` | Runs the queue until the frame ends. `null` throws `ArgumentNullException`. A frame of another dispatcher, or a shut down one, throws `InvalidOperationException`. |
| `Run` | static method | `() → void` | Runs the main loop of this thread. |
| `ValidatePriority` | static method | `(DispatcherPriority priority, string parameterName) → void` | Throws `InvalidEnumArgumentException` for a bad priority. |
| `Yield` | static method | `() → DispatcherPriorityAwaitable`<br>`(DispatcherPriority priority) → DispatcherPriorityAwaitable` | Lets other queued work run when you `await` it. Call it on a dispatcher thread. A bad priority throws `InvalidEnumArgumentException`. No dispatcher throws `InvalidOperationException`. |

</details>

<details>
<summary><code>DispatcherTimer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Dispatcher` | property | `Dispatcher (get only)` | The dispatcher that runs the ticks. |
| `DispatcherTimer` | constructor | `()`<br>`(DispatcherPriority priority)`<br>`(TimeSpan interval, DispatcherPriority priority, EventHandler callback, Dispatcher dispatcher)` | Creates a timer. Throws `ArgumentException` for the `Inactive` priority, and `ArgumentOutOfRangeException` for a negative or too large interval. |
| `Interval` | property | `TimeSpan` | The time between ticks. The default is zero. A negative or too large value throws `ArgumentOutOfRangeException`. |
| `IsEnabled` | property | `bool` | `true` while running. The default is `false`. |
| `Tag` | property | `object?` | Any object you want to keep with the timer. |
| `Tick` | event | `EventHandler?` | Raised each interval. |
| `Start` | method | `() → void` | Starts the timer. |
| `Stop` | method | `() → void` | Stops it and drops a queued tick. |

</details>

<details>
<summary><code>DispatcherOperation</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Priority` | property | `DispatcherPriority` | How soon the work runs. Setting `Priority` to a value that is not a priority throws `InvalidEnumArgumentException`. |
| `Result` | property | `object` on `DispatcherOperation`, `TResult` on `DispatcherOperation<TResult>` | The returned value. On `DispatcherOperation<TResult>`, reading `Result` waits for the work. It throws `InvalidOperationException` in the same cases as `Wait`. |
| `Wait` | method | `()` → `DispatcherOperationStatus`<br>`(TimeSpan timeout)` → `DispatcherOperationStatus` | Blocks until the work ends. A negative timeout, other than infinite, throws `ArgumentOutOfRangeException`. `Wait` throws `InvalidOperationException` on the dispatcher thread when called from inside its own work, or while processing is disabled and the work has not started. |

</details>

> [!WARNING]
> **Watch out: blocking the screen thread.** `Invoke` and `DispatcherOperation.Wait` block the caller until the work ends. Use `InvokeAsync` and `await` it.

### Errors and hooks

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DispatcherUnhandledExceptionEventArgs` | class | Details of an error that no code caught. | `Exception`, `Handled` |
| `DispatcherUnhandledExceptionEventHandler` | delegate | Handles that error. | |
| `DispatcherUnhandledExceptionFilterEventArgs` | class | Lets you decide whether the error may be caught. | `Exception`, `RequestCatch` |
| `DispatcherUnhandledExceptionFilterEventHandler` | delegate | Handles the filter event. | |
| `DispatcherEventArgs` | class | Base event data that names the dispatcher. | `Dispatcher` |
| `DispatcherHooks` | class | Events that report what the dispatcher queue is doing. | `OperationPosted`, `OperationStarted`, `OperationCompleted`, `OperationAborted`, `DispatcherInactive` |
| `DispatcherHookEventArgs` | class | Data for a hook event. | `Operation`, `Dispatcher` |
| `DispatcherHookEventHandler` | delegate | Handles a hook event. | |

<details>
<summary><code>DispatcherHooks</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DispatcherInactive` | event | `EventHandler` | Raised when the queue is empty. |
| `OperationAborted` | event | `DispatcherHookEventHandler` | Raised when work is canceled. |
| `OperationCompleted` | event | `DispatcherHookEventHandler` | Raised when work ends. |
| `OperationPosted` | event | `DispatcherHookEventHandler` | Raised when work is queued. |
| `OperationPriorityChanged` | event | `DispatcherHookEventHandler` | Raised when the priority of queued work changes. |
| `OperationStarted` | event | `DispatcherHookEventHandler` | Raised when work starts. |

</details>

## RPF dispatcher extras (`RPF.Threading`)

These types are RPF additions. They connect the dispatcher to reactive streams. See [scheduling](../reactive/scheduling.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DispatcherSequencer` | class | Schedules reactive work on a dispatcher. See [sequencers](../reactive/scheduling.md). Its constructor throws `ArgumentOutOfRangeException` for a bad priority. | `Schedule`, `Now`, `Timestamp` |
| `DispatcherSequencerExtensions` | class | Adds methods to `Dispatcher` that return a sequencer. | `ToSequencer`, `GetSequencer` |
| `DispatcherLifetime` | class | Stops a dispatcher from shutting down while you need it. | `PreventShutdown`, which returns a scope to dispose |

## Input keys and focus (`System.Windows.Input`)

These types describe keys and focus movement. See [input](../fundamentals/input.md) and [focus and keyboard navigation](../fundamentals/focus-and-keyboard-navigation.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Key` | enum | One key on the keyboard. | Such as `A`, `D0`, `Enter`, `Escape`, `Space`, `Left`, `F1`, `LeftCtrl` |
| `ModifierKeys` | enum | The helper keys held with another key. You can combine values. | Values: `None`, `Alt`, `Control`, `Shift`, `Windows` |
| `FocusNavigationDirection` | enum | Which way focus should move. | Values: `Next`, `Previous`, `First`, `Last`, `Left`, `Right`, `Up`, `Down` |
| `TraversalRequest` | class | Asks for focus to move. | `FocusNavigationDirection`, `Wrapped` |
| `KeyInterop` | class | Converts between `Key` and a Windows virtual key number. | `KeyFromVirtualKey`, `VirtualKeyFromKey` |
| `KeyConverter` | class | Converts `Key` and text. | `ConvertFrom`, `ConvertTo` |
| `KeyValueSerializer` | class | Writes and reads a `Key` as XAML text. | `ConvertToString` |
| `ModifierKeysConverter` | class | Converts `ModifierKeys` and text. | `ConvertFrom`, `ConvertTo`, `IsDefinedModifierKeys` |
| `ModifierKeysValueSerializer` | class | Writes and reads `ModifierKeys` as XAML text. | `ConvertToString` |

## Message loop and hosting (`System.Windows.Interop`)

These types are for hosting native content or sharing a message loop with another framework. A **message** is a note the operating system sends to a window. Most apps never need them. See [interop](../platform/interop.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ComponentDispatcher` | class | Lets components share keyboard messages and report modal state on the current thread. | `ThreadFilterMessage`, `ThreadPreprocessMessage`, `ThreadIdle`, `PushModal`, `PopModal`, `IsThreadModal` |
| `MSG` | struct | One Windows message. | `hwnd`, `message`, `wParam`, `lParam` |
| `ThreadMessageEventHandler` | delegate | Handles a message. It takes the message and a `handled` flag, both by reference. | |
| `IKeyboardInputSink` | interface | A component that takes part in keyboard handling. | `TabInto`, `TranslateAccelerator`, `OnMnemonic`, `RegisterKeyboardInputSink` |
| `IKeyboardInputSite` | interface | The link between a sink and its parent. | `Sink`, `OnNoMoreTabStops`, `Unregister` |

<details>
<summary><code>ComponentDispatcher</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CurrentKeyboardMessage` | static property | `MSG (get only)` | The last keyboard message of this thread. |
| `IsThreadModal` | static property | `bool (get only)` | `true` when some component is modal. |
| `EnterThreadModal` | static event | `EventHandler` | Raised when the thread becomes modal. |
| `LeaveThreadModal` | static event | `EventHandler` | Raised when nothing is modal any more. |
| `ThreadFilterMessage` | static event | `ThreadMessageEventHandler` | Raised first for each keyboard message. |
| `ThreadIdle` | static event | `EventHandler` | Raised when the thread is idle. |
| `ThreadPreprocessMessage` | static event | `ThreadMessageEventHandler` | Raised for keys that the filter did not handle. |
| `PopModal` | static method | `() → void` | Ends one modal state. |
| `PushModal` | static method | `() → void` | Starts a modal state. |
| `RaiseIdle` | static method | `() → void` | Raises `ThreadIdle`. |
| `RaiseThreadMessage` | static method | `(ref MSG msg) → bool` | Sends a key message through both events. Returns `true` when handled. |

</details>

<details>
<summary><code>IKeyboardInputSink</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `KeyboardInputSite` | property | `IKeyboardInputSite?` | The link to the parent. |
| `HasFocusWithin` | method | `() → bool` | `true` when this component or a child has focus. |
| `OnMnemonic` | method | `(ref MSG msg, ModifierKeys modifiers) → bool` | Handles an access key press. |
| `RegisterKeyboardInputSink` | method | `(IKeyboardInputSink sink) → IKeyboardInputSite` | Adds a child component. |
| `TabInto` | method | `(TraversalRequest request) → bool` | Moves focus into the component. |
| `TranslateAccelerator` | method | `(ref MSG msg, ModifierKeys modifiers) → bool` | Handles a shortcut key. |
| `TranslateChar` | method | `(ref MSG msg, ModifierKeys modifiers) → bool` | Handles a typed character. |

</details>

<details>
<summary><code>MSG</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `hwnd` | property | `nint` | The window handle. |
| `lParam` | property | `nint` | The second extra value. |
| `message` | property | `int` | The message number. |
| `pt_x` | property | `int` | The pointer position across. |
| `pt_y` | property | `int` | The pointer position down. |
| `time` | property | `int` | The time the message was sent. |
| `wParam` | property | `nint` | The first extra value. |

</details>

> [!IMPORTANT]
> **Limit: messages come from Windows only.** The dispatcher reads operating system messages only on Windows. On Linux and macOS the message events do not fire from the system.

## Weak events

A normal event keeps its subscriber alive as long as the source lives. A **weak event** lets the subscriber be cleaned up from memory without unsubscribing. Use one when a long-lived object raises events to short-lived screens.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `WeakEventManager` | class | Base class for weak event managers. `WeakEventManager<TEventSource, TEventArgs>` works for any event by name. | `AddHandler`, `RemoveHandler`, `StartListening`, `StopListening` |
| `IWeakEventListener` | interface | An object that receives weak events. | `ReceiveWeakEvent` |
| `PropertyChangedEventManager` | class | Weak `PropertyChanged`, for one property name. | `AddHandler`, `RemoveHandler` |
| `CollectionChangedEventManager` | class | Weak `CollectionChanged`. It is in `System.Collections.Specialized`. | `AddHandler`, `RemoveHandler` |
| `CurrentChangedEventManager` | class | Weak `CurrentChanged` of a collection view. | `AddHandler`, `RemoveHandler` |
| `CurrentChangingEventManager` | class | Weak `CurrentChanging` of a collection view. | `AddHandler`, `RemoveHandler` |
| `ErrorsChangedEventManager` | class | Weak `ErrorsChanged` of a validating object. | `AddHandler`, `RemoveHandler` |

<details>
<summary><code>CollectionChangedEventManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddHandler` | static method | `(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler) → void` | Adds a handler to `CollectionChanged` without keeping it alive. A `null` argument throws `ArgumentNullException`. |
| `AddListener` | static method | `(INotifyCollectionChanged source, IWeakEventListener listener) → void` | Adds an `IWeakEventListener` instead of a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveHandler` | static method | `(INotifyCollectionChanged source, EventHandler<NotifyCollectionChangedEventArgs> handler) → void` | Removes a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveListener` | static method | `(INotifyCollectionChanged source, IWeakEventListener listener) → void` | Removes a listener. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>CurrentChangedEventManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddHandler` | static method | `(ICollectionView source, EventHandler<EventArgs> handler) → void` | Adds a handler to `CurrentChanged` of a view. A `null` argument throws `ArgumentNullException`. |
| `AddListener` | static method | `(ICollectionView source, IWeakEventListener listener) → void` | Adds an `IWeakEventListener` instead of a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveHandler` | static method | `(ICollectionView source, EventHandler<EventArgs> handler) → void` | Removes a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveListener` | static method | `(ICollectionView source, IWeakEventListener listener) → void` | Removes a listener. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>CurrentChangingEventManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddHandler` | static method | `(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler) → void` | Adds a handler to `CurrentChanging` of a view. A `null` argument throws `ArgumentNullException`. |
| `AddListener` | static method | `(ICollectionView source, IWeakEventListener listener) → void` | Adds an `IWeakEventListener` instead of a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveHandler` | static method | `(ICollectionView source, EventHandler<CurrentChangingEventArgs> handler) → void` | Removes a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveListener` | static method | `(ICollectionView source, IWeakEventListener listener) → void` | Removes a listener. A `null` argument throws `ArgumentNullException`. |

</details>

<details>
<summary><code>PropertyChangedEventManager</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddHandler` | static method | `(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName) → void` | Adds a handler for one property name. A `null` argument throws `ArgumentNullException`. |
| `AddListener` | static method | `(INotifyPropertyChanged source, IWeakEventListener listener, string propertyName) → void` | Adds an `IWeakEventListener` instead of a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveHandler` | static method | `(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName) → void` | Removes a handler. A `null` argument throws `ArgumentNullException`. |
| `RemoveListener` | static method | `(INotifyPropertyChanged source, IWeakEventListener listener, string propertyName) → void` | Removes a listener. A `null` argument throws `ArgumentNullException`. |

</details>

```csharp
PropertyChangedEventManager.AddHandler(model, OnNameChanged, nameof(Person.Name));
```

Reactive subscriptions are another choice. You dispose them when you are done. See [subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md).

## Collection views (`System.ComponentModel`)

[Collection views](../data/collection-views.md) teaches these types.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ICollectionView` | interface | The view itself. | `Filter`, `SortDescriptions`, `GroupDescriptions`, `CurrentItem`, `MoveCurrentToNext`, `Refresh`, `DeferRefresh` |
| `ICollectionViewFactory` | interface | A list that builds its own view. | `CreateView` |
| `ICollectionViewLiveShaping` | interface | A view that re-sorts or re-groups when a property changes. | `IsLiveSorting`, `IsLiveFiltering`, `LiveSortingProperties` |
| `IEditableCollectionView` | interface | Adds, edits and removes items through the view. | `AddNew`, `CommitNew`, `EditItem`, `CommitEdit`, `CancelEdit`, `Remove` |
| `IEditableCollectionViewAddNewItem` | interface | Adds an object you created yourself. | `CanAddNewItem`, `AddNewItem` |
| `IItemProperties` | interface | Lists the properties of the items. | `ItemProperties` |
| `ItemPropertyInfo` | class | The name and type of one item property. | `Name`, `PropertyType`, `Descriptor` |
| `SortDescription` | struct | Sort by one property in one direction. | `PropertyName`, `Direction` |
| `SortDescriptionCollection` | class | The ordered list of sort rules. | `Add`, `Clear` |
| `GroupDescription` | class | Base class that says how to split items into groups. | `GroupNameFromItem`, `NamesMatch`, `SortDescriptions` |
| `NewItemPlaceholderPosition` | enum | Where the empty row for a new item goes. | Values: `None`, `AtBeginning`, `AtEnd` |
| `CurrentChangingEventArgs` | class | Data for a change of current item. | `Cancel`, `IsCancelable` |
| `CurrentChangingEventHandler` | delegate | Handles that event. | |

## Property descriptors (`System.ComponentModel`)

A **descriptor** is an object that describes a property while the app runs. Tools and data binding use it.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DependencyPropertyDescriptor` | class | Describes a dependency property and lets you watch it change. | `FromProperty`, `FromName`, `AddValueChanged`, `RemoveValueChanged` |
| `PropertyFilterAttribute` | class | Says which properties a listing should include. | `Filter` |
| `PropertyFilterOptions` | enum | The filter choices. You can combine values. | Values: `None`, `Invalid`, `SetValues`, `UnsetValues`, `Valid`, `All` |

<details>
<summary><code>PropertyFilterAttribute</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Default` | static field | `PropertyFilterAttribute` | A filter that includes every property. |
| `Filter` | property | `PropertyFilterOptions (get only)` | The chosen property groups. |

</details>

<details>
<summary><code>DependencyPropertyDescriptor</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DependencyProperty` | property | `DependencyProperty (get only)` | The dependency property being described. |
| `DesignerCoerceValueCallback` | property | `CoerceValueCallback` | A coerce method that designers add to the property. |
| `IsAttached` | property | `bool (get only)` | `true` when this describes an attached property. |
| `Metadata` | property | `PropertyMetadata (get only)` | The metadata for the class. |
| `FromName` | static method | `(string name, Type ownerType, Type targetType) → DependencyPropertyDescriptor`<br>`(string name, Type ownerType, Type targetType, bool ignorePropertyType) → DependencyPropertyDescriptor` | Finds the descriptor by name and owner type. A `null` or unknown argument throws `ArgumentNullException` or `ArgumentException`. |
| `FromProperty` | static method | `(PropertyDescriptor property) → DependencyPropertyDescriptor`<br>`(DependencyProperty dependencyProperty, Type targetType) → DependencyPropertyDescriptor` | Finds the descriptor of a dependency property, or `null`. Throws `ArgumentException` when the target type is not a `DependencyObject`. |

</details>

> [!TIP]
> **Prefer `ObserveValue` to `AddValueChanged`.** It is a simpler way to react to a property change. Dispose the subscription when you finish.

## Data source providers (`System.Windows.Data`)

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataSourceProvider` | class | Base class for objects that load data for binding, such as `ObjectDataProvider`. | `Data`, `Error`, `Refresh`, `DeferRefresh`, `DataChanged`, `OnQueryFinished` |

<details>
<summary><code>DataSourceProvider</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Data` | property | `object (get only)` | The last result. |
| `Dispatcher` | protected property | `Dispatcher` | The dispatcher that publishes results. |
| `Error` | property | `Exception (get only)` | The last error, or `null`. |
| `IsInitialLoadEnabled` | property | `bool` | Runs the first query by itself. The default is `true`. |
| `IsRefreshDeferred` | protected property | `bool (get only)` | `true` while refreshes are delayed. |
| `DataChanged` | event | `EventHandler` | Raised when a result arrives. |
| `PropertyChanged` | protected event | `PropertyChangedEventHandler` | Raised when a property of the provider changes. |
| `BeginInit` | protected method | `() → void` | Starts a block in which queries wait. |
| `BeginQuery` | protected method | `() → void` | Override to run your query. |
| `DeferRefresh` | method | `() → IDisposable` | Delays refreshes until you dispose the result. |
| `EndInit` | protected method | `() → void` | Ends that block. |
| `InitialLoad` | method | `() → void` | Runs the first query once. |
| `OnQueryFinished` | protected method | `(object newData) → void`<br>`(object newData, Exception error, DispatcherOperationCallback completionWork, object callbackArguments) → void` | Call it to publish a result or an error. |
| `Refresh` | method | `() → void` | Runs the query now. |

</details>

See [data providers](../data/data-providers.md).

## Tracing (`System.Diagnostics`)

Trace sources write diagnostic messages that help you find problems. See [debugging bindings](../data/debugging-bindings.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PresentationTraceSources` | class | Holds one trace source for each area, such as data binding. | `DataBindingSource`, `RoutedEventSource`, `ResourceDictionarySource`, `SetTraceLevel`, `Refresh` |
| `PresentationTraceLevel` | enum | How much detail to write for one object. | Values: `None`, `Low`, `Medium`, `High` |

<details>
<summary><code>PresentationTraceSources</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TraceLevelProperty` | static field | `DependencyProperty` | The attached property behind `SetTraceLevel`. |
| `AnimationSource` | static property | `TraceSource (get only)` | Trace messages about animation. |
| `DataBindingSource` | static property | `TraceSource (get only)` | Trace messages about bindings. |
| `DependencyPropertySource` | static property | `TraceSource (get only)` | Trace messages about dependency properties. |
| `DocumentsSource` | static property | `TraceSource (get only)` | Trace messages about documents. |
| `FreezableSource` | static property | `TraceSource (get only)` | Trace messages about freezable objects. |
| `HwndHostSource` | static property | `TraceSource (get only)` | Trace messages about `HwndHost`. |
| `MarkupSource` | static property | `TraceSource (get only)` | Trace messages about markup. |
| `NameScopeSource` | static property | `TraceSource (get only)` | Trace messages about name scopes. |
| `ResourceDictionarySource` | static property | `TraceSource (get only)` | Trace messages about resources. |
| `RoutedEventSource` | static property | `TraceSource (get only)` | Trace messages about routed events. |
| `ShellSource` | static property | `TraceSource (get only)` | Trace messages about shell features. |
| `GetTraceLevel` | static method | `(object element) → PresentationTraceLevel` | Reads the trace level of one object. |
| `Refresh` | static method | `() → void` | Reads the trace settings again. |
| `SetTraceLevel` | static method | `(object element, PresentationTraceLevel traceLevel) → void` | Sets the trace level of one object. |

</details>

## XAML helpers (`System.Windows.Markup`, `System.Windows.Markup.Primitives`)

These types support the XAML loader and writer. See [XAML](../fundamentals/xaml.md) and the [System.Xaml reference](system-xaml.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `MarkupObject` | class | Describes one object as XAML would write it. | `ObjectType`, `Instance`, `Properties` |
| `MarkupProperty` | class | Describes one property of a `MarkupObject`. | `Name`, `Value`, `StringValue`, `IsContent`, `Items` |
| `ServiceProviders` | class | A simple service list you pass to markup extensions. `AddService` throws `ArgumentException` when another service already uses that type. | `AddService`, `GetService` |
| `DesignerSerializationOptions` | enum | Tells a designer how to save a property. | Values: `SerializeAsAttribute` |
| `DesignerSerializationOptionsAttribute` | class | Applies those options to a member. Its constructor throws `InvalidEnumArgumentException` for any value but `SerializeAsAttribute`. | `DesignerSerializationOptions` |
| `InternalTypeHelper` | class | Infrastructure used by compiled XAML to reach non-public types. | |
| `IReceiveMarkupExtension` | interface | Obsolete. WPF no longer uses it. Do not use it. | |

<details>
<summary><code>IReceiveMarkupExtension</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ReceiveMarkupExtension` | method | `(string property, MarkupExtension markupExtension, IServiceProvider serviceProvider) → void` | Receives a markup extension for a property. Obsolete. Do not use it. |

</details>

<details>
<summary><code>InternalTypeHelper</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddEventHandler` | protected method | `(EventInfo eventInfo, object target, Delegate handler) → void` | Attaches an event handler on a non-public type. |
| `CreateDelegate` | protected method | `(Type delegateType, object target, string handler) → Delegate` | Creates a delegate on a non-public method. |
| `CreateInstance` | protected method | `(Type type, CultureInfo culture) → object` | Creates a non-public type. |
| `GetPropertyValue` | protected method | `(PropertyInfo propertyInfo, object target, CultureInfo culture) → object` | Reads a non-public property. |
| `SetPropertyValue` | protected method | `(PropertyInfo propertyInfo, object target, object value, CultureInfo culture) → void` | Writes a non-public property. |

</details>

<details>
<summary><code>MarkupObject</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Attributes` | property | `AttributeCollection (get only)` | The .NET attributes of the object. |
| `Instance` | property | `object (get only)` | The object. |
| `ObjectType` | property | `Type (get only)` | Its type. |
| `Properties` | property | `IEnumerable<MarkupProperty> (get only)` | The properties to save. |
| `AssignRootContext` | method | `(IValueSerializerContext context) → void` | Sets the context value serializers use. |

</details>

<details>
<summary><code>MarkupProperty</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Attributes` | property | `AttributeCollection (get only)` | The attributes of the property. |
| `DependencyProperty` | property | `DependencyProperty (get only)` | The dependency property, or `null` for a plain property. |
| `IsAttached` | property | `bool (get only)` | `true` for an attached property. |
| `IsComposite` | property | `bool (get only)` | `true` when the value is made of objects. |
| `IsConstructorArgument` | property | `bool (get only)` | `true` when the value goes to a constructor. |
| `IsContent` | property | `bool (get only)` | `true` for the content property. |
| `IsKey` | property | `bool (get only)` | `true` for a dictionary key. |
| `IsValueAsString` | property | `bool (get only)` | `true` when the value can be written as text. |
| `Items` | property | `IEnumerable<MarkupObject> (get only)` | The objects that make up the value. |
| `Name` | property | `string (get only)` | A name for messages. |
| `PropertyDescriptor` | property | `PropertyDescriptor (get only)` | The .NET property description, or `null`. |
| `PropertyType` | property | `Type (get only)` | The type. |
| `StringValue` | property | `string (get only)` | The value as text. |
| `TypeReferences` | property | `IEnumerable<Type> (get only)` | The types named in the text. |
| `Value` | property | `object (get only)` | The value now. |

</details>

## Package files (`System.IO.Packaging`)

A **package** is a ZIP file with named parts inside, such as a `.docx` file. .NET provides the basic package types. These types add signatures and the older compound file format. A **compound file** is a single file that holds folders and files inside it.

### Digital signatures

A **digital signature** shows who signed a file and whether it changed afterward.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PackageDigitalSignatureManager` | class | Signs a package and checks its signatures. | `Sign`, `VerifySignatures`, `Signatures`, `Countersign`, `RemoveSignature`, `CertificateSelector` |
| `PackageDigitalSignature` | class | One signature in a package. | `Verify`, `Signer`, `SigningTime`, `SignedParts` |
| `CertificateEmbeddingOption` | enum | Where the certificate is stored. | Values: `InCertificatePart`, `InSignaturePart`, `NotEmbedded` |
| `VerifyResult` | enum | The outcome of a check. | Values: `Success`, `InvalidSignature`, `CertificateRequired`, `InvalidCertificate`, `ReferenceNotFound`, `NotSigned` |
| `SignatureVerificationEventArgs` | class | Data about a signature that failed. | `Signature`, `VerifyResult` |
| `InvalidSignatureEventHandler` | delegate | Handles a failed check. | |

> [!WARNING]
> **Watch out: no certificate picker on Linux or macOS.** Calling `Sign` without a certificate opens the Windows picker on Windows. On other systems, set `CertificateSelector` or pass a certificate. Otherwise the call throws `PlatformNotSupportedException`.

### Compound files and encrypted envelopes

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `EncryptedPackageEnvelope` | class | A compound file that holds an encrypted package. | `Open`, `Create`, `CreateFromPackage`, `IsEncryptedPackageEnvelope`, `GetPackage`, `StorageInfo`, `PackageProperties` |
| `RightsManagementInformation` | class | The licenses stored inside an envelope. | `LoadPublishLicense`, `SavePublishLicense`, `LoadUseLicense`, `SaveUseLicense` |
| `StorageInfo` | class | A folder inside a compound file. | `CreateStream`, `CreateSubStorage`, `GetStreams`, `GetSubStorages` |
| `StreamInfo` | class | A file inside a compound file. | `GetStream`, `Name`, `CompressionOption` |

> [!IMPORTANT]
> **Limit: envelope properties.** Some updates to the document properties of an envelope throw `NotSupportedException`. An example is a property update that would grow the property data past 16 MiB.

## Rights management (`System.Security.RightsManagement`)

**Rights management** encrypts a document and limits what each person may do with it. These types use the Microsoft Active Directory Rights Management client, which exists on Windows only. It is an old feature, so do not build new apps on it unless you must read protected files.

> [!IMPORTANT]
> **Limit: Windows only.** On Linux and macOS, operations that need the service throw `PlatformNotSupportedException`. On Windows the client library `msdrm.dll` must be present.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SecureEnvironment` | class | A session that signs in a user for rights management. | `Create`, `IsUserActivated`, `GetActivatedUsers`, `RemoveActivatedUser` |
| `UnsignedPublishLicense` | class | A list of rights that is not signed yet. | `Grants`, `Owner`, `Sign` |
| `PublishLicense` | class | A signed list of rights for a document. | `AcquireUseLicense`, `ContentId`, `DecryptUnsignedPublishLicense` |
| `UseLicense` | class | One user's permission to open a document. | `Bind`, `Owner`, `ApplicationData` |
| `CryptoProvider` | class | Encrypts and decrypts once a use license is bound. | `Encrypt`, `Decrypt`, `CanEncrypt`, `CanDecrypt`, `BoundGrants` |
| `ContentUser` | class | A person who can hold rights. | `Name`, `AuthenticationType`, `AnyoneUser`, `OwnerUser` |
| `ContentGrant` | class | One right given to one user, with start and end dates. | `User`, `Right`, `ValidFrom`, `ValidUntil` |
| `ContentRight` | enum | A single permission. | `View`, `Edit`, `Print`, `Extract`, `ObjectModel`, `Owner`, `ViewRightsData`, `Forward`, `Reply`, `ReplyAll`, `Sign`, `DocumentEdit`, `Export` |
| `LocalizedNameDescriptionPair` | class | A name and description for one language. | `Name`, `Description` |
| `AuthenticationType` | enum | How a user proves who they are. | Values: `Windows`, `Passport`, `WindowsPassport`, `Internal`. Passport was an old Microsoft account system. |
| `UserActivationMode` | enum | Whether a sign-in is kept. | Values: `Permanent`, `Temporary` |
| `RightsManagementException` | class | The error these types throw. | `FailureCode` |
| `RightsManagementFailureCode` | enum | The reason for a failure. | Such as `Success`, `NoLicense`, `NoConnect`, `RightNotGranted`, `AuthenticationFailed` |

## Native AOT registration (`RPF`)

Some WPF features look up types by name at run time. [Native AOT and trimming](../platform/native-aot-and-trimming.md) can remove those types, so RPF keeps a registry of them. The build generates most registrations for you.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RuntimeTypeRegistry` | class | Records the types and property lists that must survive trimming. | `RegisterTypeName`, `RegisterInitializer`, `RegisterPropertyLookup`, `GetConverter`, `ReflectionFallbackEnabled` |
| `RuntimeTypeRegistration<T>` | class | Keeps the text conversion of the type `T` working after trimming. | `RegisterConverter` |
| `RuntimeEnumRegistration<TEnum>` | class | Registers an enum so its values can be read without reflection. | `Register` |
| `RuntimeTypeRegistrationException` | class | The error for a missing registration. Its message names the call to add. | `Message` |

<details>
<summary><code>RuntimeTypeRegistry</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ReflectionFallbackEnabled` | static property | `bool (get only)` | `true` when types may be found by reflection. |
| `EnsureInitialized` | static method | `(Type type) → void` | Runs the static constructor of a type. A `null` type throws `ArgumentNullException`. Trimmed apps that did not register the type get `RuntimeTypeRegistrationException`. |
| `GetConverter` | static method | `(Type type) → TypeConverter` | Returns the text converter of a type. A `null` argument throws `ArgumentNullException`. |
| `GetConverterForInstance` | static method | `(object instance) → TypeConverter` | Returns the text converter of one object. A `null` argument throws `ArgumentNullException`. |
| `GetCustomTypeProperties` | static method | `(Type type) → PropertyInfo[]?` | Returns the properties of a custom type provider. Trimmed apps that did not register the type get `RuntimeTypeRegistrationException`. |
| `GetParsingType` | static method | `(Type type) → Type` | Returns the type whose `Parse` methods are kept. A `null` argument throws `ArgumentNullException`. |
| `GetPropertiesForInstance` | static method | `(object instance) → PropertyDescriptorCollection` | Returns the property descriptions of an object. A `null` argument throws `ArgumentNullException`. |
| `GetPropertiesForType` | static method | `(Type type) → PropertyDescriptorCollection` | Returns the property descriptions of a type. A `null` argument throws `ArgumentNullException`. |
| `GetPublicProperty` | static method | `(Type type, string name) → PropertyInfo?` | Finds one public property. A missing registration throws `RuntimeTypeRegistrationException`. A `null` argument throws `ArgumentNullException`. |
| `RegisterAttributeProviderType` | static method | `(string typeName, Type type) → void` | Names the type for an attribute provider string. A `null` argument throws `ArgumentNullException`. |
| `RegisterCustomTypeProperties` | static method | `(Type type, Func<PropertyInfo[]?> getProperties) → void` | Supplies the properties of a custom type. A `null` argument throws `ArgumentNullException`. |
| `RegisterDirectPropertyDescriptor` | static method | `(Type componentType, string propertyName, Func<PropertyDescriptor> factory) → void` | Supplies one property that listing hides. A `null` argument throws `ArgumentNullException`. An empty property name throws `ArgumentException`. |
| `RegisterInitializer` | static method | `(Type type) → void`<br>`(Type type, Action initializer) → void` | Runs setup code when a type is first used. A `null` argument throws `ArgumentNullException`. |
| `RegisterMissingAttributeProviderType` | static method | `(string typeName) → void` | Says a provider name has no type. A `null` argument throws `ArgumentNullException`. |
| `RegisterNoSpecialMethods` | static method | `(Type type) → void` | Says a type has no `Reset` or `ShouldSerialize` methods. A `null` argument throws `ArgumentNullException`. |
| `RegisterPropertyLookup` | static method | `(Type type) → void` | Keeps the properties of a type for bindings. A `null` argument throws `ArgumentNullException`. |
| `RegisterPublicMethodLookup` | static method | `(Type type) → void` | Keeps the public methods of a type. A `null` argument throws `ArgumentNullException`. |
| `RegisterReflectionTypeInput` | static method | `(Type type) → void` | Keeps a type for type description providers. |
| `RegisterSpecialMethodInput` | static method | `(Type type) → void` | Keeps a type for convention method lookup. A `null` argument throws `ArgumentNullException`. |
| `RegisterSpecialMethodLookup` | static method | `(Type type) → void` | Keeps the convention methods of a type. A `null` argument throws `ArgumentNullException`. |
| `RegisterStaticPropertyChanged` | static method | `(Type type, Action<PropertyChangedEventHandler> subscribe, Action<PropertyChangedEventHandler> unsubscribe) → void` | Tells bindings how to follow static properties. A `null` argument throws `ArgumentNullException`. |
| `RegisterTypeName` | static method | `(Type type) → void` | Lets a type be found by name. A `null` argument throws `ArgumentNullException`. |
| `TryGetRegisteredParsingType` | static method | `(Type type, out Type? parsingType) → bool` | Looks up a type registered for parsing. A `null` argument throws `ArgumentNullException`. |
| `TryGetRegisteredType` | static method | `(Assembly assembly, string fullName, out Type? type) → bool` | Looks up a registered type by name. A `null` argument throws `ArgumentNullException`. |

</details>

## See also

- [Fundamentals](../fundamentals/README.md)
- [System.Xaml reference](system-xaml.md)
- [Platform](../platform/README.md)
