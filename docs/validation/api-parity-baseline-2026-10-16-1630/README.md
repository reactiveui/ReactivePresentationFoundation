# API baseline provenance — 16 October 2026, 16:30 UTC

The frozen capture time is `2026-10-16T16:29:33.9264737+00:00`; metadata inspection completed at `2026-10-16T16:29:56.7074645+00:00`. Capture HEAD was `6a05aa1b719d05b558bccacf61874a1b1818e920` with a dirty working tree. The source receipt contains 1,122 fingerprints.

The captured products include compiled, uncommitted PresentationFramework resource changes. Dirty source fingerprints also include unbuilt XamlSet/Name attribute work. This is a selected-binary snapshot: neither HEAD nor the source fingerprints establish complete source-to-binary correspondence for all six products. Core and facade outputs were pre-existing; each selected DLL came from its own project's `bin/Release/net10.0` output, not a copy-local duplicate.

## Frozen products

| Assembly | SHA-256 |
| --- | --- |
| `RPF.Core.dll` | `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b` |
| `RPF.WindowsBase.dll` | `d7b569ab0f84bfa20014c1619f0b5964420d519c91c44dbdfa967e7e817f11b5` |
| `WindowsBase.dll` | `a4a1cf2b5abeda25f41115cecf96533dbda17d68d410e96ad739fd7e58777b3c` |
| `PresentationCore.dll` | `49517245629af17b3f7cf2e273aba36bd36a119e934b71d84d940d1b8588b966` |
| `PresentationFramework.dll` | `5b81bd9a3b89cd54ce7c9235029536fd1b6f89f9c7c76692fecb6ad197b2913f` |
| `System.Xaml.dll` | `758743fd416657e20ff85b4d92bf166b20d2aadc9c7978ff3c0c7a9b00d13753` |

SDK: `11.0.100-rc.2.26504.105`; target: .NET 10. References: 22 Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, with Microsoft.NETCore.App.Ref 10.0.13 for dependency resolution. Root independently verified all 22 reference and six candidate SHA-256 guards and reran the summary computation with byte-identical output. The published dependency worklist was retained at commit `a6311b21`; it contains 2,428 nodes and 1,557 edges. No Microsoft implementation bodies were read or executed.

## Retained compact receipts

- [Published summary](../../api-parity-baseline-2026-10-16-1630.json): copied directly from the frozen summary, with 436/2,428 types, 5,933 SDK-key and 5,666 strict matches out of 37,100 reference rows; present types contain 9,908 reference rows.
- [Core manifest](core-inputs.json) and [expanded manifest](expanded-inputs.json): exact reference/candidate paths, lengths and SHA-256 guards, plus evidence guards and reference policy.
- [Source provenance summary](source-provenance-summary.json): exact captured status, original/frozen producer mappings, output timestamps and build-receipt guards. The full 1,122-entry fingerprint list remains in the raw capture.
- [Execution receipt](execution.json): guarded manifest hash and metadata-only scope.
- [Raw artifact hashes](raw-artifact-hashes.json): paths, lengths and SHA-256 values for raw metadata, audit rows and text build receipts, without duplicating those larger files.
- [Retained metadata hashes](retained-metadata.sha256): integrity receipt for the compact metadata retained here.

The [raw capture](../../../artifacts/api-parity-baseline-2026-10-16-1630/) retains the six DLLs, six portable PDBs, full source provenance, audit rows and original build receipts. Raw producer build logs are not a complete command transcript; the capture command/SDK receipt records consumer tool commands, and does not establish every producer invocation. No missing producer command has been reconstructed here. Build logs and PDBs must be reviewed separately for compilation history.

For reproduction, use the [baseline helper instructions](../../../validation/ApiBaseline/README.md) and retained guarded inputs. A rebuild at a later revision creates a new observation. Strict keys do not cover all custom attributes, nullable annotations or behavior; these counts are not a functional parity percentage. Historical snapshots remain unchanged.
