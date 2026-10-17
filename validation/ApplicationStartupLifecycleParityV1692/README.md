# Application Startup lifecycle focused fixture

Accepted against the frozen V1701 candidate on actual .NET 10.0.13: 99 cases passed (79 retained host regressions and 20 Startup cases), zero skips. The selected whole-method scope covered 45/45 executable lines and 28/28 branches (100%; required gate 98%). The final strict framework build completed with zero warnings/errors in 44.74 seconds; the earlier 37.31-second attempt failed on three analyzers and remains in the history. Startup metadata matched raw and semantic representations and rejected 145 scalar-leaf mutations. Both official-reference callers exited 0 without timeout, with empty arguments and with `alpha "two words" --flag`. See the [acceptance dossier](../../docs/validation/application-startup-2026-10-17/README.md) for source and physical identity evidence.

The [consumer guide](../../docs/application-startup-lifecycle.md) describes the public behavior and timing limits. This fixture targets Startup accessor/raiser ownership, multicast/null/override behavior, real lazy cached arguments, Startup-before-default ordering, handler shutdown, exception routing and once-only queued dispatch. Retained host regressions cover admission, synchronization contexts, window selection, cleanup and browser/dialog behavior. Managed presentation and browser interfaces do not prove native operating-system execution or whole-Application parity.

## Retained source and guidance

`Guidance/Application.cs.txt` retains canonical WPF guidance with `Guidance/LICENSE.TXT`; `Guidance/StartupEventArgs.product.cs.txt` retains the related product argument implementation. The private preparation history and original proposal from `/workspace/scratch/application-startup-integration-v1692/PROPOSAL.txt`, `ORIGINAL-PROPOSAL-v1672.txt` and `ReviewV1697.json` are retained in the acceptance capsule. Those preparation notes are not verification receipts or consumer documentation.

`FocusedTests` uses actual production dispatcher operations and retained regression sources in `TestSourceRoot`. `OriginalSourcesV1692` preserves the earlier Startup and managed-admission source snapshots; other original snapshots retain prior regression provenance. Reflection used to isolate Application.Current or observe internal resource activation does not create a public consumer API. Tests that manipulate internal `PerformDefaultAction` exercise an implementation boundary, not a public cancellation property.

The RPF constructor reserves startup at Inactive, then host activation promotes the same operation to Send while retaining its constructor sequence. This differs from canonical constructor Send scheduling. Ordinary external start does not pump; explicit hook priority changes and pumping can execute startup inside construction or start, and external abort/completion receives no replay. The fixture preserves these boundaries rather than asserting startup can never run early.

## Replay instructions

Use the actual .NET 10.0.13 runtime and a separately built strict candidate closure. Supply an absolute `CandidateDir` containing PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp assemblies. ClosureGuard checks physical loading and rejects fallback closure loading. Run from the repository root; substitute the actual candidate and genuine WindowsDesktop reference directories below.

```sh
dotnet build validation/ApplicationStartupLifecycleParityV1692/FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir=/absolute/candidate
dotnet validation/ApplicationStartupLifecycleParityV1692/FocusedTests/bin/Release/net10.0/FocusedTests.dll --help
```

Use that runner's supported discovery, execution and coverage options to retain case discovery, results, skips and coverage artifacts. `TestSourceRoot` defaults to the retained snapshot and can be overridden deliberately. Record the effective source paths and hashes if overridden. `changed-lines.json` selects the whole constructor including field initializers, both Startup accessors, OnStartup, StartupCallback, StartHost and PrepareMainWindow. The coverage target is 100% lines/branches with a mandatory 98% gate and no denominator exclusions; unchanged host methods remain covered by regression execution rather than being added to this incremental denominator.

Compile the genuine caller against official references, then run it against the physical candidate closure:

```sh
dotnet build validation/ApplicationStartupLifecycleParityV1692/GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory=/absolute/windowsdesktop/10.0.13/ref/net10.0
dotnet build validation/ApplicationStartupLifecycleParityV1692/CallerHost/CallerHost.csproj -c Release -p:CandidateDir=/absolute/candidate
dotnet validation/ApplicationStartupLifecycleParityV1692/CallerHost/bin/Release/net10.0/CallerHost.dll
dotnet validation/ApplicationStartupLifecycleParityV1692/CallerHost/bin/Release/net10.0/CallerHost.dll alpha "two words" --flag
```

The genuine caller covers public accessors and protected virtual dispatch. Real empty/nonempty argument behavior also requires lifecycle tests running in corresponding processes; caller success alone does not establish argument coverage.

Build `Metadata/Metadata.csproj` and use its linked FullMetadata tool's extraction/comparison/mutation commands. Compare the official reference and candidate selected Startup event, add/remove accessors and OnStartup, preserving delegate identity, signatures, every emitted attribute and nullable encoding. Enclosing Application type attributes are included without normalization. The projector requires System.Windows.Application and exactly one Startup event plus one each of add_Startup, remove_Startup and OnStartup; equally incomplete extracts cannot pass. Preserve full raw extracts, projected outputs, mutation rejection receipts, binary/source hashes and actual command logs when reproducing these acceptance results.
