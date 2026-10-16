# Dispatcher thread lookup validation

This record covers the non-creating `Dispatcher.FromThread(Thread)` lookup and
`CurrentDispatcher` publication added in commit `3f21ef17`. The focused TUnit
project references the frozen `artifacts/dispatcher-lookup/actor/RPF.WindowsBase.dll`
and its matching portable PDB rather than compiling product source into tests.

## Reproduction

From the repository root, activate the pinned SDK and build/copy the actor:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f net10.0 -p:BuildProjectReferences=false --no-restore -v:minimal
mkdir -p artifacts/dispatcher-lookup/actor
cp src/RPF.WindowsBase/bin/Release/net10.0/RPF.WindowsBase.dll src/RPF.WindowsBase/bin/Release/net10.0/RPF.WindowsBase.pdb artifacts/dispatcher-lookup/actor/
dotnet run --project validation/DispatcherLookup/DispatcherLookup.csproj -c Release -p:BuildProjectReferences=false -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/validation/DispatcherLookup/records/coverage
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root /workspace/ReactivePresentationFoundation --report validation/DispatcherLookup/records/coverage/coverage.cobertura.xml --receipt validation/DispatcherLookup/records/coverage-receipt.json --manifest validation/DispatcherLookup/records/changed-lines.json
```

The retained run passed seven tests, with none skipped, covering null policy,
non-creation and independent constructors, concurrent publication and foreign
lookup, live-thread retention, shutdown, retained terminated threads, and
collection of unreachable thread/dispatcher pairs. An independent root rerun
also passed all seven. The changed-source gate passed at 9/9 executable lines
and 6/6 branches (100% each; 98% minimum), selecting the entire new lookup file
and all changed getter lines. This is scoped changed-source coverage, not
whole-assembly coverage. The product build passed with zero warnings or errors.

## Reference metadata and official runtime boundary

```sh
dotnet run --project validation/DispatcherLookup/Metadata/Metadata.csproj -c Release -p:BuildProjectReferences=false
dotnet build validation/DispatcherLookup/Genuine/Genuine.csproj -c Release -p:BuildProjectReferences=false -v:minimal
dotnet build validation/DispatcherLookup/Oracle/Oracle.csproj -c Release -p:BuildProjectReferences=false -v:minimal
dotnet validation/DispatcherLookup/Oracle/bin/Release/net10.0/Oracle.dll artifacts/reference-extension-oracle/WindowsBase.dll null
dotnet validation/DispatcherLookup/Oracle/bin/Release/net10.0/Oracle.dll artifacts/reference-extension-oracle/WindowsBase.dll current
dotnet validation/DispatcherLookup/Oracle/bin/Release/net10.0/Oracle.dll artifacts/reference-extension-oracle/WindowsBase.dll unstarted
```

The two public signatures match Microsoft.WindowsDesktop.App.Ref 10.0.13,
including oblivious nullable metadata (explicit context zero is normalized to
implicit oblivious context). The same `Shared/LookupCaller.cs` compiles against
RPF and the genuine reference, including a non-null local assignment under
warnings as errors. This establishes shared-source compilation compatibility.

Each official .NET 10.0.12 probe used a fresh process, public `FromThread`, and
no `CurrentDispatcher` call or private injection. All three were blocked in
`Dispatcher..cctor()` by missing `user32.dll`; none observed lookup behavior.
`ArgumentNullException(thread)` is therefore an explicitly unverified RPF policy
relative to the official runtime. No native WPF lookup, lifecycle, message-loop,
or COM-pumping parity is claimed.

## Unchanged genuine binary through the façade

A separate follow-up host loads the existing reference-compiled `Genuine.dll`
without recompilation or rewriting. It explicitly loads the RPF `WindowsBase.dll`
façade into a selected assembly-load context, resolving the genuine caller's
`System.Windows.Threading.Dispatcher` references to `RPF.WindowsBase`.

```sh
mkdir -p artifacts/dispatcher-lookup/binary-runtime
cp artifacts/dispatcher-lookup/actor/RPF.WindowsBase.dll artifacts/dispatcher-lookup/actor/RPF.WindowsBase.pdb artifacts/dispatcher-lookup/binary-runtime/
cp src/RPF.WindowsBase.Facade/bin/Release/net10.0/WindowsBase.dll artifacts/dispatcher-lookup/binary-runtime/
sha256sum validation/DispatcherLookup/Genuine/bin/Release/net10.0-windows/Genuine.dll validation/DispatcherLookup/LookupTests.cs validation/DispatcherLookup/Shared/LookupCaller.cs validation/DispatcherLookup/records/coverage-receipt.json validation/DispatcherLookup/records/coverage/coverage.cobertura.xml validation/DispatcherLookup/records/focused-tests.txt > validation/DispatcherLookup/records/binary-caller-inputs-before.sha256
dotnet build validation/DispatcherLookup/BinaryCaller/BinaryCaller.csproj -c Release -p:BuildProjectReferences=false -v:minimal
dotnet validation/DispatcherLookup/BinaryCaller/bin/Release/net10.0/BinaryCaller.dll artifacts/dispatcher-lookup/binary-runtime validation/DispatcherLookup/Genuine/bin/Release/net10.0-windows/Genuine.dll > validation/DispatcherLookup/records/binary-caller-receipt.json
sha256sum validation/DispatcherLookup/Genuine/bin/Release/net10.0-windows/Genuine.dll validation/DispatcherLookup/LookupTests.cs validation/DispatcherLookup/Shared/LookupCaller.cs validation/DispatcherLookup/records/coverage-receipt.json validation/DispatcherLookup/records/coverage/coverage.cobertura.xml validation/DispatcherLookup/records/focused-tests.txt > validation/DispatcherLookup/records/binary-caller-inputs-after.sha256
cmp validation/DispatcherLookup/records/binary-caller-inputs-before.sha256 validation/DispatcherLookup/records/binary-caller-inputs-after.sha256
sha256sum -c validation/DispatcherLookup/records/binary-caller-inputs-before.sha256
```

The host passed unstarted-thread lookup, repeated current-thread null lookup
before creation, identity after `CurrentDispatcher`, identity through the second
genuine caller method, live foreign-owner lookup, owner access, and exact owner
`Thread` identity. Genuine DLL SHA-256 before and after execution was
`4b5b9704de9b0a141f991bb24351b3d92942cd11671005be76d7125a6d105262`.
The input comparison also preserved the seven-test and coverage evidence. This
is genuine binary execution evidence, distinct from compiling shared caller
source against two references; it does not execute the official dispatcher.

## Retained evidence and managed policy

`records/invocations.txt` and `records/binary-caller-invocations.txt` retain the
original commands. Metadata, official probe failures, product/test build logs,
coverage manifest and receipt, actor/input hashes, and binary receipt are under
`records/`. Raw Cobertura, TUnit JSON, and HTML reports are local artifacts and
are not all committed; regenerating them requires the commands above and the
recorded reference/runtime inputs.

Only `CurrentDispatcher` publishes an association. Independent public dispatcher
constructors are RPF extensions. Weak thread keys plus weak dispatcher values
avoid registry retention of either object: retaining a terminated `Thread` alone
does not retain its dispatcher. Shutdown leaves a live association intact, and
a strongly held dispatcher remains discoverable after thread termination. These
are tested managed RPF behaviors within the official-runtime evidence boundary
above. See [the usage guide](../../docs/dispatcher-thread-lookup.md).
