# Dispatcher hooks validation

This fixture validates the hook implementation in product commit `126ed5bd`.
The [usage guide](../../docs/dispatcher-hooks.md) explains the six real events,
threading, ordering, reentrancy, exception propagation, inactivity, and timers.
[policies.json](records/policies.json) records the explicit managed policies;
[evidence-index.json](records/evidence-index.json) separates current evidence
from superseded diagnostics.

## Current evidence, 2026-10-16

| Lane | Tests | Changed executable lines | Branches | Summary / receipt |
| --- | --- | --- | --- | --- |
| Agent actual NET10 | 23/23 | 136/137 (99.27%) | 88/88 (100%) | [summary](records/net10-summary.json), [coverage](records/coverage-receipt.json) |
| Root independent NET10 | 23/23 | 135/137 (98.54%) | 88/88 (100%) | [coverage](records/root-net10/coverage-receipt.json), [tests](records/root-net10/focused-tests.txt) |
| Agent actual NET8 | 23/23 | 144/145 (99.31%) | 90/90 (100%) | [summary](records/net8-summary.json), [coverage](records/net8-coverage-receipt.json) |
| Root independent NET8 | 23/23 | 143/145 (98.62%) | 89/90 (98.89%) | [coverage](records/root-net8/coverage-receipt.json), [tests](records/root-net8/focused-tests.txt) |

All four lanes independently meet 98% for lines and branches. Each receipt uses
one unfiltered report against [changed-lines.json](records/changed-lines.json),
which also declares non-executable changes. Reports are separate and unmerged;
they do not measure whole-product coverage. Compressed raw Cobertura reports
are retained beside the corresponding receipts.

Both actual product TFMs match exactly 35/35 selected public metadata entries
from `Microsoft.WindowsDesktop.App.Ref` 10.0.13. The comparison retains
`CompilerGeneratedAttribute` and compares effective property and parameter
nullability; explicit zero nullable context and implicit oblivious encoding
normalize to the same contract. See [NET10 metadata](records/metadata-actual.txt),
[NET8 metadata](records/net8-metadata-actual.txt), and
[reference inputs](records/canonical-reference-inputs.json).

The [binary caller receipt](records/binary-caller-receipt.json) proves that the
unchanged genuine-reference caller executes all six hooks through the actual
NET10 facade, with caller SHA256
`c3b7bdfa04438983dc3487f9d53e654a4813f3a845b8c6fac2403a3feccc42ac` before and
after. This proves the selected facade forwarding and hook calls. The actual
NET8 WindowsBase consumer and tests pass, including NET8 pooled priority rekeys
and cancellation contention. Its separate facade build failed with CS0433 for
`ModifierKeys` duplicated between genuine PresentationCore and RPF.WindowsBase;
no NET8 facade binary proof is claimed.

Root strict NET10 builds completed with zero warnings and zero errors:
WindowsBase in 13.82 seconds and the facade in 5.35 seconds. These build results
are distinct from runtime evidence.

The [official runtime probe](records/official-oracle.txt) is blocked at public
`CurrentDispatcher` initialization by missing `user32.dll`, before hook behavior
can be observed. Public 10.0.13 reference metadata/XML establish the surface.
Managed event policy is documented explicitly, without a native message-loop,
COM-pumping, or observed official-runtime behavioral parity claim.

## Actors and integrity

The current NET10 actor is
`artifacts/dispatcher-hooks/actor-current-source-net10`, with WindowsBase SHA256
`2e537dfc147cb726a71ef08f2b0ad0d07284b8c5b334fd81021d66025a8b2c34`.
Its facade SHA256 is
`a8db641d5ee15a6e24675d0422e6127f18f4be35fdebcd455af773ed539a76a9`.
The current NET8 actor is `artifacts/dispatcher-hooks/actor-final-net8`, with
WindowsBase SHA256
`98c2e19a4369fdab80bed55712af81ddce5d038995b00fcedea62e22b81e1419`.

`ProductReferences.props` gives focused consumers explicit DLL references to a
frozen actor; they do not rebuild product projects. `SourceSdk` checks source
consumption, `Metadata` checks the selected contract, `Genuine` compiles the
reference caller, and `BinaryCaller` loads that unchanged caller against the
NET10 actor. `FocusedTests` covers lifecycle events, races, subscription
snapshots, exceptions, reentrancy, idle, timer operations, and cancellation.

`Evidence execute` writes an independent prelaunch receipt of actor and copied
fixture DLL/PDB/dependency files. It supplies the expected product path, hash,
and receipt to the tests. Tests explicitly check the loaded assembly identity
and path against that receipt. A collector run permits temporary instrumentation
bytes and records the loaded hash; the launcher then requires restoration of
all pinned execution files. This is verified by the NET10 and NET8
`*-execution-before.json` / `*-execution-after.json` pairs and the independent
root `execution-before.json` / `execution-after.json` pairs. Full source, actor,
caller, and dependency manifests are also retained as `final-net10-inputs-*`,
`final-net8-inputs-*`, and `compiled-callers-*`; these before/after pairs are
identical. A temporary collector hash is not the frozen product identity.

## Reproduction

Use the configured SDK environment and retain immutable actors and original
receipts. [invocations.txt](records/invocations.txt) records the executed
commands, including explicit actor references. Write fresh outputs to a new
run directory. For example, from the repository root, after activating
`/workspace/setup/activate.sh`:

```sh
export DOTNET_PROCESSOR_COUNT=2
export hooks_actor="$PWD/artifacts/dispatcher-hooks/actor-current-source-net10"
export hooks_run="$PWD/artifacts/dispatcher-hooks/reproduction-net10"
mkdir -p "$hooks_run"
dotnet build validation/DispatcherHooks/FocusedTests/FocusedTests.csproj -c Release -p:HooksTargetFramework=net10.0 -p:HooksActorPath="$hooks_actor"
dotnet build validation/DispatcherHooks/SourceSdk/SourceSdk.csproj -c Release -p:HooksTargetFramework=net10.0 -p:HooksActorPath="$hooks_actor"
dotnet validation/DispatcherHooks/Metadata/bin/Release/net11.0/Metadata.dll "$hooks_actor"
dotnet validation/DispatcherHooks/Evidence/bin/Release/net10.0/Evidence.dll execute "$PWD" "$hooks_run/execution" "$hooks_actor" validation/DispatcherHooks/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$hooks_run" --show-stdout All --show-test-results all
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$PWD" --report "$hooks_run/coverage.cobertura.xml" --receipt "$hooks_run/coverage-receipt.json" --manifest validation/DispatcherHooks/records/changed-lines.json
```

Build the validation tools first if their DLLs are absent, using the commands
in the invocation record. For NET8, use the frozen `actor-final-net8`, set
`HooksTargetFramework=net8.0`, execute `FocusedTests/bin/Release/net8.0/FocusedTests.dll`,
and use a separate output directory. The evidence launcher itself runs on
NET10 while the NET8 fixture executes under its own runtime configuration.
Check execution restoration and full before/after input hashes as well as test
and coverage exit status. Preserve the checked-in changed-line manifest:
`Evidence manifest` derives ranges from a working-tree diff against HEAD, so
regenerating it after the product commit would describe a different scope.

For the NET10 facade proof, execute the already compiled `BinaryCaller.dll`
with the frozen actor directory and unchanged `Genuine.dll`, as recorded in
`invocations.txt`. Keep the genuine caller and all DLL/PDB/dependency inputs
hashed before and after; recompiling a caller against product assemblies would
establish a different claim.

## Historical evidence, 2026-10-16

The initial actor `ef543db4…` in `attempt1/` and `net10/` predates explicit public
accessor metadata repair; it includes compiler-generated attribute differences
and initial hashguard/coverage failures. `hashprobe*` and launcher probes are
collector diagnostics, not final suite results. The passing actor `5c86c47a…`
in `net10-before-net8-compat/` predates NET8 conditional style and validation
compatibility cleanup. These records remain dated historical evidence and are
superseded by the current actors above. Restore diagnostics do not substitute
for final build or runtime receipts.
