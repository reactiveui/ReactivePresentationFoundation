# Stylus point property metadata

`System.Windows.Input.StylusPointProperty` identifies a stylus point property by a `Guid` and a button flag. The inheritable class belongs directly to canonical `PresentationCore`. Its public constructor is `StylusPointProperty(Guid identifier, bool isButton)`; `Id` and `IsButton` are getter-only, nonvirtual properties. It overrides `ToString()` and exposes the protected copy constructor `StylusPointProperty(StylusPointProperty stylusPointProperty)`. The reference contract is nullable-oblivious.

The constructor retains the identifier and flag after validating known identifiers. The internal identifier helper contains 22 genuine WPF identifiers. These names are diagnostic labels, not additional public members:

| Classification | Identifiers |
| --- | --- |
| Known buttons; require `isButton: true` | `TipButton`, `BarrelButton`, `SecondaryTipButton` |
| Known non-buttons; require `isButton: false` | `X`, `Y`, `Z`, `Width`, `Height`, `SystemTouch`, `PacketStatus`, `SerialNumber`, `NormalPressure`, `TangentPressure`, `ButtonPressure`, `XTiltOrientation`, `YTiltOrientation`, `AzimuthOrientation`, `AltitudeOrientation`, `TwistOrientation`, `PitchRotation`, `RollRotation`, `YawRotation` |

A classification mismatch throws `ArgumentException` with parameter name `isButton`. Unknown identifiers, including `Guid.Empty`, accept either flag and retain it unchanged. An unknown identifier is not assigned a known classification based on its name or other properties.

The protected constructor supports derived metadata classes. It rejects null with `ArgumentNullException` and parameter name `stylusPointProperty`, then applies the same classification validation before copying the two values. There is no writable property or virtual getter through which a derived class can supply replacement values.

`ToString()` produces the exact form `{Id=X, IsButton=False}` for the known X identifier. Known identifiers use the labels in the table; any custom identifier uses `Unknown`, for example `{Id=Unknown, IsButton=True}`. The diagnostic output does not print the raw GUID. Its labels and Boolean formatting are culture invariant.

The current source uses the pinned English neutral WPF messages for the two classification failures. Satellite resource localization remains a limitation: localized exception-message parity has not been established.

## Standard property catalog

`System.Windows.Input.StylusPointProperties` is the canonical static catalog in `PresentationCore`. Its complete public surface is exactly 22 `public static readonly StylusPointProperty` fields, with the names and classifications above. They are fields, not properties: there are no public getters or instance constructors. The field reference contract is nullable-oblivious.

Each field holds its own `StylusPointProperty` object with the corresponding genuine identifier and button flag. Repeated reads of one field return the same object; different fields hold distinct objects. Constructing equivalent metadata with `new StylusPointProperty(id, isButton)` creates another object. The current source uses field initializers and has no explicit static constructor, preserving the canonical `beforefieldinit` semantics confirmed by compiled metadata comparison.

Nineteen catalog entries are non-buttons, including `ButtonPressure`. Only `TipButton`, `BarrelButton` and `SecondaryTipButton` have `IsButton == true`.

## Property ranges, units and resolution

`System.Windows.Input.StylusPointPropertyInfo` is an inheritable class in canonical `PresentationCore`, deriving from `StylusPointProperty`. Its nullable-oblivious public contract declares:

```csharp
StylusPointPropertyInfo(StylusPointProperty stylusPointProperty)
StylusPointPropertyInfo(StylusPointProperty stylusPointProperty, int minimum, int maximum, StylusPointPropertyUnit unit, float resolution)
```

Its declared public properties are `int Minimum`, `int Maximum`, `StylusPointPropertyUnit Unit` and `float Resolution`, all with nonvirtual public getters. `Resolution` has an internal setter and is not publicly writable. `Id`, `IsButton` and `ToString()` are inherited. The internal defaults and unit-helper classes add no public API.

Both constructors copy the caller's identifier and button classification through the protected base constructor. Null throws `ArgumentNullException` with parameter `stylusPointProperty`. The one-argument constructor selects default metrics by known identifier, then by `IsButton` for unknown identifiers, including `Guid.Empty`. It creates a new Info object and retains the caller's identity; it does not return the shared default object or copy a fallback object's random identifier. Passing an existing Info uses its property identity to select defaults and ignores its supplied metrics.

The complete known defaults are:

| Properties | Minimum | Maximum | Unit | Resolution |
| --- | ---: | ---: | --- | ---: |
| X, Y, Z, Width, Height | `int.MinValue` | `int.MaxValue` | Centimeters | 1000 |
| SystemTouch | 0 | 1 | None | 1 |
| PacketStatus, SerialNumber, PitchRotation, RollRotation, YawRotation | `int.MinValue` | `int.MaxValue` | None | 1 |
| NormalPressure, TangentPressure, ButtonPressure | 0 | 1023 | None | 1 |
| XTiltOrientation, YTiltOrientation, AzimuthOrientation, TwistOrientation | 0 | 3600 | Degrees | 10 |
| AltitudeOrientation | -900 | 900 | Degrees | 10 |
| TipButton, BarrelButton, SecondaryTipButton | 0 | 1 | None | 1 |

Unknown non-buttons use the full signed integer range, None and resolution 1; unknown buttons use 0 through 1, None and resolution 1. Internal lookup returns stable shared known or fallback objects. The two fallback objects have randomly initialized identifiers; no canonical fallback GUID is promised.

The explicit-metrics constructor validates the base property first, then `unit`, `maximum` and `resolution`, in that order. The prerequisite enum defines None, Inches, Centimeters, Degrees, Radians, Seconds, Pounds and Grams. Values outside that contiguous range throw `InvalidEnumArgumentException` with parameter `unit`. A maximum below minimum throws `ArgumentException` with parameter `maximum`; equal endpoints and the complete signed integer range are accepted. Negative resolution throws `ArgumentException` with parameter `resolution`. The precise test is `resolution < 0.0F`: positive and negative zero, positive finite values, NaN and positive infinity are accepted; negative infinity is rejected. The internal Resolution setter directly stores its value without constructor validation.

The current source preserves the English neutral messages `'{0}' must be greater than or equal to '{1}'.` for an invalid maximum, with its placeholders deliberately unformatted, and `Resolution must be at least 0.0f.` for a negative resolution. Satellite localization is absent.

The genuine internal compatibility operation compares only identifier and button classification, ignoring ranges, unit and resolution. Either null argument throws `ArgumentNullException` with parameter `stylusPointPropertyInfo`. Its debug assertion preserves the upstream assumption that callers handle X and Y separately. This is internal behavior and does not add a public compatibility method.

## Scope and validation status

These six product files supply managed property metadata, identifiers, the catalog, property information, defaults and unit validation. They do not supply `StylusPointDescription`, `StylusPoint`, collections, a native `StylusDevice`, device discovery, packet delivery, HID translation, routed stylus input or OS integration.

The [consolidated provenance and validation dossier](validation/stylus-point-property-batch-2026-10-18/README.md) pins the six source files, five focused test files, prerequisite enum and WPF 10.0.13 provenance. The merged-tree .NET 10 strict build and all 21 focused tests pass. Every product file has 100% line coverage; five have 100% branch coverage and `StylusPointProperties.cs` has no branches. The three public types match genuine runtime metadata exactly. `StylusPointProperty` and `StylusPointProperties` also match REF exactly; `StylusPointPropertyInfo` retains the authentic internal setter and therefore differs from REF only in the `Resolution` write-nullability state. This managed Linux evidence does not establish Windows device behavior.
