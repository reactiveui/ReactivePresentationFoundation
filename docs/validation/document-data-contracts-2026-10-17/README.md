# Document and data leaf contracts — accepted 2026-10-17

This record accepts six standalone public API contracts against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 metadata and the retained candidate actor closure. The [evidence archive](evidence.tar.gz) and [SHA-256 manifest](SHA256SUMS) retain receipts, source and proof history, and fixtures. The archive contains `results/` (all recovery receipts, including failed attempts), `sources/` (the retained source snapshot), and `fixture/` (the four validation harnesses, aggregate fixture, filter tests, metadata comparator, and coverage/PDB tooling sources). Receipt paths below are relative to `results/`; original absolute paths in receipts describe the execution environment.

| Contract | Raw metadata equality | Rejected leaf mutation controls |
| --- | --- | ---: |
| `InitializingNewItemEventArgs` | PASS | 65 |
| `FilterEventHandler` | PASS | 159 |
| `PagesChangedEventArgs` | PASS | 117 |
| `PagesChangedEventHandler` | PASS | 159 |
| `PaginationProgressEventArgs` | PASS | 117 |
| `PaginationProgressEventHandler` | PASS | 159 |

All six `*-comparison.json` receipts report `passed`, `rawEqual`, and `semanticEqual` as true. The total is 776 rejected leaf mutation controls. This compares declared public/protected metadata, including raw nullable encodings; it does not substitute semantic normalization for raw equality.

| Focused verification | Passing cases | Whole-file executable lines | Executable branch outcomes |
| --- | ---: | --- | --- |
| Initializing new item | 6 | 4/4 (100%) | 0; N/A |
| Pages changed | 7 | 6/6 (100%) | 0; N/A |
| Pagination progress | 8 | 6/6 (100%) | 0; N/A |
| Filter handler | 1 new case within 11 passing aggregate cases | Declaration-only; N/A | Declaration-only; N/A |

The filter aggregate's remaining 10 passing cases are existing context, not 10 additional new tests. The three event-data coverage results are recorded in each harness's `whole-source-coverage.json` and `coverage.cobertura.xml`, with focused execution in `focused-launcher`. Their zero branch denominators do not establish 100% branch coverage. Delegate declarations have no ordinary executable source implementation.

All four callers compiled against genuine 10.0.13 WindowsDesktop reference assemblies and passed against the candidate on actual .NET 10.0.13. Final receipts are `InitializingNewItemEventArgsParityV1413/caller-launcher/receipt.json`, `PagesChangedEventArgsParityV1419/caller-launcher/receipt.json`, `PaginationProgressEventArgsParityV1420/caller-launcher/receipt.json`, and `FilterEventHandlerParityV1414/caller-third-launcher/receipt.json`. The filter's first and second failed launches remain in `caller-launcher` and `caller-second-launcher`; the final passing launch does not erase those failures. The filter focused aggregate is retained in `filter-aggregate-launcher`.

`framework-second.log` records the accepted strict framework rebuild with zero warnings and zero errors. `pdb-review/identity-receipt.json` records `passed: true` and `identityAndAllSourcesVerified: true`, covering 1,065 PDB source documents across six actor modules. This ties the retained actor DLL/PDB identities to reviewed sources; earlier build and acceptance attempts remain evidence history rather than successful receipts.

This acceptance covers standalone event-data and delegate contracts only. It does not establish a paginator, document layout or event integration, a DataGrid initialization engine, a CollectionView filtering engine, full WPF parity, all-target-framework acceptance, or a Windows runtime behavioral oracle. The genuine-reference callers execute against the candidate implementation; they are not Windows WPF runtime replay.

The guides and harness records are [initializing new item](../../initializing-new-item-event-args.md), [filter handler](../../filter-event-handler.md), [pages changed](../../pages-changed-event-args.md), and [pagination progress](../../pagination-progress-event-args.md). Their harness directories preserve the canonical source guidance and reproduction fixtures.
