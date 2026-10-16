# Rich XAML font weight parsing validation

This slice validates the single replacement assignment in `RichXamlCodec.ReadFontFace`, at final source line 313, against baseline `7977d9ebab70481d29573303bc250167f2a0a6ab`. The partial font-weight switch now delegates to `FontWeightConverter.ConvertFromInvariantString`. The serializer and other codec code are unchanged by this slice. See [product behavior](../../docs/rich-text-font-weight-parsing.md).

## Accepted result

The final actor run and independent root rerun each passed **8/8 tests** with no skipped tests. The independent root's final unfiltered coverage report passes the changed-code gate at **1/1 executable line (100%)** and **0/0 reported branches (N/A)**. Only the assignment at `RichXamlCodec.cs:313` is the changed-code denominator; this is not whole-codec coverage. Collection uses no source or assembly exclusions and no report merges.

The frozen actor is `artifacts/font-values-composed-v8/actor`. Its strict PresentationCore and PresentationFramework builds passed in **40.28 seconds** and **72.10 seconds**, respectively, each with zero warnings and errors. Producer builds belong to the composed actor evidence; this validation harness does not build the product.

| Retained record | Purpose |
| --- | --- |
| [product.diff](records/product.diff), [source-freeze.sha256](records/source-freeze.sha256), [baseline.txt](records/baseline.txt) | Product change and source identity |
| [execution.json](records/execution.json) | Actor, build/replay commands, scope, and history |
| [actor-results](records/actor-results/) | Final eight-test actor report and unfiltered coverage |
| [root-results](records/root-results/) | Independent final eight-test rerun and unfiltered coverage |
| [root-coverage-receipt.json](records/root-coverage-receipt.json) | Passing independent changed-line gate |
| [root-actor-before.json](records/root-actor-before.json), [root-actor-runtime.json](records/root-actor-runtime.json), [root-actor-after.json](records/root-actor-after.json) | Independent prelaunch binding, loaded assembly observations, and restoration |

The `actor-before.json`, `actor-runtime.json`, and `actor-after.json` files provide the corresponding final actor-run records. The evidence launcher reads frozen PE metadata before starting the child process, checks actor copies, and prebinds expected paths, MVIDs, and SHA-256 values. A runtime test checks PresentationFramework, PresentationCore, WindowsBase, and the focused caller against those expectations. After collection, every recorded actor and execution DLL/PDB, caller, and execution JSON file must match its prelaunch hash. Both accepted runs report successful restoration.

## Public-path assertions

[FocusedTests/Contracts.cs](FocusedTests/Contracts.cs) contains eight tests, including the runtime binding test. The behavioral tests exercise:

- All 16 aliases in original, lower, and upper case through `TextRange.Load`.
- All 999 valid numeric values through actual XAML load, save, and reload, including a separately constructed programmatic document for each weight.
- Default weight and every alias through canonical serialization, including `ExtraLight`, `ExtraBold`, and `ExtraBlack`.
- HTML CSS weights 200, 800, and 950 through `TextRange.Load` with `DataFormats.Html`, followed by XAML save/load.
- Invariant parsing under custom current/UI/default thread cultures, including whitespace, signs, and leading zeroes.
- Exact exception types for invalid tokens and out-of-range integers, plus `weightValue`/`ActualValue` for range errors; the original document text remains `unchanged\r\n` after failure.
- `TextElement` dependency-property ownership/type and inherited or overridden weights on `FlowDocument`, `Paragraph`, and `Run`.

These assertions establish repository codec regression behavior. They are not a genuine WPF runtime behavior comparison. Public MIT-licensed WPF v10.0.0 guidance for the accompanying font value changes has its own [provenance and validation guide](../FontWeightValueParity/README.md).

## Replay

From the repository root, use the frozen actor without rebuilding producers:

```sh
dotnet build validation/RichXamlFontWeightParsing/FocusedTests/FocusedTests.csproj -c Release -p:ProductDir=/workspace/ReactivePresentationFoundation/artifacts/font-values-composed-v8/actor --nologo -v minimal
dotnet build validation/RichXamlFontWeightParsing/Evidence/Evidence.csproj -c Release --nologo -v minimal
dotnet validation/RichXamlFontWeightParsing/Evidence/bin/Release/net10.0/Evidence.dll artifacts/font-values-composed-v8/actor validation/RichXamlFontWeightParsing/FocusedTests/bin/Release/net10.0 validation/RichXamlFontWeightParsing/records/replay --coverage --coverage-output-format cobertura --coverage-output replay-coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/validation/RichXamlFontWeightParsing/records/replay-results
```

Use a new receipt prefix/results directory to preserve acceptance records. `execution.json` retains the original actor and root invocations. The launcher currently uses `/workspace/toolchains/dotnet/dotnet` and the original commands assume this checkout location.

## Historical attempts

The `fixture-indent-attempt*` records retain a failed fixture attempt: pretty-print indentation created leading whitespace runs that the passive XAML loader correctly preserved. The fixture now uses `SaveOptions.DisableFormatting`. The passing `pre-html-seven-test*` records predate the HTML regression test. Neither historical set is acceptance evidence for the final eight-test suite.
