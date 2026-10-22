# Extended animation compatibility — 21 October 2026

This delivery adds 51 public WPF types: six Matrix animation types, plus nine-type Vector, Size, Rect, Single and Decimal families. It also corrects double/point arithmetic and markup dispatch on the existing keyframe timelines. All implementation and tests are C#. SDK/settings-only migration remains unchanged; these managed operations require no native platform bridge.

## Declaration comparison

The selected cohort contains the 51 new types and nine existing repaired animation types. All 60 class/interface contracts match the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 declarations. The saved reports have zero missing accessible method declarations, zero method-contract mismatches and zero declared accessible field/property/event differences.

WpfExtensibilityAudit provides the class/method comparison. The supplementary [C# probe](SurfaceAudit.cs) compares fields, properties and events; it takes the .NET framework-reference directory, candidate-path list and WindowsDesktop reference-path list. The candidates are PresentationCore, WindowsBase, System.Xaml and PresentationFramework, against 50 reference assemblies. [Hashes](audited-assemblies.sha256) identify the inspected outputs.

Custom attributes, nullable annotations, physical assembly binding/forwarding, arbitrary prebuilt WPF compatibility and complete runtime behavior are excluded. Historical inventory counts remain unchanged. This cohort does not certify complete WPF API parity.

## Behavior

The implementation preserves WPF arithmetic order, primitive cast placement and exception behavior. This includes subtraction overflow, consumed implicit-input validation, Single rounding, Decimal conversion/overflow, and Size/Rect dimension constraints. Paced timing follows each value type's distance rule. Timelines retain integer-tick resolution, stable duplicate ordering, exact-boundary values and invalidation of cached results after graph changes.

Matrix path animation rotates, translates, then multiplies by the implicit origin for additive composition. Repetition uses raw endpoint angle difference and endpoint displacement. Focused tests cover noncommutative multiplication and warmed-cache invalidation after nested transform changes.

Markup corrections preserve interface guards before protected virtual dispatch, mutation notification after successful child handling, and rejection of all text in the protected base implementation. Thirty-two parameterized adversarial cases cover eight existing families.

Strict net10.0 production/test compilation runs on Linux with SDK 11.0.100-rc.2.26504.105. Ordinary analyzer findings are fixed; existing narrow canonical override-name suppressions remain. Full-solution tests, macOS/native integration and binary compatibility are not certified here.

The final integrated build passes with zero warnings and zero errors. The animation selection passes 171 tests, the keyframe selection passes 138, and the arithmetic selection passes five. These selections overlap and must not be summed as unique tests. Decimal pacing tests retain the observable conversion result `3.999999999999998` for a segment whose double progress is one-third.

See the [implementation guide](../../animation-implementation-guide.md), [Vector](../../vector-animations.md), [Matrix](../../matrix-animations.md), [Size](../../size-animations.md), [Rect](../../rect-animations.md), [Single/Decimal](../../scalar-numeric-animations.md) and [markup](../../keyframe-markup.md) notes. Remaining work includes integer/byte and 3D animation families and substantial framework/native debt in the [worklist](../../api-parity-worklist.md).
