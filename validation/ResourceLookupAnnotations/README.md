# Resource lookup nullable annotation validation

This record documents commit `fc87692a`, which aligns the two public
`FrameworkElement` resource-lookup wrappers with the nullable declarations in
Microsoft.WindowsDesktop.App.Ref 10.0.13. It is a historical receipt for the
frozen candidate under `artifacts/resource-lookup-annotations/candidate`, not
verification of every later repository product.

## Metadata and source compatibility

[records/metadata-body-audit.json](records/metadata-body-audit.json) reports
effective `Unknown` nullable state for both returns and both `resourceKey`
parameters, matching the canonical public reference. The public instance,
nonvirtual shape, `System.Object` types, and parameter names also match. The
audit reads no canonical implementation bodies or private fields; it compares
symbolic IL hashes only for RPF's own before/after wrapper bodies. Both hashes
are unchanged, so this is an annotation-only change with no runtime body change.

`Shared/Calls.cs` is compiled with `/nullable:enable /warnaserror+` against the
canonical reference and the candidate. Both passed; the preceding RPF product
reported CS8604 for nullable keys, CS8603 for the optional lookup's return, and
CS8625 for a literal null key. The committed `before-caller.txt`,
`reference-caller.txt`, and `candidate-caller.txt` retain those results.
This is same-source warning compatibility, not execution of a frozen
reference-compiled binary or an official runtime behavior probe. `Unknown`
means oblivious metadata, not a runtime guarantee that null is accepted.

## Focused behavior and coverage

The focused TUnit project references the frozen candidate DLLs rather than
compiling product source into tests. The retained local `focused-tests.log`
records three passed tests, zero failed and zero skipped:

- Found resources retain object identity through both wrappers.
- A missing resource returns null from `TryFindResource` and throws
  `KeyNotFoundException` from `FindResource`.
- Nullable and literal null keys retain `ArgumentNullException` validation.

[records/changed-lines.json](records/changed-lines.json) conservatively selects
the whole two existing expression-bodied wrapper spans at historical source
lines 258 and 265, including their unchanged executable expressions and every
reported branch. Annotation declarations introduce no executable points.
[records/coverage-receipt.json](records/coverage-receipt.json) passed the 98%
minimum with 2/2 executable lines and 2/2 branches (100% each). These counts
describe coverage of the two unchanged bodies; they are not new runtime
coverage, full `FrameworkElement` coverage, or whole-assembly coverage.

## Pinned inputs and reproduction

The audited candidate `PresentationFramework.dll` SHA-256 is
`7f0cf4f83242253c164dffa4d874ba7338ed5127f5c2b49c71a2763ad8f8e2a0`;
the preceding product is
`a89b46020f65d3829c207ff07824b9c8f757081196c32979203dbc020f862fb5`.
The canonical public reference SHA-256 is
`bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`.
`records/candidate.sha256`, `before.sha256`, and `dependency-inputs.sha256`
pin the remaining recorded inputs. The audit-v2 snapshot mentioned in
`records/scope.txt` contains an older pre-repair PresentationCore and must not
be treated as current PresentationCore verification; the metadata/body receipt
uses the pinned candidate binaries identified above.

The exact successful product-build, metadata-audit, caller-compilation,
focused-test, and coverage-gate commands are retained in
[records/invocations.txt](records/invocations.txt). They require the pinned SDK,
reference packs, frozen before/candidate products and matching PDBs. From the
repository root, the caller check is:

```sh
bash validation/ResourceLookupAnnotations/CompileCallers.sh
```

The script uses machine-specific pinned paths and writes local artifacts;
rebuilding or restaging products creates a new validation snapshot. Raw build,
test, and Cobertura outputs are local artifacts under
`artifacts/resource-lookup-annotations`; the selected receipts and hashes are
committed under `records/`.

This evidence establishes the selected public nullable contract and existing
RPF wrapper behavior for the pinned products. It does not establish canonical
runtime resource-lookup behavior, complete resource-system parity, or blanket
parity of the current tree. See [the usage guide](../../docs/resource-lookup-annotations.md).
