# Serializable enum contracts

RPF matches the genuine WPF runtime metadata for two public enums whose generated WPF reference assemblies omit the `Serializable` flag.

| Assembly | Type | Attributes | Values |
| --- | --- | --- | --- |
| `PresentationCore` | `System.Windows.Input.TabletHardwareCapabilities` | `[Flags]`, `[Serializable]` | `None=0`, `Integrated=1`, `StylusMustTouch=2`, `HardProximity=4`, `StylusHasPhysicalIds=8`, `SupportsPressure=1073741824` |
| `PresentationFramework` | `System.Windows.Navigation.JournalOwnership` | `[Serializable]` | `Automatic=0`, `OwnsJournal=1`, `UsesParentJournal=2` |

`TabletHardwareCapabilities` remains a bit mask; `SupportsPressure` is bit `0x40000000`. `JournalOwnership` remains a three-value policy enum and does not gain `Flags` semantics. The change adds metadata only. It does not implement tablet input, navigation, journaling, or a serialization engine.

## Why runtime and reference metadata differ

The pinned WPF 10.0.13 implementation assemblies and licensed implementation source mark both types `Serializable`. The matching generated WPF reference assemblies omit that flag. RPF follows the runtime declaration. Raw comparison against REF therefore retains one intentional `/contract/flags` difference for each type.

The complete 310-enum audit found exact candidate-to-runtime contracts for all enums on `net8.0`, `net9.0`, and `net10.0`. On `net11.0`, every runtime comparison differs only at the framework-qualified `System.Int32` identity: RPF correctly emits `System.Runtime, Version=11.0.0.0`, while the pinned WPF 10 authority emits version 10. All names, values, attributes, flags, and enum-owner identities remain unchanged. The two scoped REF rows additionally retain the expected `Serializable` difference.

## Validation

Strict Release builds passed with warnings treated as errors for both owning projects on `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Compiled contracts show empty method and constructor collections for both declarations on every target, so executable line and branch coverage are not applicable.

The [validation dossier](validation/serializable-enums-2026-10-18/README.md) records source and authority provenance, output hashes, raw comparison results, build receipts, the explicit .NET 11 framework-identity boundary, and integrity manifests.
