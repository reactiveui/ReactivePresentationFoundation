# ContentOperations validation

This validation covers the nonvisual parent association introduced by `d73fb334`. [The feature documentation](../../docs/content-operations.md) describes the child-owned strong reference, identity/replacement/detach, dispatcher validation and native-unverified candidate policies. Event routing and logical-tree/inheritance integration are outside this result.

`Genuine` compiles against Microsoft WindowsDesktop **10.0.13** public reference assemblies. The recorded unchanged binary passes against the frozen actual PresentationCore product. Its before/after SHA256 is `20cd6a48f4464837ea08b6c21d60445bf1bfc7aed1ade78daec5bc9fc930162c`; `records/product-binary-caller.json` identifies the actual loaded product and explicitly disclaims official native runtime equivalence. Native PresentationCore execution is blocked on this Linux host. Metadata/XML evidence establishes declarations; runtime null, threading, arbitrary/self/cycle/foreign-parent acceptance and GC behavior remain RPF candidate policies.

`records/declaration-comparison.json`, `reference-metadata.json`, `product-metadata.json` and `module-metadata.json` record exact public declaration and effective NRT equality. All reference-type positions are oblivious (`Unknown`); no default parameter values or public constructors are added. No private implementation inspection or injection is used.

## Recorded actual-product result

`ProductTests` shares `FocusedTests/Contracts.cs` but references the frozen actual product and own-project dependencies in `artifacts/contentoperations-product-runtime`. All six tests passed, including GC retention/release, parent not retaining child and collection of unreachable cycles. `records/product-focused-tests.txt` and `ProductTests-linux-net10.0.tunit-report.json` retain the run. The root independently reran these six actual-product tests and the gate in `artifacts/root-ContentOperations-review-v3` (`ProductTests-linux-net10.0.tunit-report.json`, `coverage.cobertura.xml` and `receipt.json`). The actual-product unfiltered coverage report and root rerun gate pass 10/10 changed executable lines at 98%; reported branches are 0/0, with percentage N/A. See `product-coverage.cobertura.xml.gz`, `product-changed-coverage.json` and `product-coverage-gate.txt`. This measures changed lines, not whole-product coverage.

The strict root composed build (`artifacts/content-input-composed-v3`) passed in 22.64 seconds, zero warnings/errors, including the four InputEventRegistration source migrations. `product-build.txt` and `central-{sources,dependencies}-{before,after}.sha256` retain the build and unchanged inventories. Frozen hashes in `product-snapshot.sha256` include:

| Artifact | SHA256 |
| --- | --- |
| PresentationCore.dll | `2b73c6e5ae23e7e42ca6cbd976111d3915ff8ffbbd00adbbe4ba4058cd31584a` |
| PresentationCore.pdb | `72c8a556f61071e2c6ce11d53a427d60364d8b415b6bada97667e1c6b21c6a42` |
| RPF.WindowsBase.dll | `c690b8e77e1d7705557f324497dfd1dfae98a9b05eb819ad9911132cc82c5001` |
| RPF.Core.dll | `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b` |
| System.Xaml.dll | `b6509d046a6b5a8c97a07905d230691cc5f19aa8a69b320791c58744d854fb20` |

## Fresh actual-product replay

Run from the repository root with the required SDK and original frozen runtime/caller present. Keep retained `records` immutable. These commands build validation hosts only; `ProductTests` uses binary references and does not rebuild product projects. Stop if the frozen snapshot or caller hash differs. Use a new output directory for every replay.

```sh
set -eu
sha256sum --check validation/ContentOperations/records/product-snapshot.sha256
printf '%s  %s\n' 20cd6a48f4464837ea08b6c21d60445bf1bfc7aed1ade78daec5bc9fc930162c validation/ContentOperations/Genuine/bin/Release/net10.0/ContentOperations.Genuine.dll | sha256sum --check
content_run=$(mktemp -d "$PWD/artifacts/contentoperations-product-replay.XXXXXX")
dotnet build validation/ContentOperations/ProductTests -c Release -m:1 --disable-build-servers -v:minimal
dotnet run --project validation/ContentOperations/ProductTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$content_run"
dotnet build validation/ChangedCodeCoverage -m:1 --disable-build-servers -v:minimal
dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root "$PWD" --report "$content_run/coverage.cobertura.xml" --receipt "$content_run/changed-coverage.json" --manifest validation/ContentOperations/records/changed-lines.json
dotnet build validation/ContentOperations/BinaryCaller -c Release -m:1 --disable-build-servers -v:minimal
dotnet run --project validation/ContentOperations/BinaryCaller -c Release --no-build --no-restore -- "$PWD/artifacts/contentoperations-product-runtime" "$PWD/validation/ContentOperations/Genuine/bin/Release/net10.0/ContentOperations.Genuine.dll" > "$content_run/binary-caller.json"
sha256sum --check validation/ContentOperations/records/product-snapshot.sha256
```

Require six passing tests, a passing changed-line gate, unchanged caller hashes and the recorded actual product path/hash. A replay against changed sources or a different runtime is new evidence and must not replace these frozen receipts.

## Separate isolated module result

`Module` source-links exactly `ContentElement.cs` and `ContentOperations.cs`, with existing own-project WindowsBase output. Its assembly is a focused module, not the complete product. Root `Directory.Build.props` and `Directory.Build.targets` apply to all these projects. The isolated six-test pass and 10/10-line, 0/0-branch (N/A), 98%-gate result are retained in `focused-tests.txt`, `FocusedTests-linux-net10.0.tunit-report.json`, `coverage.cobertura.xml.gz`, `changed-coverage.json` and `coverage-gate.txt`. Its separate genuine caller result is `module-binary-caller.json`.

For a fresh isolated run, use a separate new directory; this builds the isolated source module and cannot establish actual-product behavior:

```sh
set -eu
content_module_run=$(mktemp -d "$PWD/artifacts/contentoperations-module-replay.XXXXXX")
dotnet build validation/ContentOperations/FocusedTests -c Release -m:1 --disable-build-servers -v:minimal
dotnet run --project validation/ContentOperations/FocusedTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$content_module_run"
dotnet build validation/ChangedCodeCoverage -m:1 --disable-build-servers -v:minimal
dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root "$PWD" --report "$content_module_run/coverage.cobertura.xml" --receipt "$content_module_run/changed-coverage.json" --manifest validation/ContentOperations/records/changed-lines.json
```
