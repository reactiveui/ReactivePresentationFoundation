# Stylus point values and descriptions

> **Status:** `System.Windows.Input.StylusPoint` and `StylusPointDescription` form a bounded accepted managed `PresentationCore` contract. They store and transform point data; RPF does not currently produce them from a stylus device or route stylus input.

`StylusPoint` is a mutable value type for an X/Y sample, a normalized pressure factor, a property description, and optional integer property values. `StylusPointDescription` is the ordered schema for those values. The existing [stylus property metadata guide](stylus-point-property.md) documents the `StylusPointProperty`, catalog, and `StylusPointPropertyInfo` types used below.

```csharp
using System.Windows.Input;

var tilt = new StylusPointProperty(
    new Guid("17d7e2f1-7b3d-4d9a-8d87-0aa9da22f445"),
    isButton: false);

var description = new StylusPointDescription(
[
    new StylusPointPropertyInfo(StylusPointProperties.X),
    new StylusPointPropertyInfo(StylusPointProperties.Y),
    new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
    new StylusPointPropertyInfo(tilt, -90, 90, StylusPointPropertyUnit.Degrees, 1.0F),
    new StylusPointPropertyInfo(StylusPointProperties.TipButton),
]);

var sample = new StylusPoint(12.5, 8.25, 0.75F, description, [15, 1]);
var copied = sample;
copied.SetPropertyValue(tilt, 20);

// Public optional-property writes copy the packed data first.
Console.WriteLine(sample.GetPropertyValue(tilt)); // 15
Console.WriteLine(copied.GetPropertyValue(tilt)); // 20
```

## Point construction and mutation

The two-coordinate constructor stores pressure `0.5F`. In contrast, `default(StylusPoint)` has zero coordinates and stored pressure `0.0F`. Its `Description` getter lazily creates and then retains the default three-property description.

X and Y accept finite values and infinities. Values outside the supported bounds are clamped to `MinXY` (`-81164736.32125960`) or `MaxXY` (`81164736.28346430`); NaN is rejected. The public pressure constructor and setter reject values below zero or above one, but preserve NaN because the canonical comparisons do not classify it as out of range. Trusted internal paths can retain pressure outside the public range; the public getter clamps those values to zero or one.

The five-argument constructor requires a non-null description. When the description contains optional properties, it also requires one input integer for every optional property. Non-button values are stored individually. Consecutive button values are each supplied as zero or one, then packed into the final internal integer. Public writes to optional values and buttons clone that internal array before mutation, so changing a copied struct does not change the original. X, Y, and pressure writes update scalar fields directly.

`GetPropertyValue` returns integer X and Y projections, converts normal pressure using its description metadata, reads optional integers, and unpacks buttons as zero or one. `SetPropertyValue` accepts integer X/Y values, converts normal pressure through its metadata, stores optional values, and accepts only zero or one for a button. `ToPoint()` and the explicit `Point` conversion retain only X and Y.

## Description rules

The default description contains X, Y, and NormalPressure, in that order. A custom description must begin with the same three property identifiers. Later identifiers must be unique, and all button properties must form one trailing group of at most 31 entries. Construction copies the sequence into an array while retaining each supplied `StylusPointPropertyInfo` object. `GetStylusPointProperties()` returns a fresh read-only wrapper over that stored array.

`AreCompatible` requires equal property counts and the same ordered optional property identifiers and button classifications. Optional ranges, units, and resolutions do not affect compatibility. `GetCommonDescription` starts with the second argument's required metadata, intersects optional compatible properties in the first argument's order, and retains the matching metadata objects from the second argument. `IsSubsetOf` checks property identifiers without requiring the same order or metadata values.

## Equality and hash behavior

Point equality compares the exact stored X, Y, and pressure values, then optional data. Separate description objects are accepted when `AreCompatible` returns true. NaN pressure therefore makes even a value compared with itself unequal under the canonical scalar comparison.

The WPF-compatible hash algorithm includes `StylusPointDescription.GetHashCode()`, while the description class retains object-identity hashing. Equal points backed by different compatible description instances can therefore produce different hash codes. The struct is mutable, and merely reading a default value's lazy `Description` can also change its hash contribution. Do not use a `StylusPoint` as a hash key while it can be mutated, and do not assume compatible description instances yield interchangeable hash keys.

## Validation and exceptions

The public surface preserves these observable validation details:

| Operation | Failure | Exception and parameter |
| --- | --- | --- |
| Point construction | X or Y is NaN | `ArgumentOutOfRangeException`, `x` or `y` |
| X/Y property assignment | value is NaN | `ArgumentOutOfRangeException`, `X` or `Y` |
| Public pressure construction/assignment | value is below 0 or above 1 | `ArgumentOutOfRangeException`, `pressureFactor` or `PressureFactor` |
| Five-argument construction | null description | `ArgumentNullException`, `stylusPointDescription` |
| Five-argument construction | missing or wrong-length optional data | `ArgumentNullException` or `ArgumentException`, `additionalValues` |
| Button construction or assignment | value is outside 0 or 1 | `ArgumentOutOfRangeException`, `value` |
| Property access | null property | `ArgumentNullException`, `stylusPointProperty` |
| Read of unsupported property | identifier is absent | `ArgumentException`, `stylusPointProperty` |
| Write of unsupported property | identifier is absent | `ArgumentException`, `propertyId` |
| Description construction | null sequence | `ArgumentNullException`, `stylusPointPropertyInfos` |
| Description construction | required order, duplicate, button order, or count is invalid | `ArgumentException`, `stylusPointPropertyInfos` |
| Compatibility | either description is null | `ArgumentNullException`, `stylusPointDescription` |
| Common description / subset | an argument is null | `ArgumentNullException` with that public parameter's name |

`StylusPointDescription.GetPropertyInfo` has one inherited WPF diagnostic quirk for a missing property: it throws `ArgumentException("stylusPointProperty")`, so the text begins with that token and `ParamName` is null.

The current RPF implementation embeds the pinned English neutral WPF messages. Localized exception-resource execution against genuine Windows WPF remains on explicit **HOLD**; no localized-message parity claim is made.

## Compatibility boundary

These two types are passive managed values in `PresentationCore.dll` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The implementation includes canonical internal description and packet-layout helpers so later managed stylus components can consume the same representation. It does not supply `StylusPointCollection`, a `StylusDevice`, device discovery, HID or tablet packet translation, event registration or routing, capture, promotion to mouse input, operating-system services, or a native input backend.

The [dated validation dossier](validation/stylus-point-values-2026-10-19/README.md) records the WPF 10.0.13 authorities, exact-base technical seal, builds, tests, coverage, callers, metadata, mutations, package delivery, composition replay, and the remaining Windows-runtime and localization hold.
