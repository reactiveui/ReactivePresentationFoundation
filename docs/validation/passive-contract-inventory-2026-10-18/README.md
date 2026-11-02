# Remaining passive contract inventory — 2026-10-18

This packet retains source-inspection findings for further passive enum, structure and delegate work. It adds no product implementation, managed execution, runtime comparison or executable coverage result.

**Structure and delegate counts describe the discovery snapshot at main `8c5fb9ea`, before root integrated six previously untracked BCL payload types.** Subsequent BCL carrier work clears some payload blockers. The retained 55-delegate list is historical, not the current remaining total; no updated count is inferred here. Return and writing-progress proposals remain pending, and no claim that all remaining candidates are ready follows from this snapshot. Raw inspection notes and inventories below remain unchanged.

| Area | Finding | Retained evidence |
| --- | --- | --- |
| Scoped enums | The existing mixed-candidate audit covers 310 owner-qualified public top-level definitions with matching literals, values and underlying types; 42 full-metadata differences remain failures. | [Authoritative full audit](../enum-full-metadata-audit-2026-10-18/README.md), all differences, full hashes |
| Excluded enums | 442 in 31 owners: 317 Windows Forms/Visual Basic/drawing/design, 125 shared .NET ancillary dependencies; three WPF/UIA ancillary/integration owners have zero enums. No further eligible WPF-owned enum was found. | Classification, all owner counts, all 442 definitions, authority paths and full hashes |
| Structures | Discovery snapshot: zero additional missing independent passive structures ready for implementation; seven prioritized dependent structures and sixteen nested automation state views identified. | Exact owners and blockers, 98 declaration occurrences, existing declarations, source-search leads |
| Delegates | Discovery snapshot: no admissible new declaration using only then-existing genuine dependencies among 101 inspected declarations. 55 sender/event-args delegates lacked payloads; GroupStyleSelector separately lacked GroupStyle. | Assessment, 101 declarations, 55 historically blocked declarations |

The snapshot's seven structure priorities, in order, were RoutedEventHandlerInfo (dispatch integration), DataGridClipboardCellContent (DataGridColumn), DataGridCellInfo (cell/column/item ownership), StylusPoint (property metadata and validation), HwndSourceParameters (window defaults and platform behavior), System.Printing.ValidationResult (PrintTicket materialization), and PixelFormat (WIC imaging/COM). Their public names alone do not establish implemented behavior. ClientSideProviderDescription and other structure declarations were excluded from new discovery work; their separate validation records determine any accepted scope.

## Evidence boundaries and invalidation

The enum findings reuse the existing [compiled presence packet](../enum-compiled-baseline-2026-10-18/README.md) and full audit without modifying their denominator, mixed candidate identities or comparison totals. A later source correction cannot change those historical results. Their retained manifests and hashes remain authoritative.

The structure and delegate inspections use task-provided WPF source pin `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied as WPF 10.0.13; source inspection does not independently attest release identity. The unchanged inspection notes preserve historical absolute paths. Structure source hashes and delegate reference-source hashes identify the original retained scratch evidence. Those manifests are provenance records, not checksums of this packet: their source extracts and full reference files are not duplicated here. MIT licenses accompany the retained declaration excerpts (structures, delegates, desktop metadata authority). No genuine binaries are redistributed.

Packet hashes cover every retained file except the hash list itself. Reinspect the affected inventory after any relevant source/schema/template change, owner or dependency change, authority-pin change, or change to candidate binaries. New implementations require fresh validation against their actual inputs; source/name presence is not metadata or behavior parity. These inventories guide continued work and make no overall completion claim.
