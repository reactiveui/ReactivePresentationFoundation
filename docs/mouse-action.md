# Mouse actions and text conversion

RPF supplies `System.Windows.Input.MouseAction`, `MouseActionConverter`, and `MouseActionValueSerializer` in PresentationCore. The enum uses byte storage and defines `None = 0`, `LeftClick = 1`, `RightClick = 2`, `MiddleClick = 3`, `WheelClick = 4`, `LeftDoubleClick = 5`, `RightDoubleClick = 6`, and `MiddleDoubleClick = 7`. Its converter and serializer attributes use their `Type` constructors, as in the canonical WPF declaration.

```csharp
using System.ComponentModel;
using System.Windows.Input;

var converter = TypeDescriptor.GetConverter(typeof(MouseAction));
var action = (MouseAction)converter.ConvertFromInvariantString(" leftclick ");
var text = converter.ConvertToInvariantString(action); // "LeftClick"
```

The converter accepts strings, trims Unicode whitespace, and matches the names with ordinal case-insensitive comparison. Empty or whitespace-only text produces `None`; converting `None` back to text produces an empty string. Numeric text, comma-separated names, embedded null characters, and unknown names throw `NotSupportedException`. Non-string inputs also throw `NotSupportedException`. Culture does not change these name conversions.

`CanConvertTo` has an unusual context requirement: the destination must be `string`, the context and its `Instance` must be non-null, and the cast instance must have a defined action value. It reads `Instance` once for the null check and again for the cast, so changing or throwing getters remain observable. A null context therefore reports false even though a direct `ConvertTo` can convert an action without a context. `CanConvertFrom` checks only whether the source type is `string`.

Direct conversion to text casts the boxed value to `MouseAction`. The CLR also permits a boxed underlying `byte` through that cast: `(byte)1` becomes `"LeftClick"`, while a boxed `int` or string throws `InvalidCastException`. Undefined byte values 8–255 throw `InvalidEnumArgumentException` with parameter `value`; converting a null value to text throws `NotSupportedException`. A null destination type throws `ArgumentNullException` with parameter `destinationType`. The same byte-cast behavior applies to the context instance used by `CanConvertTo`.

The serializer's capability methods and conversion methods have different roles. `CanConvertFromString` always returns true, including for null and invalid text. `CanConvertToString` requires an actual boxed `MouseAction` in the defined range; it reports false for a boxed byte. Each conversion obtains the current `TypeDescriptor` converter afresh. Reading calls `ConvertFromString(value)` and writing calls `ConvertToInvariantString(value)`, so a registered provider can replace behavior and its return values and exceptions propagate. The supplied serializer context is ignored; the delegated converter receives a null context, and writing uses invariant culture. Capability checks do not consult that converter.

The frozen 2026-10-16 evidence compares all three public declarations with Microsoft.WindowsDesktop.App.Ref 10.0.13, including attribute constructor signatures, member flags, parameter names and nullable-oblivious signatures. Root's independent replay passed both focused tests in plain and collector runs. A single unfiltered actual-DLL coverage report covered the entire converter and serializer: 40/40 executable lines and 41/41 branches. The enum has no executable implementation and its coverage is N/A. These are bounded family results, not a whole-product parity percentage.

Genuine Desktop 10.0.12 public construction was attempted but blocked by PresentationCore's native CRT initialization on Linux. Behavior follows retained public MIT [WPF v10.0.0 source](https://github.com/dotnet/wpf/tree/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command), with original files, URLs and hashes retained. This does not establish native WPF runtime equivalence or mouse input/gesture integration. See the [validation record and replay instructions](../validation/MouseAction/README.md) for provenance, raw evidence, identity checks and limitations.
