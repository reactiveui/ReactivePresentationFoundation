# XAML node and background-reader pipeline parity

This validation combines the node-buffer and background-reader contracts in one actual-producer run. The node guide is [XAML node streams and buffers](../../docs/xaml-node-pipeline.md); the companion guide is [Background XAML readers](../../docs/xaml-background-reader.md). The preparation history remains in [README-v76](README-v76.md).

## Frozen callers and scope

The immutable `artifacts/pipeline-fixtures-v76` package contains four distinct genuine caller DLL/PDB pairs with independent SHA-256, MVID, and portable-PDB identity anchors. The callers preserve 119 node observations, 25 original background observations, 10 background v2 observations, and 12 background v3 observations: 166 named observations total. These are distinct scenarios; the original 93 node cases are already included within the 119 and are not added again. Runtime identity comes from the loaded assembly manifest and runtime audit, not compile-time dependency labels.

The combined case coverage concerns the public contracts of `XamlWriter`, `XamlNodeList`, `XamlNodeQueue`, and `XamlBackgroundReader`. It does not cover the repository's other XAML API surface (including the separate 490-row declaration cohort), XML parsing, full WPF, or native Windows integration.

## Actual producer run

`records/actual-attempt1-v80/` retains the actual build and test logs, observation JSON, coverage report, source checks, inventory, manifest, and restoration receipt. The unfiltered actual-DLL run passed six tests and captured all 166 genuine observations. In one Cobertura report, all seven in-scope product files had 100% line and branch coverage (253/253 lines, 97/97 branches). The node files accounted for six files at 143/143 lines and 45/45 branches; the background-reader files accounted for the remaining 110/110 lines and 52/52 branches. No collection filters were used.

The receipt ties the actor to its actual build manifest and checks the guarded source, dependencies, build inputs, inventories, and restored state. The accepted v82 actor identity is System.Xaml MVID `bdfc5425-6334-4673-8e4e-94fce3862f98`, SHA-256 `16fcb384bdf3076389bf8f677d031cbe9262d2c3e977e79d7539633d706c792a`, as recorded in `records/root-review-v82/actual-manifest.json`. The independent replay passed all six tests, matched all 166 observations, produced the same full coverage result, exited 0, and confirmed paths restored and the manifest unchanged. The official runtime used by the frozen behavior callers was WindowsDesktop 10.0.12; canonical metadata was inspected against WindowsDesktop 10.0.13, and those are separate evidence sources.

The independent root replay/review is preserved under `records/root-review-v82/` and confirms the result. The coverage result is limited to these seven product files and these exercised caller scenarios. It does not imply full repository coverage or complete WPF parity.

## Related evidence

The node caller and its 119-case oracle, frozen artifacts, source hashes, public Microsoft guidance provenance, and preliminary metadata capture live in `../XamlNodePipelineParity/`. Exact four-type/57-row metadata comparison and the root independent replay plus eight negative controls are retained under `../XamlPipelineMetadata/records-root-v77`, `records-root-v78`, and `records-root-v79`. [Compressed producer records](records/product-build-v79/) retain the strict build and its guards.
