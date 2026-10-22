# Integer and 3D animation compatibility — 22 October 2026

This delivery adds 81 public types across nine managed animation families using C# implementations and tests: Byte, Int16, Int32, Int64, Point3D, Vector3D, Quaternion, Rotation3D and Thickness. It also extends Timeline and repairs clock behavior. SDK/settings-only migration remains unchanged; these mathematical operations need no native platform bridge.

The byte and signed integer families retain WPF's narrowing, rounding and overflow behavior. Point3D and Vector3D use all three coordinates. Quaternion composition, axis/angle cumulative scaling and shortest-path controls follow the reference contracts. Quaternion.Slerp retains the raw near-parallel blend, fixed perpendicular near-opposite fallback and multiplicative magnitude ratio, including exceptional numeric results.

Keyframe timelines resolve paced times during both the checking and committing passes of FreezeCore. An Int32 regression verifies that paced-distance overflow is observable during CanFreeze and Freeze. Cached resolution still invalidates after graph changes.

The declaration target is Microsoft.WindowsDesktop.App.Ref 10.0.13. WpfExtensibilityAudit compares class/interface and method contracts. The supplementary C# probe compares declared accessible fields, properties and events. Its arguments are the .NET framework-reference directory, candidate-path list and reference-path list. Candidate hashes identify the inspected outputs.

The saved cohort contains 95 types: 81 new declarations across nine families, 13 existing keyframe timelines and Timeline. Class/interface contracts match, with zero missing or extra accessible method declarations, zero method-contract mismatches and zero declared accessible field/property/event differences. The reports are scoped to these types.

Strict integrated net10.0 compilation passes with zero warnings and errors using SDK 11.0.100-rc.2.26504.105. Linux selections pass 233 animation tests, 177 keyframe tests, five arithmetic tests, 36 geometry tests, 22 Media3D math/scene tests, four Timeline contract tests and three quaternion interpolation regression tests. Selections overlap and must not be summed as unique tests. These include the new freeze-time regression, four Rotation3D tests and four Thickness tests. Saved build and test logs record the checks.

The comparison excludes custom attributes, nullable annotations, physical binary binding/forwarding and complete runtime behavior. Linux tests do not certify macOS/native rendering, arbitrary prebuilt WPF libraries or full WPF parity. Historical inventory counts remain unchanged.

Timeline adds canonical ratio, name and desired-frame-rate contracts, frozen-copy subscription preservation, and actual ramped progress/time/speed. Managed desired-rate throttling preserves elapsed time and aligned seeks. It does not increase the shared timer cadence or control native presentation; see [timing limits](../../timeline-timing.md).

See the [integer notes](../../integer-animations.md), [3D notes](../../three-dimensional-animations.md), [Thickness notes](../../thickness-animations.md), [implementation guide](../../animation-implementation-guide.md) and [remaining work](../../api-parity-worklist.md).
