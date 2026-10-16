# ContentElement routing validation

This directory retains the focused evidence for `a29f6f79`, built from baseline `73e0fc9de252193486e2452c9f18911bbcb84824`. See the [behavior and compatibility boundaries](../../docs/content-element-routing.md). This README documents the retained snapshot; future Focus changes must not be read back into its metadata or counts.

`FocusedTests` references actual product assemblies rather than source-linked substitutes. The original run and independent root rerun pass **14/14 tests**, including content/visual Bubble, Tunnel and Direct routes, boundary stops, access/cycle failures before handlers, snapshots under mutation and nesting, class/instance Handled transitions, multicast removal, typed adapters, keyboard hooks, UIElement regression behavior, source identity, reentry and failure cleanup. The unchanged `Genuine` caller is compiled solely against WindowsDesktop 10.0.13 references before execution against RPF. An ASTRA read-only review found no defect.

The strict composed PresentationCore build completed with **0 warnings, 0 errors in 36.49 seconds**. Its DLL SHA256 is `d75849cf0aab93520794594e5e715c78d88c8e0ae229b1a38f5ab8866c860525`. It used pinned WindowsBase `ef543db4433ffc146d6ce017f13c76c311bd592611d5200b6da28b4bf4890688` (including the new hooks, then uncommitted) and System.Xaml `b6509d046a6b5a8c97a07905d230691cc5f19aa8a69b320791c58744d854fb20`. These are composed dependency identities, not an assertion that this commit alone produced them. Before/after inventories and exact execution-copy hashes retain the dependency boundary.

The root gate independently reproduces **81/81 changed executable lines and 74/74 reported branches**, both 100%, against the 98% threshold. The denominator covers all new executable code and changed executable ranges, not all PresentationCore code. One unfiltered actual-product collector invocation supplied each report; there are no source/member exclusions or merged reports. `records/coverage.cobertura.xml.gz` retains the original raw report: decompress it before comparing its SHA256 with the receipt. The root rerun report and receipt remain under `artifacts/root-content-routing-review-v3/`.

Metadata checks compare selected public declarations, XML and effective NRT against 10.0.13. Three-argument AddHandler is exact. Two-argument AddHandler, RemoveHandler and RaiseEvent retain three explicit differences: ordinary public nonvirtual C# methods versus WPF final virtual new-slot interface methods. All other selected metadata matches. These tests do not claim full ContentElement/IInputElement compatibility. Future Focus work may close those three gaps; this retained snapshot does not. Native Windows behavior remains unverified because genuine PresentationCore cannot execute on this Linux host; reference bodies were never inspected or executed.

## Retained records

- `records/scope.json`, `baseline.txt`, source diffs and `changed-lines.json`: scope and frozen changed-code denominator.
- `reference-metadata.json`, `reference-xml.xml`, `candidate-metadata.json`, `metadata-comparison.json`: selected metadata/NRT comparison and the three flag gaps.
- `inputs-before.json`, `inputs-after.json`, `execution-copies.json`, `actual-execution.json`: source, product/PDB, reference and caller identities, unchanged inputs and loaded assembly locations/MVIDs.
- `focused-build.txt`, `focused-coverage.txt`, `coverage-receipt.json`, `coverage.cobertura.xml.gz`, `commands.txt`: original focused execution and raw coverage. Composed build logs and source/dependency inventories remain under `artifacts/content-routing-composed-v3/`.

## Safe reproduction

Activate `/workspace/setup/activate.sh`, set `DOTNET_PROCESSOR_COUNT=2`, and use a fresh output directory outside `records`, for example `artifacts/content-routing-rerun-YYYYMMDD-HHMMSS`. Preserve the retained records. Build required actual products under the normal strict repository settings before compiling the genuine caller and focused harness; do not substitute assemblies or disable analyzers to obtain a passing result.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
routing_run="$PWD/artifacts/content-routing-rerun-$(date -u +%Y%m%d-%H%M%S)"
mkdir -p "$routing_run/records"
dotnet build validation/ContentElementRouting/Genuine -c Release -v:minimal
dotnet build validation/ContentElementRouting/FocusedTests -c Release -v:minimal
dotnet build validation/ContentElementRouting/Evidence -c Release -v:minimal
dotnet build validation/ContentElementRouting/Metadata -c Release -v:minimal
export CONTENT_ROUTING_EXECUTION_RECORD="$routing_run/records/actual-execution.json"
dotnet run --project validation/ContentElementRouting/Evidence -c Release --no-build -- capture "$PWD" "$routing_run/records" Release
dotnet run --project validation/ContentElementRouting/FocusedTests -c Release --no-build -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$routing_run"
dotnet run --project validation/ContentElementRouting/Evidence -c Release --no-build -- verify "$PWD" "$routing_run/records" Release
dotnet run --project validation/ChangedCodeCoverage -- --source-root "$PWD" --report "$routing_run/coverage.cobertura.xml" --receipt "$routing_run/records/coverage-receipt.json" --manifest validation/ContentElementRouting/records/changed-lines.json
```

The committed changed-lines manifest, not the fresh capture's manifest, preserves the original denominator: the capture tool compares against current HEAD, which already includes this implementation. After later source changes, reassess the manifest and source hashes explicitly. For a new metadata capture, use the Metadata program's arguments recorded in `records/commands.txt`, replacing every output path with a fresh path and retaining the genuine reference inputs. Do not overwrite the historical comparison. Gzip raw output with `gzip -n` only after all checks finish; keep the full unfiltered report.
