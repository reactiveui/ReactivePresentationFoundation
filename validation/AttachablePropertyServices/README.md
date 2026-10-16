# Attachable property services validation

This slice validates `System.Xaml.AttachablePropertyServices` and `IAttachedPropertyStore` as CLR storage APIs. See the [usage and behavior guide](../../docs/attached-property-services.md) and [identifier guide](../../docs/attachable-member-identifier.md). It does not establish XAML parser, serializer, or dependency-property integration.

## Accepted evidence

The accepted composed actor compiles identifier and services together. Its System.Xaml DLL SHA-256 is `fc6d65c79e88f21c0cad0d6fa49c64486688c2191b92b65ab06ab304834db895`; its portable PDB SHA-256 is `a96a200397152d7586e8ecb0e71cd69a8c0a461f4bcf8938796d55a572c6873d`. The [strict build](records/product-builds/strict-build.txt) completed in 6.57 seconds with zero warnings and errors; [source inputs](records/product-builds/sources-before.sha256) passed the [after check](records/product-builds/sources-after-check.txt).

The [product metadata comparison](records/product/metadata-comparison.diff) is empty. [Reference metadata](records/product/reference-metadata.json) and [product metadata](records/product/product-metadata.json) cover the exact public shape, parameter names, flags, attributes, nullable annotations, and generic constraints against the canonical WindowsDesktop 10.0.13 reference. The focused fixture also checks the interface implementation map; the earlier missing-row discrepancy is resolved.

The independent [root probe](records/root/probe/product.json) runs the unchanged Probe DLL compiled against that canonical 10.0.13 reference. All **135** [product observation rows](records/root/probe/product-observations.json) exactly match the [genuine 10.0.12 observations](records/root/probe/oracle-observations.json). Caller DLL/PDB [before hashes](records/root/probe/canonical-caller-before.sha256) pass the [after check](records/root/probe/canonical-caller-after-check.txt). Product-side observations and comparisons are retained in [records/product](records/product/).

The [agent focused run](records/product/focused-tests.txt) and independent [root focused run](records/root/focused-tests.txt) each passed all **11 actual tests**, including identity storage, identifier equality, null and uninitialized instances, direct store argument/result propagation, absence of service-provider lookup, generic type tests, copy validation order, reentrant callbacks, concurrent writers, and collection of an owner with a self-referencing value. The tests also inspect public metadata and actual loaded product/symbol identity.

The [whole-services coverage gate](records/product/coverage-gate.txt) reports **49/49 lines and 40/40 branches (100%)**, exceeding the 98% minimum. The full [agent coverage](records/product/coverage.cobertura.xml.gz) and independent [root coverage](records/root/coverage.cobertura.xml.gz) are retained. This is the services slice's coverage, not the aggregate assembly percentage printed by the collector. [Actual DLL/PDB inspection](records/product/interface-zero-executable.json) finds five abstract interface methods, each RVA 0, and zero executable portable-PDB sequence points; interface coverage is N/A.

The [root runtime identity](records/root/runtime-identity.json) records the actual loaded path and MVID `ec789588-1308-4803-b6a0-50fdbd8e017a`. Prelaunch DLL/PDB byte guards establish actor identity before collection. The coverage collector instruments the execution copy, so its recorded runtime disk hash is not the original actor hash. The entire [execution-file baseline](records/root/execution-before.sha256) passed the [restoration check](records/root/execution-after-check.txt) afterward. Product actor hashes likewise pass their [after check](records/product/actor-after.txt).

## Provenance and limits

The accepted services run is `services-agent-final` in the coverage-gate receipt. The initial runtime-byte guard failure in retained `preflight*` records was a preflight attempt superseded by that final run; it is not acceptance evidence. Earlier baseline and oracle records remain provenance. The receipts above describe the composed actor verified for code revision `931acaf9`; they should not be generalized to later source changes without renewed verification.

`run-product.sh`, `Probe`, `Metadata`, `SymbolProof`, and `FocusedTests` retain the validation machinery. The documentation followup used existing receipts only and did not rebuild or rerun the actor.
