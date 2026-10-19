# AttachedPropertyBrowsableWhenAttributePresentAttribute validation — 19 October 2026

Status: **ACCEPT** the bounded `System.Windows.AttachedPropertyBrowsableWhenAttributePresentAttribute` contract from exact base `cb104c24e5462aa61071169da6d41ffdb9fdbe41` and technical commit `d0426b8f4ced43ef3c5ec8943ad686496a2e3e4b`. This dossier accompanies the [consumer guide](../../attached-property-browsable-when-attribute-present.md) and preserves the existing DataFormat, GeometryHitTestResult, XamlSourceInfo, and GestureRecognitionResult navigation.

## Exact implementation domain

The technical commit has tree `cc373a891c9434fc6c17bfb2e3feedddcf7da3d9`, parent `cb104c24e5462aa61071169da6d41ffdb9fdbe41`, and exactly three changed paths:

| State | Path | SHA-256 |
| --- | --- | --- |
| add | `src/RPF.WindowsBase.Facade/AttachedPropertyBrowsableWhenAttributePresentAttribute.cs` | `b151c895e131dac4b593c8408de0940341688de4c33b06adf18bd524aead3ca2` |
| modify | `src/RPF.WindowsBase/RPF.WindowsBase.csproj` | `fc2a8393a01005c21599689ce7d18e47be4bc285467b1f0e1490e13d23cf895e` |
| add | `tests/RPF.WindowsBase.Tests/AttachedPropertyBrowsableWhenAttributePresentTests.cs` | `424a145ab3601a461f2649a6371ae185bd37e318aacbcd42bdee1b72eeecec12` |

The source file is linked into the canonical WindowsBase project. No facade forwarder is needed because the dependency-only facade does not compile this source and the canonical assembly directly owns the public type.

## WPF 10.0.13 authority

The producer recorded WPF `v10.0.0` source. Follow-up verification resolved the servicing tag `v10.0.13` to dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` and confirmed that the relevant source member and license are byte-identical to those retained by the producer.

| Authority | Exact identity | SHA-256 | Bytes |
| --- | --- | ---: | ---: |
| WPF source | `v10.0.13`, `src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/AttachedPropertyBrowsableWhenAttributePresentAttribute.cs` | `70364856d7a1e6d2f36179be4e5b93eb6a322fab5bd3365bac8f088a36221594` | 3,589 |
| WPF license | `v10.0.13`, `LICENSE.TXT` | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` | 1,115 |
| Reference package | `Microsoft.WindowsDesktop.App.Ref` 10.0.13 | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` | 7,717,232 |
| Reference assembly | `ref/net10.0/WindowsBase.dll` | `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c` | 106,832 |
| Runtime package | `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` | 39,195,063 |
| Runtime assembly | `runtimes/win-x64/lib/net10.0/WindowsBase.dll` | `1569eafc8370e8f6ad29087beda0430ec04c08a339862341e20daedf9632a6ae` | 2,176,848 |

Both official packages identify dotnet/dotnet commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. Reference and runtime assembly identity is `WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. Reference metadata supplies declaration authority; runtime metadata supplies a selected compiled profile and was inspected without executing Windows WPF.

## Contract and behavior

The public sealed method attribute inherits `AttachedPropertyBrowsableAttribute`, allows one instance, and retains the supplied nonnull type. Equality and hashing use the stored type; ordinary inherited `Attribute.TypeId` remains the attribute class. The internal predicate rejects null `d` before null `dp`, queries `TypeDescriptor` on the target instance, and returns true only when the requested attribute exists and reports itself as nondefault.

Six focused tests cover constructor retention and null rejection, equality/hash/identity, absent/default/nondefault/inherited attributes, instance-specific `TypeDescriptor` overlays and removal, null-validation order, assembly ownership, selected declarations, the private field, internal method shape, and nullable-oblivious reflection state. A fresh follow-up execution passed 6/6 with no failures or skips.

The producer's Cobertura report and a separate follow-up report each pass the whole new product-file gate:

| Product file | Lines | Branches |
| --- | ---: | ---: |
| `AttachedPropertyBrowsableWhenAttributePresentAttribute.cs` | 13/13 (100%) | 4/4 (100%) |

The minimum gate is 98% for both measures. Coverage establishes execution of this implementation file; it does not measure a property-browser pipeline.

## Four-target metadata, callers, and package

Strict Release product builds pass for `net8.0`, `net9.0`, `net10.0`, and `net11.0` with zero warnings and zero errors. The selected normalized metadata verifier passes the official 10.0.13 reference and runtime plus every built and packaged actor:

| TFM | Built `WindowsBase.dll` SHA-256 | Packaged actor |
| --- | --- | --- |
| `net8.0` | `4e7ebbc14843206069aa6ff6f64f6bc78876d51ebf5e1b94bd5bc8f2d9a7151c` | byte-identical |
| `net9.0` | `a7d4ed13527679f79a60a7618d978c50821cf37d2a41ae8a103f0506ca9c2961` | byte-identical |
| `net10.0` | `7120b513565420d62a5642f8c7ff5db91089b1c3cdb1a950ba4a22377f5cb7d3` | byte-identical |
| `net11.0` | `0a0a65a7ce83b48dd34b0dd837e88f1b1395a75b0be94c37c7ce24a6beb2b1f7` | byte-identical |

The verifier compares assembly identity, type flags/base, custom attributes, declared constructors, properties/accessors, non-special methods, parameters, and their custom attributes. Focused reflection separately checks the private field and nullable state. This is a selected contract comparison, not a raw whole-assembly or whole-type metadata equality claim.

The source-project caller builds and runs once per target, and the local-package caller builds and runs once per target. All eight executions pass the same public shape, value semantics, predicate states, instance-provider behavior, and null boundaries. The accepted `RPF.WindowsBase.Canonical.0.1.0-preview.0.839.nupkg` has SHA-256 `061086eec04285a7c4740a88c17a60d1c648727231024bdf798cc9cad8b697fd` and contains `lib/<tfm>/WindowsBase.dll` for all four targets.

## Handoff verification and composition

The producer packet is `/workspace/scratch/next-passive-contract-v3971-handoff`. Its guarded verifier requires the exact technical head and base, a clean tracked clone, the exact three-path diff, zero diff-check errors, valid SHA-256 entries, exact NUL manifest membership, zero-valued exit receipts, the strict build/test/coverage/metadata/caller markers, and all four package assets. Independent follow-up verification passed.

The packet's self-excluding `manifest.nul` has SHA-256 `9004ee571aff9273fe93e0611b92360011aeebed9caed64e75445130b8e5ce69`; `SHA256SUMS` has SHA-256 `4df73b0865bb01d8c136cc15c8cd27520fd38a703e7dd7d7c970e0a08384a12f`; and `verify.sh` has SHA-256 `5c4837002a6a641284b76515ab67b9b5d737af4a692e1fa5a0eb38a3021cdaf8`.

The producer's successor review reports no path, symbol, project, test-project, or compile-sensitive overlap with the admitted DataFormat and GeometryHitTestResult intervals through exact base `cb104c24`. It also reports no active-slice symbol overlap with BitmapMetadataBlob, CollectionView.Registering, InputScope, XamlSourceInfo, or GestureRecognitionResult. The documentation overlay adds this guide, this dossier, package guidance, and bounded navigation/worklist entries while leaving all prior slice paragraphs intact.

## Claim boundary

The evidence establishes construction, stored type identity, equality, hashing, the direct internal `TypeDescriptor` predicate, validation order, selected WPF 10.0.13 source/reference/runtime agreement, four-target Linux builds and callers, complete new-file line/branch coverage, and four packaged actors.

It does not establish a production `DependencyPropertyDescriptor` integration, attached-property enumeration, property-grid or IDE behavior, a designer service, Windows execution of the official runtime, platform-native behavior, performance parity, or complete WPF compatibility. The dependency-property argument is validated but otherwise unused by this predicate. Repository-wide API snapshots remain dated historical observations and are not recomputed by this slice.
