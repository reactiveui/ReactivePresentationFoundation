# BitmapMetadataBlob validation dossier — 2026-10-20

## Accepted scope

This record accepts the passive public `System.Windows.Media.Imaging.BitmapMetadataBlob` class in physical `PresentationCore`. It covers exact input-reference retention, a fresh public clone of the currently stored bytes, deferred null failure, the internal identity-preserving getter, exact selected metadata and managed IL, four-target source and package consumption, and the limits below.

The accepted product source is [`BitmapMetadataBlob.cs`](../../../src/RPF.PresentationCore/Media/Imaging/BitmapMetadataBlob.cs). The reusable focused project is [`FocusedTests.csproj`](../../../validation/BitmapMetadataBlobParityV3895/FocusedTests/FocusedTests.csproj), with integrated cases in [`BitmapMetadataBlobTests.cs`](../../../tests/RPF.Presentation.Tests/BitmapMetadataBlobTests.cs). The shared source, reference, and package caller is [`Shared/Program.cs`](../../../validation/BitmapMetadataBlobParityV3895/Shared/Program.cs). The [consumer guide](../../bitmap-metadata-blob.md) explains the usable contract, and [`manifest.json`](manifest.json) is the machine-readable acceptance ledger.

## Exact technical commit and path map

This documentation follows exact technical commit `710aa81928a6fb5f3588e46781d2b80d6a82dbbf`, tree `8ca5e5264b904b2827c42c860d34f2f071113383`, whose sole parent is `51c9db771392bb042a6a5eb9da4955b483b878b1`. The commit adds exactly 29 paths: one product source, one integrated test source, and 27 paths under `validation/BitmapMetadataBlobParityV3895`. The companion manifest records the SHA-256 of every added path. Those hashes exactly match the retained packet map and the committed postimages.

The retained audit packet is rooted at `/workspace/scratch/bitmap-metadata-blob-421-admission-v3970`. Its `evidence/EXACT-CURRENT-EVIDENCE.sha256` seal has SHA-256 `074fdc347e8c5fac9ea07cf77e1c2dcb116b902734a20df879ec96eb4c2ff3f2`. Its 29-entry `evidence/packet-replay-51c.sha256` map has SHA-256 `c3338e4f3226b95d55665b1da8d40dce3a8123eab4109a0c1d3315f670489834`; all 29 entries verify against the technical commit. The exact-current summary has SHA-256 `2fb292f7dd53a551a0bfe469f13b62c82ae01557eec3f62c6ac071fe657833bb`, and the checkpoint audit has SHA-256 `86e1d942098f98349bea6b806d0ff672b2875619a2de02ee49719fe2f9f437fb`.

The packet was checked and applied cleanly on the exact parent with 29/29 paths and hashes and an unchanged index after check-only replay. This documentation changes no product, test, caller, authority, validation tool, coverage setting, package, or technical-record byte. It also does not regenerate broad dated parity baselines or worklist JSON.

## WPF 10.0.13 authority

The source and runtime authority is dotnet/wpf release `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 | Boundary |
| --- | --- | --- |
| Recovered WPF source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` | Complete pinned archive used for source extraction |
| WPF `BitmapMetadataBlob.cs` | `dc639239139e245aa4d288ee6f63602fab6ff590b38502ed962fb1bdbcfdfa02` | Constructor, clone getter, internal identity getter, and private field |
| WPF `PresentationCore` reference source | `5ec4de4a6575a96263c3aa05ccac444e7fde76337be6e3099bf4ff231b412f6a` | Two-row public surface |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | Official reference metadata and compile authority |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` | Unexecuted genuine runtime package |
| Runtime `PresentationCore.dll` member | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | Selected implementation metadata and IL authority |
| WPF license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` | Retained MIT license bytes |

The selected type is owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The genuine Windows runtime assembly was inspected without loading it and was not executed on this Linux host.

## Metadata, IL, and behavior boundary

The official reference surface has exactly two rows: public constructor `.ctor(byte[] blob)` and public nonvirtual `byte[] GetBlobValue()`. The class is public, nonsealed, nongeneric, `BeforeFieldInit`, and derives directly from `System.Object`. It declares no properties, events, interfaces, nested types, type attributes, or nullable attributes. Constructor parameter and method return nullability are both oblivious in metadata.

The reference assembly intentionally exposes no field or internal implementation method. The pinned runtime, WPF source, candidate, and package profile contain one private, mutable, nonstatic `byte[] _blob` field and one internal nonvirtual `byte[] InternalGetBlobValue()` method, for one field and three methods total. The selected candidate profile matches the expected runtime profile on all four target frameworks after normalizing only file path, file hash, MVID, RVA, instruction offsets, PDB facts, and target-dependent core-library scope.

The three selected bodies match the canonical opcode boundary:

- `.ctor`: call `System.Object..ctor`, load `this` and the exact `blob` argument, store `_blob`, return;
- `GetBlobValue`: load `_blob`, call virtual `System.Array.Clone`, cast to `byte[]`, return;
- `InternalGetBlobValue`: load and return `_blob`.

The constructor therefore accepts and retains the exact array reference, including `null`. Mutating the original array changes later public snapshots. Each public call returns a distinct shallow array clone; changing a returned clone does not change stored bytes. An empty stored array still produces distinct empty clones. When the stored reference is null, construction succeeds and public access later throws `NullReferenceException` at `Clone()`. The internal method preserves the stored identity, including null.

All 14 deterministic source mutations are rejected: sealing the class; renaming the parameter; cloning on input; returning public identity; adding a null guard; translating null to empty; making the field readonly; removing or cloning in the internal getter; adding a public member; making the getter virtual; changing nullable metadata; renaming the field; and emitting suppression attributes.

## Retained technical results

| Gate | Result |
| --- | --- |
| Strict owner builds | 4/4 across `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Selected metadata/runtime profiles | 4/4 exact |
| Focused behavior and shape tests | 16/16: four cases on each target |
| Source callers | 4/4 |
| Official-reference caller compiles | 4/4, with no checkout-assembly references |
| Strict main-project builds | 4/4, zero warnings, zero errors, and no warnings-as-errors exemptions |
| Strict main filtered tests | 16/16 |
| Production coverage test run | 4/4 tests |
| Whole product file coverage | 5/5 executable lines (100%); zero executable branch points, branch coverage N/A |
| Coverage loss controls | Zero-hit and removed-class reports both rejected |
| Source mutations | 14/14 rejected; unchanged baseline passes |
| Evaluated build inputs | 16/16 captured and retained |
| Technical packet replay | Check-only and apply pass; 29/29 paths and 29/29 hashes |

The strict owner, focused, and source matrix was produced on the candidate overlay at `501d88f679cf7f7083fbc7560fa3ef2695030f90` and retained through the exact parent after input-delta checks. The package and production-coverage evidence was produced at `58495d1cc1e4a456d663a45085804d05500fbe46`. The strict main matrix was produced at `c297627f93a07296be8112a14cd88c63779b8a9a` and retained at exact parent `51c9db771392bb042a6a5eb9da4955b483b878b1` because the later changes do not overlap its compiler or package inputs. The final exact-current audit binds those retained checkpoints to the 29 committed technical postimages.

## Production and validation-tool coverage

Production coverage selects the whole new [`BitmapMetadataBlob.cs`](../../../src/RPF.PresentationCore/Media/Imaging/BitmapMetadataBlob.cs) file, with no line ranges. It covers 5/5 executable lines and has a true zero branch denominator. The dossier reports branch coverage as N/A rather than treating the collector's conventional empty-denominator rate as an executed result. The zero-hit and removed-class mutations prove that the gate rejects lost execution and a missing selected class.

The separately measured new validation-tool source also uses whole-file selection. Its union result is exactly 282/283 executable lines, or 99.64664310954063604240282686%, and 155/156 branches, or 99.35897435897435897435897436%. Both exceed the independently enforced 98% minimum. The per-file results are 175/176 lines and 109/110 branches for `MetadataInspector`, 66/66 and 8/8 for `NegativeControls`, and 41/41 and 38/38 for `CoverageMutator`. The union receipt has SHA-256 `68b223beb073d11165184680e68857093ca78a5f0abb90dc0c002c2bb883388e`; its Cobertura report has SHA-256 `b1a47dba37b5be8d1fdad73b15ff16f8d99d9d0dc092c4aec92bd60b5763e144`.

## Package and caller closure

The retained `10.0.13-passive4025` feed closes seven RPF packages, and all seven package archives are sealed in the machine-readable manifest. Four isolated `BitmapMetadataBlob` package callers pass, one per target. Four `PresentationFramework` package callers also pass as a dependent-owner regression check. The official-reference-compiled .NET 10 caller passes when run against the package closure on Linux. The missing-`RPF.Input.Manipulations` negative fails restore with exit 1 for the expected missing dependency.

The package evidence manifest at `/workspace/scratch/bitmap-metadata-blob-421-admission-v3970/package-current/MANIFEST.sha256` has SHA-256 `523a2f71b9b6bcd30788512a9f06557f5d3a827b59be9987f65a32bec127c157`; its summary has SHA-256 `d2a1f8642839b137361e346646e5a9cbafb6f27cf1dd1469e3f1baad3917f204`. Package metadata records repository commit `58495d1cc1e4a456d663a45085804d05500fbe46`, the evidence build base with the candidate overlay, rather than the later technical commit that records the same 29 postimages. This documentation follow-up updates a packed owner README and does not claim that the historical package archive was rebuilt after the documentation change.

## Documentation and inventory policy

This seven-path documentation overlay adds the consumer guide, this dossier, and the machine-readable manifest, plus additive entries in the repository README, consumer navigation, prose compatibility worklist, and `RPF.PresentationCore` owner README. It changes no technical validation file and no broad dated parity baseline.

The frozen `docs/wpf-parity-matrix.csv` and machine-readable API worklists continue to record `BitmapMetadataBlob` as absent. They are historical snapshots whose counts and row state remain unchanged; the prose worklist records the later bounded acceptance without silently rewriting those baselines.

## Acceptance boundary

This slice establishes the opaque managed byte carrier, current-content public cloning, internal identity access, deferred null behavior, selected metadata and IL, supported-target source consumption, and the retained package closure. It does not establish `BitmapMetadata`, `InPlaceBitmapMetadataWriter`, metadata queries, metadata mutation or persistence, a producer or consumer inside RPF's bitmap classes, decoder/encoder or container integration, EXIF/IPTC/XMP semantics, validation of byte content, WIC or other native imaging services, image file access, rendering, native Windows execution, cross-platform equivalence of a metadata stack, or complete WPF `PresentationCore` parity.
