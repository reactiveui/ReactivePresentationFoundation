# Member conventions

Many members follow a naming pattern that means the same thing on every type. This page explains each pattern once. The reference pages do not repeat these members in every row.

> [!NOTE]
> **Read this page first.** When a reference row does not list a member you see in your editor, the member most likely follows one of the patterns below.

## Members that come in pairs

| Pattern | Example | What it means |
| --- | --- | --- |
| `X` and `XProperty` | `Width` and `WidthProperty` | `X` is the property you read and set. `XProperty` is the identifier of the dependency property behind it. You pass the identifier to `SetBinding`, `GetValue`, `SetValue` and to animations. |
| `XPropertyKey` | `ActualWidthPropertyKey` | The key that lets the owning class set a read-only dependency property. Only the owner uses it. |
| `X` and `XEvent` | `Click` and `ClickEvent` | `X` is the event you subscribe to. `XEvent` is the identifier of the routed event behind it. You pass the identifier to `AddHandler`, `RemoveHandler` and `EventTrigger`. |
| `X` and `PreviewX` | `KeyDown` and `PreviewKeyDown` | `PreviewX` is the tunneling event. It runs first, from the window down to the source. `X` is the bubbling event. It runs second, from the source up. |
| `GetX` and `SetX` (static) | `Grid.GetRow` and `Grid.SetRow` | The two accessors of the attached property `X`. `SetX(element, value)` stores the value on another element. `GetX(element)` reads it back. |
| `OnX` | `OnClick`, `OnRender` | A method the class calls when `X` happens. A derived class overrides it to react without subscribing to the event. Call the base method unless you mean to replace the behavior. |
| `OnXChanged` | `OnContentChanged` | A method the class calls after property `X` changes. It receives the old value and the new value. |
| `X` and `XCore` | `Measure` and `MeasureCore` | `X` is the public method. `XCore` is the protected method that does the work. A derived class overrides `XCore`. Automation peers use this pattern for every member, such as `GetName` and `GetNameCore`. |
| `X` and `XOverride` | `Measure` and `MeasureOverride` | The same idea for layout. A panel overrides `MeasureOverride` and `ArrangeOverride`. See [layout](../fundamentals/layout.md). |
| `ShouldSerializeX` | `ShouldSerializeText` | Tells a XAML writer whether property `X` holds a value worth saving. Application code does not call it. |

## Members every type of a kind has

| Kind of type | Members | What they do |
| --- | --- | --- |
| Any type | `Equals`, `GetHashCode`, `ToString` | Standard .NET members. A value type such as `Point` compares its values. `ToString` gives the same text that XAML accepts for that type. |
| Value types that XAML can read | `Parse` | Turns the text form into a value, such as `Thickness` from `"4,2"`. |
| Collections | `Add`, `Remove`, `RemoveAt`, `Insert`, `Clear`, `Contains`, `IndexOf`, `CopyTo`, `Count`, `IsReadOnly`, `IsFixedSize`, `GetEnumerator`, `SyncRoot`, `IsSynchronized` | The standard .NET list members. They do what they do on `List<T>`. |
| `Freezable` types | `Clone`, `CloneCurrentValue`, `GetAsFrozen`, `GetCurrentValueAsFrozen`, `CreateInstanceCore` | `Clone` makes a changeable copy. `CloneCurrentValue` copies the values an animation is showing now. The `Frozen` forms return a copy that cannot change. `CreateInstanceCore` is the protected method a derived class overrides so that cloning creates the right type. See [dependency properties](../fundamentals/dependency-properties.md). |
| Type converters | `CanConvertFrom`, `CanConvertTo`, `ConvertFrom`, `ConvertTo` | A type converter turns text into a value and back. XAML uses it to read attribute text. Application code rarely calls it. |
| Types that hold a system resource | `Dispose`, `Finalize` | `Dispose` releases the resource now. Call it, or use a `using` statement. `Finalize` is the safety net the runtime calls when you forget. |
| Types that save themselves as XML | `GetSchema`, `ReadXml`, `WriteXml` | The members of `IXmlSerializable`. A serializer calls them. |
| Exceptions and other serializable types | `GetObjectData` | A member of the old .NET binary serialization. Do not use it in new code. |

## Exceptions every member can throw

These two apply to every member. The reference rows do not repeat them.

| Exception | When a member throws it |
| --- | --- |
| `ArgumentNullException` | You pass `null` where the member needs a value. |
| `InvalidOperationException` | You call a member of a `DispatcherObject` from a thread other than the one that owns it. |

Every element and control is a `DispatcherObject`. `Dispatcher` and `CheckAccess` work from any thread. `CheckAccess` says whether your thread owns the object, and `VerifyAccess` throws when it does not. A frozen `Freezable` has no owner, so any thread can read it. See [threading](../fundamentals/threading.md).

## Members a derived class replaces

A row lists a member where a type first declares it. A derived type that overrides the member does not list it again. For example, every element overrides `MeasureOverride`, and the row for `FrameworkElement` explains it.

> [!WARNING]
> **Watch out: an override keeps the contract.** When you override `OnX` or `XCore`, the base class still expects the documented result. For example, `MeasureOverride` must return a size that is not infinite.
