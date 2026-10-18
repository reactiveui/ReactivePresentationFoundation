# Collection view declarations — 2026-10-18

Accepted after root's independent extraction and verification. The [independent verification log](independent-verification.log) checks the outer digest, every member, all 1,128 product and eight tool source documents, the four complete new source files, and actual input hashes. The archived README retains the preacceptance staging state.

Four declarations are defined directly in the `WindowsBase` facade with the canonical `WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35` identity: `System.ComponentModel.IEditableCollectionView`, `NewItemPlaceholderPosition`, `IEditableCollectionViewAddNewItem`, and `ICollectionViewFactory`. This cohort adds contracts usable by consumer implementations. It does not implement an editable collection view, a collection view factory pipeline, or a production collection view service.

The strict facade build passed with zero warnings and errors in 6.96 seconds. The retained v1817 cohort contains six product DLL/PDB pairs and two dependency DLLs. Its PDB receipt verifies all 1,128 source document entries. This recovery source snapshot is the source authority for that cohort; no exact Git checkout build is asserted.

Full raw .NET 10.0.13 metadata comparisons passed without dropping owner, attribute or nullable metadata:

| Declaration | Rejected leaf mutations | Rejected cardinality mutations |
| --- | ---: | ---: |
| `IEditableCollectionView` | 570 | 274 |
| `NewItemPlaceholderPosition` | 36 | 27 |
| `IEditableCollectionViewAddNewItem` | 75 | 45 |
| `ICollectionViewFactory` | 22 | 17 |

Additional editable-interface controls reject 13 selected contract changes, enum controls reject six changes, and both whitespace controls pass. The independent add-item comparison/PE check passes and rejects 75 leaf and 50 cardinality mutations. The factory PE/metadata check also passes.

Genuine callers compiled against the pinned Microsoft .NET 10.0.13 reference assemblies run on the actual candidate closure. The editable caller dispatches all 17 methods/accessors and checks three enum literals. The add-item caller verifies its inherited contract and explicit dispatch, and five manifest controls pass. The factory caller passes with result 31 under the strict eight-assembly load guard. The factory caller returns `null`; its existing `ICollectionView` return type remains physically defined in `RPF.WindowsBase`. This cohort does not repair that earlier defining-owner difference.

Production line and branch coverage is **N/A**, since the four complete new files have zero executable method bodies. PE checks verify all 17 editable, two add-item and one factory MethodDefs are abstract with RVA 0. The enum has no MethodDefs; its three literals and `Int32 value__` backing field are checked. Consumer implementations are validation code and do not establish production editing behavior or production coverage.

The earlier v1790 eight-assembly baseline is retained separately from the v1817 candidate manifest. Historical v1767 fixture records remain labeled historical. Baseline hashes must not be substituted for candidate pins.

[evidence.tar.gz](evidence.tar.gz) and its [SHA-256 ledger](evidence.tar.gz.sha256) retain the full frozen source closure, all source document hashes, three public source fixtures and their privately executed v1819 adaptations, full metadata and mutation receipts, runtime receipts, build logs, root acceptance ledgers, and actual tool source provenance. The upstream MIT interface/enum declaration files and licenses are retained; no Microsoft implementation method bodies or compiled payloads are bundled. The v1199 bounded-process/PDB tool projects and all eight physical PDB source documents are backed by the retained v1781 provenance proof.

[seal-verification.log](seal-verification.log) records preparation checks. Root separately verified a fresh extraction, source pins and outer archive hash. Negative compilation rejected a missing `CancelEdit` and incorrect `AddNewItem` signature with CS0535, and unsupported `CreateView(0)` with CS1501. Eleven editable-view, five add-item and six factory closure controls rejected damaged inputs; restored positive checks passed. Root's final review and validation-summary records are included inside the sealed archive. The factory source-SDK path was not run.
