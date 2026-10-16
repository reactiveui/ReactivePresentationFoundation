# Dispatcher processing scope validation

This record covers the `Dispatcher.DisableProcessing()` managed processing
scope and `DispatcherProcessingDisabled` token added in commit `d0effdd0`.
The focused tests reference the built WindowsBase product assembly through
`FocusedTests.csproj`, which links the five cases from
`tests/RPF.WindowsBase.Tests/DispatcherProcessingDisabledTests.cs`.

## Reproduction

From the repository root, activate the pinned SDK and run the isolated tests:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet run --project validation/DispatcherProcessing/FocusedTests/FocusedTests.csproj -c Release -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory /workspace/ReactivePresentationFoundation/artifacts/dispatcher-processing-v2/focused-final
```

Evaluate the report against the checked-in changed-source manifest:

```sh
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root /workspace/ReactivePresentationFoundation \
  --report /workspace/ReactivePresentationFoundation/artifacts/dispatcher-processing-v2/focused-final/coverage.cobertura.xml \
  --receipt validation/DispatcherProcessing/records/coverage-receipt.json \
  --manifest validation/DispatcherProcessing/records/coverage-manifest.json
```

Build the WindowsBase façade in strict Release mode:

```sh
dotnet build src/RPF.WindowsBase.Facade/RPF.WindowsBase.Facade.csproj \
  -c Release -f net10.0 -warnaserror
```

The retained run passed all five focused tests with none skipped. The coverage
gate passed at 32/32 executable lines and 22/22 branches (100% each), above its
98% minimum. The manifest selects both new implementation files in full and
the relevant changed guard lines in `Dispatcher.cs` and `Dispatcher.Frames.cs`.
The façade build passed with zero warnings and errors. Actor hashes and detailed
receipts are retained in `records/`; run logs, the Cobertura report, and HTML
test report are under `artifacts/dispatcher-processing-v2/`.

The metadata comparison records the public type shape against .NET 10.0.13 and
default-token behavior against .NET 10.0.12. The official runtime's active
dispatcher path requires `user32.dll`, unavailable in the Linux environment.
These checks cover public metadata, portable default-value behavior, and the
managed RPF queue. They do not establish native WPF message-loop or COM-pumping
behavior.
