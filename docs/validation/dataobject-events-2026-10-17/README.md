# DataObject event contracts — 17 October 2026

This bounded record covers seven public payload/delegate types and nine attached-event owner members in `PresentationCore`. Consumer contracts are described in the [base event arguments](../../dataobject-event-args.md), [copying](../../dataobject-copying-event-args.md), [pasting](../../dataobject-pasting-event-args.md), [setting data](../../dataobject-setting-data-event-args.md), and [event registration](../../dataobject-event-registration.md) guides.

## Accepted scope

The owner slice comprises `CopyingEvent`, `PastingEvent`, `SettingDataEvent` and their six add/remove methods on `DataObject`. Tests exercise real routing through `UIElement` and `ContentElement`, handler removal, typed dispatch, handled-event behavior, argument validation, and payload state. `UIElement3D` is absent from this implementation. Acceptance does not establish an automatic clipboard pipeline, the full `DataObject` API, full WPF parity, genuine Windows WPF execution, or behavior across all target frameworks.

The seven types are `DataObjectEventArgs`, `DataObjectCopyingEventArgs`, `DataObjectCopyingEventHandler`, `DataObjectPastingEventArgs`, `DataObjectPastingEventHandler`, `DataObjectSettingDataEventArgs`, and `DataObjectSettingDataEventHandler`.

## Focused tests and coverage

Five fixtures contribute 19 unique passing focused tests, with zero skips. The four payload fixtures use the v1560 actor; owner acceptance uses the corrected v1587 actor and its second focused launch. These are separate frozen execution compositions, not a claim that every fixture was rerun against v1587.

| Fixture | Passing tests | Whole-file executable lines | Branches |
| --- | ---: | ---: | ---: |
| `DataObjectEventArgsParityV1545` | 5 | 10/10 | 6/6 |
| `DataObjectCopyingEventArgsParityV1546` | 3 | 8/8 | N/A (0) |
| `DataObjectPastingEventArgsParityV1547` | 5 | 29/29 | 10/10 |
| `DataObjectSettingDataEventArgsParityV1548` | 3 | 11/11 | N/A (0) |
| `DataObjectEventOwnerParityV1544` (final second launch) | 3 | 37/37 | 8/8 |

The four payload fixtures total 16 tests; the corrected owner fixture adds three. Each retained focused stdout reports zero failures and zero skips. Repeated owner launches do not add unique tests.

Full selected source files cover 95/95 executable lines and 24/24 branches (100%). Every executable body is retained in the gate; delegate declarations have no executable denominator. Zero-branch files have no branch percentage. Whole-assembly coverage percentages in the raw reports have a different denominator and are not the scoped acceptance rate. Each applicable whole-source gate requires at least 98% coverage.

## Metadata, callers and correction history

Raw official-reference metadata comparison passes for all seven public types, including nullable encodings, with semantic equality also recorded. Their rejected leaf-mutation counts are 106, 113, 159, 319, 159, 155 and 159 respectively: 1,170 in total. The final nine-member owner comparison rejects another 251, for a combined 1,421. The `DataObject` comparison is intentionally restricted to this owner slice; it does not certify the complete class. All five standalone official-reference compiled callers pass against the corresponding physical candidate closures on actual .NET 10.0.13.

The initial owner raw comparison failed because the candidate nullable context was `Unknown`. The final owner context is 1 (`NotNull`), matching the official reference. The first final focused launch also failed because its assertion still expected `Unknown`; the assertion was corrected to the actual official `NotNull` contract, and the second launch passed all three owner tests. Retain both failures alongside the passing correction; neither failed attempt is success evidence.

The v1560 fifth strict framework build passed with zero warnings/errors in 85.96 seconds. The v1587 sixth strict framework build passed with zero warnings/errors in 73.94 seconds. Paired DLL/PDB reviews verify identity and all 1,103 source documents separately for the initial and final actors. These checks bind evidence to those frozen compositions, not to every later working-tree revision.

## Evidence layout and seal status

The independent archive seal is **ACCEPTED**. Durable evidence is retained in [evidence.tar.gz](evidence.tar.gz), with its outer checksum in [SHA256SUMS](SHA256SUMS). Independent extraction verified every inner checksum, all recorded actor/runner/tool binary pins, and byte comparisons for all nine selected production sources. The archive contains no DLL, PDB, key, or profraw files. Binary pins identify the original execution binaries; those binaries are not bundled.

The retained layout is `results/initial/` for selected v1560 DataObject metadata, comparisons, focused/caller/coverage receipts, framework logs and `pdb-review-final/`; `results/final/` for the v1587 result set; and `sources/initial/` and `sources/final/` for the frozen source inputs. `fixture/` contains the five DataObject fixtures, `tools/`, `private/` build configuration, shared metadata under `GenericRoutedPropertyOwnershipParityV1340/`, and central `Directory.Packages.props`. The inner `SHA256SUMS` covers retained files; `results/actors.sha256`, `results/runners.sha256`, and `results/tools.sha256` retain binary pins. This is a sealed evidence bundle, not a self-contained runtime replay.

Independent verification logs remain at `/tmp/dataobject-v1603-inner-verification.log` and `/tmp/dataobject-v1603-binary-verification.log`; temporary extraction duplicates were removed after verification.

Original evidence locations are `/tmp/recovery-v1560-results/` and `/tmp/recovery-v1587-results/`. Final owner evidence includes `owner-focused-second-launcher/`, `owner-whole-source-coverage-second.json`, `owner-caller-launcher/`, `DataObject-slice-comparison.json`, and `pdb-review/`. Initial payload evidence uses each fixture's `*-focused-launcher/`, `*-whole-source-coverage.json`, `*-caller-launcher/`, the seven `*-comparison.json` files, and `pdb-review-final/`. Preserve original paths and actor pins when retaining these bytes. No build or test was run to prepare this documentation.
