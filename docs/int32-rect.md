# Integer rectangles

`System.Windows.Int32Rect` stores mutable `int` coordinates and dimensions. Construction and property assignment accept the full integer range, including negative widths and heights.

```csharp
var rectangle = new Int32Rect(10, 20, 320, 200);
rectangle.Width = -1; // Accepted; HasArea is now false.
```

`Empty` is the all-zero value, equal to `default(Int32Rect)`. `IsEmpty` requires all four components to be zero. A rectangle with zero dimensions and a nonzero coordinate is not empty. `HasArea` requires both dimensions to be positive. Equality compares all four components; hashing XORs their integer hash codes. The struct implements `IFormattable` explicitly and does not add `IEquatable<Int32Rect>`.

`Parse` accepts four invariant integer tokens or the case-sensitive token `Empty`. Formatting emits `Empty` for the all-zero value and otherwise uses the supplied culture's list separator and numeric formatting. `Int32RectConverter` parses invariant text regardless of its culture argument and formats using that culture. `Int32RectValueSerializer` uses invariant text and is discoverable through `ValueSerializer`; the converter is registered for `TypeDescriptor` discovery.

## Dated validation and limits

The 2026-10-16 root review of the frozen `geometry-int32-rect-composed-v16` actor passed one focused test comparing all **5,008** observations from an unchanged, canonical-reference-compiled caller against genuine managed WPF 10.0.12 WindowsBase. Cases cover mutation and integer extremes, empty and area predicates and their boolean branches, equality and hashing, invalid parsing, cultures and custom format providers, converter failures, and converter/serializer discovery. The canonical 10.0.13 public declaration comparison covers all three types, including attribute constructor signatures, public/protected members and fields, interfaces, parameter names and nullable metadata.

There are two explicit metadata qualifications. Genuine WPF 10.0.12 reports public `Type.IsSerializable == true`; the 10.0.13 reference and this product have the flag unset. Product metadata follows the canonical reference baseline. The raw reference `Int32Rect` ClassLayout has `Size=1`, a stripped reference stub; the product records `Size=0`, allowing natural managed layout. Both record packing size zero. The declaration comparison preserves packing but removes the reference stub size; it does not assert byte-for-byte layout metadata equality. Neither distinction is hidden by the behavioral row comparison.

One unfiltered actual-assembly Cobertura report covered the three complete new source files: **43/43 executable lines and 34/34 branches**. This is a frozen family result, not a repository-wide percentage or a claim of native Windows behavior. The [validation README](../validation/Int32RectParity/README.md) identifies root versus worker evidence, immutable assembly/caller checks, retained source guidance and reproducible commands.
