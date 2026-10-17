# Generator and routed event-data contracts: accepted evidence

Verification accepted on 2026-10-17 covers `GeneratorPosition`, `RequestBringIntoViewEventArgs` and its delegate, `ScrollChangedEventArgs` and its delegate, and `ItemsChangedEventArgs` and its delegate in `PresentationFramework`. The retained candidate was executed on .NET 10.0.13. Callers compiled against genuine WindowsDesktop 10.0.13 reference assemblies ran unchanged against the six physical candidate assemblies.

| Fixture | Focused tests passed | Whole-file executable lines | Reported branches |
| --- | ---: | ---: | ---: |
| [GeneratorPosition](../../../validation/GeneratorPositionParityV1455/README.md) | 4/4 | 12/12 | 6/6 |
| [RequestBringIntoViewEventArgs](../../../validation/RequestBringIntoViewEventArgsParityV1456/README.md) | 3/3 | 9/9 | 0/0 |
| [ScrollChangedEventArgs](../../../validation/ScrollChangedEventArgsParityV1457/README.md) | 3/3 | 23/23 | 0/0 |
| [ItemsChangedEventArgs](../../../validation/ItemsChangedEventArgsParityV1458/README.md) | 6/6 | 14/14 | 0/0 |

All 16 focused tests passed with zero failures and zero skips. All four caller hosts exited successfully without timeout. Loop iterations inside contract methods are not additional tests. Coverage uses whole selected source files, with no ranges: all reported executable lines and branches were covered. A 0/0 branch result means no branches were reported, not additional branch observations. Coverage is bounded to those source files rather than the whole framework.

All seven full declared public/protected metadata comparisons passed raw and semantic equality, including nullable encodings. Metadata-comparer negative probes rejected every recorded leaf mutation:

| Type | Rejected leaf mutations |
| --- | ---: |
| GeneratorPosition | 369 |
| RequestBringIntoViewEventArgs | 126 |
| RequestBringIntoViewEventHandler | 159 |
| ScrollChangedEventArgs | 546 |
| ScrollChangedEventHandler | 159 |
| ItemsChangedEventArgs | 214 |
| ItemsChangedEventHandler | 159 |

These are metadata-comparer mutation counts, not behavioral mutation-test totals or TUnit test counts. The comparisons and whole-file coverage judgments are retained as JSON receipts alongside their underlying observations and Cobertura reports.

The accepted strict build is `results/framework-fourth.log`, which records zero warnings and zero errors. Earlier build attempts remain in the record; they are not the acceptance result. PDB identity and all-source checksum review passed for six modules and 1,074 PDB documents. The closure comprises `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml`; caller output records their physical hashes. The PDB review ties the candidate modules to the retained source snapshot, including generated documents.

## Retained package

[evidence.tar.gz](evidence.tar.gz) contains `results/`, `sources/`, and `fixture/`: verification logs and receipts; source/configuration snapshots; the exact validation fixtures, canonical guidance, and verification tool sources. Actor, runner, and caller hashes are retained for identity. Executable binaries are not included. [SHA256SUMS](SHA256SUMS) records the sealed evidence checksum. Temporary absolute paths in receipts identify the original execution locations and are not repository dependencies.

The package supports the bounded value, payload, delegate, and custom routed-dispatch contracts documented by the linked fixtures. It does not establish an item-container generation engine, collection-position mapping, automatic event production, framework bring-into-view integration, `ScrollViewer.ScrollChanged` integration, a scrolling engine, virtualization, layout, rendering, all-target-framework acceptance, or Windows WPF runtime replay. Official reference compilation and metadata comparison provide reference-contract evidence; candidate execution is not a Windows runtime oracle.
