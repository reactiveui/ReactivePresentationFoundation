# XamlType parity evidence

This directory holds focused fixtures and frozen receipts for XamlType reflection, collection classification, converter behavior, and related lookup boundaries. It is evidence for the public API contract documented in [`docs/xaml-type.md`](../../docs/xaml-type.md).

## Frozen oracle and scope

`records/frozen-v58.json` identifies the frozen v58 entrypoint and its 1,082 oracle rows. The record binds the archived canonical caller and PDB by SHA-256, binds the oracle by SHA-256, and records the source guards used for the fixture and caller. The original v54 caller and source freeze remain preserved alongside v58. The canonical reference is `Microsoft.WindowsDesktop.App.Ref/10.0.13`; the oracle runtime is `Microsoft.WindowsDesktop.App/10.0.12`.

The focused inputs cover public XamlType reflection and classification, collection and dictionary boundaries, converter selection and conversion, service ordering, interning, and override behavior. The fixture files and frozen JSON records are the source of the observations; this README does not treat a later runtime run as a replacement for the frozen oracle.

## Accepted shared actor result

The accepted shared run is `validation/XamlSchemaFoundationParity/records/actual-attempt1-v66`; an independent review is recorded at `validation/XamlSchemaFoundationParity/records/root-review-v69`. Both use the corrected actor from `artifacts/xaml-schema-composed-v66/actor/System.Xaml.dll`, SHA-256 `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162`, MVID `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`. The v67 source and metadata repair receipts record the rebuilt actor, all source guards, and metadata parity without exemptions.

All 6,296 rows pass in v66, including `Type:protected.runtime.DuckWrappedList`; the focused test exit code is zero and the failure list is empty. Independent v69 review confirms the result against the same actor and package, with exit code zero, empty failures, restoration and manifest checks, and the same unfiltered coverage report. The protected-method-based collection lookup preserves its genuine `NullReferenceException` result through lazy initialization. Public probes established that behavior; the fixture was not modified to manufacture the exception. The earlier v62 discrepancy is resolved.

The v69 coverage receipt reports 1,995/1,999 executable lines (99.80%) and 1,856/1,871 branches (99.20%), above the 98% threshold. All 28 selected source files pass the per-file 98% gate, and the generated-call check passes 4/4. Coverage is a separate measurement from oracle parity. The receipt is `validation/XamlSchemaFoundationParity/records/root-review-v69/coverage-receipt.json`; actor bindings and restoration are in `actual-manifest.json` and `actual-restoration.json`.

## Reproduction and interpretation

The focused project is `XamlTypeParity.csproj`. `TypeParityCases.cs` and the supporting fixture files define the caller cases; `records/frozen-v58.json` names the frozen entrypoint and artifacts. The oracle and boundary records preserve expected observations. `records/source-frozen-v67.sha256` binds the final XamlType implementation inputs. The shared foundation run exercises the type fixture together with the other schema foundation fixtures, so its aggregate result must not be attributed solely to this focused project.

Canonical implementation guidance is retained under `records/guidance/`. `guidance-provenance-complete.json` records the upstream source URLs, per-file SHA-256 values, and MIT license provenance. This source material is implementation guidance, not a substitute for the frozen runtime observations.

These fixtures exercise reflection and converter behavior through managed callers. They do not claim native parser coverage, full XAML document-load parity, or success of every construction path. In particular, collection shape discovery and successful construction/population are distinct behaviors.
