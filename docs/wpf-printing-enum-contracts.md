# System.Printing enum declaration contracts

Fourteen public `Int32` enum declarations (139 literals) belong to `RPF.System.Printing`, producing physical owner `System.Printing.dll`. The strict Release build passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors. The net10.0 candidate passed all 14 complete symbolic contract metadata comparisons against the pinned WPF 10.0.13 reference. All 14 comparisons against genuine runtime metadata **failed**: each runtime type additionally has `BeforeFieldInit` in its TypeDef flags. Runtime metadata parity remains unresolved.

The metadata gate compares assembly identity, resolved type and field signatures, constants, modifiers, interfaces and type/field attributes including raw blobs. It sorts fields by name, so this is exact equality of its symbolic contract representation, not PE byte equality or a field declaration order guarantee. It does not discard or normalize the failing type flag.

| Contract | Declaration meaning |
|---|---|
| `System.Printing.EnumeratedPrintQueueTypes` | `[Flags]`; queue enumeration labels. |
| `System.Printing.LocalPrintServerIndexedProperty` | Local server property identifiers. |
| `System.Printing.PrintJobPriority` | Priority labels; `Default=Minimum=1`. |
| `System.Printing.PrintJobStatus` | `[Flags]`; job status labels. |
| `System.Printing.PrintJobType` | Job format labels, including `Xps=1`. |
| `System.Printing.PrintQueueAttributes` | `[Flags]`; queue attribute labels. |
| `System.Printing.PrintQueueIndexedProperty` | Queue property identifiers. |
| `System.Printing.PrintQueueStatus` | `[Flags]`; queue status labels. |
| `System.Printing.PrintQueueStringPropertyType` | Queue string property identifiers. |
| `System.Printing.PrintServerEventLoggingTypes` | `[Flags]`; logging labels; `LogAllPrintingEvents=5`. |
| `System.Printing.PrintServerIndexedProperty` | Server property identifiers. |
| `System.Printing.PrintSystemDesiredAccess` | Access request labels; no `[Flags]` attribute. |
| `System.Printing.PrintSystemObjectLoadMode` | Object loading labels. |
| `System.Windows.Xps.XpsDocumentNotificationLevel` | Notification labels; physical owner remains `System.Printing.dll`. |

For example, `PrintJobType.Xps` is the integer 1 and `PrintServerEventLoggingTypes.LogAllPrintingEvents` is the integer 5. These declarations provide symbolic values for callers; they provide no printing backend, driver, spooler, queue operation, access enforcement, event logging or XPS notification implementation. Windows printing behavior has not been exercised. SDK 27-package caller integration remains pending.

The gate proves the entire candidate contains exactly 14 enums, zero declared method definitions and zero executable bodies (15 PE TypeDefs including `<Module>`). Executable line and branch denominators are zero: coverage is N/A, not 100%.

The [dated validation record](validation/printing-enums-2026-10-18/README.md) retains source provenance, MIT licensing, current product sources, build logs, all raw extracts and 28 comparison results, and gate source. The proposed source emitter design v3318 supplies no accepted runtime result; a future fix requires fresh build and metadata evidence.

Later SDK source integration and its actual selection-test results are tracked in the [common SDK/package admission record](validation/enum-sdk-admission-2026-10-18/README.md). The pending statements above describe this owner metadata evidence set; consult the common record for later gates. Its measured changed-scope coverage passes; none of that integration changes the metadata failures or behavioral boundaries recorded here.
