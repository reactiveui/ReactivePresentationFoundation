# ZoomPercentageConverter validation

This harness checks the bounded public `System.Windows.Documents.ZoomPercentageConverter` contract. `GenuineCaller` compiles against the official 10.0.13 reference assemblies; its calls execute directly against the product inside the five focused tests. The tests cover culture selection, accepted types and targets, percent patterns and single-character removal, NaN/infinity, parse failures, and shared unset-sentinel identity.

`Guidance` retains the genuine v10.0.0 implementation and license as source guidance. It is not a Windows execution oracle. The simple `Metadata` harness is supplemented by the full metadata utility from `ContentMetadataAttributesParityV945/Metadata`, which retains effective nullability and checks scalar mutation controls.

The retained run, exact metadata comparison, sources, receipts, and coverage report are documented in [the evidence capsule](../../docs/validation/zoom-percentage-converter-2026-10-17/README.md). Runner DLLs and PDBs are intentionally omitted; artifact identity hashes are retained. No whole-framework or full DocumentViewer support is claimed.
