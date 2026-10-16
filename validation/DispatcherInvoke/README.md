# Dispatcher.Invoke validation

This record covers the canonical `Action` and `Func<TResult>` synchronous
`Dispatcher.Invoke` overloads added in commit `d804a381`. The eight focused tests
are in `InvokeTests.cs` and reference the built WindowsBase product assembly
through `DispatcherInvoke.csproj`.

From the repository root, build the product with warnings treated as errors and
run the focused suite with coverage:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f net10.0 -warnaserror
dotnet run --project validation/DispatcherInvoke/DispatcherInvoke.csproj -c Release -- \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory /workspace/ReactivePresentationFoundation/artifacts/dispatcher-invoke-v2/focused-final
```

Evaluate the report against the complete changed source file:

```sh
dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root /workspace/ReactivePresentationFoundation \
  --report /workspace/ReactivePresentationFoundation/artifacts/dispatcher-invoke-v2/focused-final/coverage.cobertura.xml \
  --receipt validation/DispatcherInvoke/records/coverage-receipt.json \
  --file src/RPF.WindowsBase/Dispatcher.Invoke.cs
```

The recorded run passed all eight focused tests and the strict Release build
with zero warnings and errors. The changed-source gate passed at 43/43
executable lines and 22/22 branches (100% each). The product assembly hash is
`f0d0e5ca95d84a278d54846d8456f6acae345ad6278aed79241fa93e1dd79815`; input
hashes and the coverage receipt are retained in `records/`.

`records/reference-signatures-10.0.13.txt` records the eight canonical Action
and Func signatures compared with official .NET 10.0.13 reference metadata.
The official runtime's active dispatcher path requires native Windows support,
which was unavailable in the Linux environment. This comparison verifies
metadata shape, not native dispatcher behavior. The tests exercise RPF's
managed dispatcher. Legacy `Delegate` `Invoke` overloads are outside this
validation slice.
