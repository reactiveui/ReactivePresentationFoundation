# Changed executable code coverage

This standalone C# gate requires at least **98% line coverage and 98% branch coverage** for the selected handwritten changed C# source, using exact counts rather than rounded percentages. It consumes one Microsoft Code Coverage Cobertura report and an explicit source scope. It never merges reports or guesses whether branch identities in separate reports are equivalent.

Use focused TUnit projects so collecting evidence does not run the existing full test suites. Reference the actual product DLL with matching PDB, or link the exact product sources into a focused assembly. Add `Microsoft.Testing.Extensions.CodeCoverage` (version 18.12.0 is centrally pinned) to the focused test project. The collector command below writes the single Cobertura report consumed by the gate; the gate command evaluates it against the changed-source selection and writes a reviewable receipt.

From the repository root:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet run --project validation/YourModule/FocusedTests/FocusedTests.csproj -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory /absolute/path/to/module-evidence

dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root /workspace/ReactivePresentationFoundation \
  --report /absolute/path/to/module-evidence/coverage.cobertura.xml \
  --receipt /absolute/path/to/module-evidence/receipt.json \
  --file src/RPF.WindowsBase/NewProductFile.cs
```

Repeat `--file` to include whole source files. For changed executable lines in existing files, use `--manifest changed-lines.json` instead of `--file`:

```json
{
  "files": [
    { "path": "src/RPF.WindowsBase/NewProductFile.cs", "ranges": null },
    { "path": "src/RPF.WindowsBase/ExistingProductFile.cs", "ranges": [
      { "start": 120, "end": 125 },
      { "start": 142, "end": 142 }
    ] }
  ]
}
```

Ranges are inclusive source line numbers in the final source. Derive them from all added/modified lines in `git diff --unified=0` against the stated baseline; select every new product file in full. A removed line has no executable point in the final assembly. Do not select only the lines already covered. Keep the baseline, final diff, manifest, test invocation, and receipt together for review. Recollect after any product source edit. The receipt records the SHA-256 hash of the Cobertura report and of each selected source file, so reviewers can identify the measured inputs. These hashes do not prove that the report came from the intended binary or that its PDB matches the current source; preserve and review the focused project, collector invocation, build inputs, and evidence together.

The denominator is the union of reported executable source lines in the selected scope and every reported branch on those lines. It excludes unchanged source outside manifest ranges, non-executable comments/declarations/blank lines, test code, and unrelated product files. Generated code emitted for constructs such as `[GeneratedRegex]` is not handwritten changed-source scope; do not select or count generated files as authored product source. The gate does not configure collector source/member exclusions. A focused source-linked module should include every reported executable member in the selected product files, including unexecuted members; collector exclusions can invalidate the evidence and must be reviewed. The standard collector defaults are sufficient for the focused invocation above. This evidence does **not** establish 98% coverage of the whole repository, an entire product assembly, or unreported code.

The parser uses class-level line entries, avoiding their duplicated method-level entries. It unions hit status for shared physical lines across distinct classes and adds their distinct branch counts. Missing selected files, empty executable scopes, invalid counts, duplicate classes/lines, and ambiguous source roots fail closed. A selected file can contain only non-executable changed lines, but the overall scope must contain executable lines. A scope with zero reported branches records `0/0` with a null percentage; this is explicit and does not manufacture covered branches.

Exit codes: `0` meets both thresholds; `1` misses either threshold (receipt still written); `2` rejects input or cannot write evidence. Receipts contain exact totals, each executable source line and its branch counts, selected ranges, and source/report SHA-256 hashes.

The gate's own focused suite contains 12 passing tests. Against the complete handwritten `Program.cs` scope, its receipt measured **118/119 lines (99.16%)** and **125/126 branches (99.21%)**, meeting both thresholds. This is a scoped self-check of the helper, not evidence for other changed product source.

The gate's focused tests are independently runnable and collect their own coverage:

```sh
dotnet run --project validation/ChangedCodeCoverage/Tests/ChangedCodeCoverage.Tests.csproj -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory /workspace/ReactivePresentationFoundation/artifacts/changed-coverage-helper
dotnet run --project validation/ChangedCodeCoverage -- \
  --report artifacts/changed-coverage-helper/coverage.cobertura.xml \
  --receipt artifacts/changed-coverage-helper/receipt.json \
  --file validation/ChangedCodeCoverage/Program.cs
```
