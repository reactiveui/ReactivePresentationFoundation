# Size change and tooltip event contracts — 17 October 2026

The scoped size change and tooltip event contracts are accepted against the retained Linux/.NET 10 receipts. This covers event payloads, delegates, and the six selected `ToolTipService` event members. The sealed [evidence archive](evidence.tar.gz) and [checksum](SHA256SUMS) passed independent extraction, all inner hashes, execution binary pins, and comparisons of all seven selected production source files.

| Slice | Focused tests | Whole selected-source lines | Branches | Raw metadata | Genuine reference caller |
| --- | ---: | ---: | ---: | --- | --- |
| `SizeChangedInfo`, `SizeChangedEventArgs`, `SizeChangedEventHandler` | 6 passed | 34/34 (100%) | 4/4 (100%) | All three types pass | PASS against physical candidate closure |
| `ToolTipEventArgs`, `ToolTipEventHandler`, selected `ToolTipService` event members | 4 passed | 26/26 (100%) | 10/10 (100%) | Both types and six owner members pass | PASS against physical candidate closure |

Coverage uses the whole selected executable source files, with separate 98% minimum line and branch gates. The accepted files are `SizeChangedInfo.cs`, `SizeChangedEventArgs.cs`, `ToolTipEventArgs.cs`, and `ToolTipService.Events.cs`. Delegates and annotation-only changes do not add executable coverage denominators. These percentages do not describe the whole assemblies or repository.

The initial tooltip owner comparison failed on six nullable metadata encodings. The final annotations-only correction passes raw equality, including nullable encodings, in `ToolTipService-slice-comparison-second.json`. The initial failure remains part of the evidence history; it is not the accepted final result. The two tooltip payload/delegate comparisons already passed. The final fifth strict framework build reports zero warnings and zero errors in 85.96 seconds.

## Retained evidence and boundaries

The original receipts were read from `/tmp/recovery-v1538-results` and `/tmp/recovery-v1560-results`; those temporary paths identify capture origins, not durable delivery locations. The sealed package retains these selected records:

- `results/initial/`: size metadata comparisons, `size-*` build/coverage/test receipts, framework build logs, and the initial PDB review of 1,091 sources. Initial tooltip metadata evidence preserves the nullable owner mismatch.
- `results/final/`: final tooltip metadata comparisons and `tooltip-*` receipts; `SizeChangedContractsParityV1505-caller-launcher/` and `ToolTipEventArgsParityV1511-caller-launcher/` with their two host build logs; `framework-fifth.log`; and the final PDB review of 1,103 sources.
- `sources/initial/` and `sources/final/`: full selected C#, resource, project, and schema inputs frozen for their respective captures. These snapshots preserve the initial size and final tooltip actors separately.
- Reproduction inputs: both V1505 and V1511 fixtures, central package definitions, shared `FullMetadata` inputs, complete C# tool sources, and private properties/configuration inputs.

The outer archive SHA-256, independently checked inner hashes, binary pins, and source comparisons all pass. No DLLs, PDBs, signing keys, or raw profiles are included. PDB source counts describe each captured assembly source inventory; they are not counts of accepted contracts.

The official-reference callers execute against the physical candidate closure on Linux. This acceptance does not establish a full tooltip service, hover behavior, layout lifecycle integration, a Windows WPF runtime oracle, or acceptance across every target framework.
