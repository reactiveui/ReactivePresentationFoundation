# KeyTime

`KeyTime` is a value used by animation key frames to describe when a value is reached. It represents one of four modes: `Uniform`, `Paced`, a fixed `TimeSpan`, or a percentage of the animation's duration. The value type and its enum are in `System.Windows.Media.Animation`; its converter is `System.Windows.KeyTimeConverter`.

## Creating values

Use `KeyTime.Uniform` and `KeyTime.Paced` for the corresponding modes, or create a fixed time with `KeyTime.FromTimeSpan` (an implicit conversion from `TimeSpan` is also available). `KeyTime.FromPercent` accepts values from 0 through 1, inclusive. It rejects values below 0 or above 1, but accepts `NaN` because the source check tests only those two bounds. Negative time spans are rejected; zero and positive spans are accepted.

`Type` identifies the mode. `TimeSpan` is available only for a time-span value, and `Percent` only for a percent value; asking for the wrong payload throws `InvalidOperationException`.

## Equality and formatting

Equality requires matching modes and matching payloads. Percent values use floating-point equality comparison, so a percent `KeyTime` containing `NaN` is unequal to itself. Positive and negative zero compare equal. The default value is `Uniform`.

`ToString` uses `KeyTimeConverter`. `Uniform` and `Paced` use those exact tokens. Percent values are converted by formatting the numeric percentage and appending `%`; time values use the `TimeSpan` type converter. Formatting therefore follows the selected culture and the corresponding `TypeDescriptor` converters.

## Conversion

The converter accepts strings and delegates other supported values to `TypeConverter`. It trims outer whitespace, recognizes the exact mode tokens, parses a final `%` form as a percentage, and otherwise delegates to the `TimeSpan` converter. The percentage path removes all trailing percent signs before numeric parsing. Empty or whitespace-only strings reach the source implementation's final-character access and throw `IndexOutOfRangeException`.

Conversion to `InstanceDescriptor` uses the public factories for percent and time values, and the `Uniform` and `Paced` properties for those modes. Unsupported input and destination cases retain the base `TypeConverter` behavior.

## Evidence and limits

The public declaration and behavior guidance comes from retained MIT-licensed WPF v10.0.0 sources and the pinned 10.0.13 reference metadata. The canonical caller was compiled against that reference and attempted against genuine Windows Desktop 10.0.12 files; all 254 cases stopped during native module initialization on Linux, before any KeyTime behavior was observed. The genuine run does not establish runtime behavior parity. The product implementation follows retained public source guidance, with independent BCL counterchecks.

The actual v156 PresentationCore build passed the source-guided TUnit run and one unfiltered whole-file coverage report: KeyTime 52/52 lines and 20/20 branches; KeyTimeConverter 68/68 lines and 38/38 branches; combined 120/120 lines and 58/58 branches. The enum is declaration-only; its PE/PDB proof is documented in [KeyTime enum declaration proof](../validation/KeyTimeEnumDeclarationProof/README.md). Metadata comparisons are documented in [KeyTime metadata validation](../validation/KeyTimeMetadata/README.md), including the retained strict raw-reference layout failure and separate public-layout-adjusted comparison.

The comparison established that the pinned 10.0.13 reference's public `KeyTime` ClassLayout has placeholder Size 1, while the genuine 10.0.12 public PE and actual product PE declare default layout Size 0. Size 0 is public PE layout metadata; it is not an instance byte-size measurement. All 30 declaration rows and the remaining metadata identities matched under the explicit layout-only comparison, with seven negative controls passing. The raw strict failure is retained.

See the [canonical parity evidence](../validation/KeyTimeParity/README.md) for the frozen caller, source provenance, and exact runtime limitation.
