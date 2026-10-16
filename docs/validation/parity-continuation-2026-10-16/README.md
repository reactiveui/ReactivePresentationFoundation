# WPF parity continuation — 16 October 2026

This continuation starts at `14069540` and advances three independent foundation
contracts in the [base-first work list](../../api-parity-worklist.md). It does not
refresh the historical API inventory or certify full WPF compatibility.

| Change | Application-visible behavior | Detailed guide |
| --- | --- | --- |
| Dispatcher synchronization context | Configured callback priority survives copying; foreign `Send` waits for owner execution and observes completion or shutdown | [Threading contract](../../dispatcher-synchronization-context.md) |
| FrameworkElement data context | WPF handlers receive `DependencyPropertyChangedEventArgs` containing the committed old/new values; inherited changes and callback failures retain dependent refresh | [Event contract and migration](../../framework-element-data-context.md) |
| XAML name resolver | Application-owned providers and markup consumers can exchange the canonical `IXamlNameResolver` service | [Service contract](../../xaml-name-resolver.md) |

The event correction changes the earlier RPF event ABI. Rebuild applications and
libraries compiled against its old `EventHandler` declaration. The new resolver
interface supplies a contract; RPF does not yet automatically produce the service
or settle forward-reference tokens in a runtime XAML reader/writer.

## Verification environment

Local Linux x64, pinned SDK `11.0.100-rc.2.26504.105`, managed tests targeting
`net10.0`. The exact SDK was installed because the prepared environment contained
an older release candidate. Repository SDK selection was preserved. Test builds
use the existing analyzers and warnings-as-errors configuration.

The [reference fixture](../../../validation/ParityContinuation/README.md) is
compiled against Microsoft WindowsDesktop public references, then executed with
RPF implementations. Reference metadata inspection and unchanged binary execution
are distinct from running the Microsoft WPF runtime. Native Windows/macOS
behavior, physical input and full SDK/package migration remain unverified here.

## Verification results

The following final-source Linux `net10.0` runs have completed with no failures
or skips. Test counts are scoped regression results, not compatibility percentages.

| Suite | Configuration | Passed |
| --- | --- | ---: |
| RPF.Core.Tests | Release | 34 |
| RPF.Rendering.Skia.Tests | Release | 4 |
| RPF.WindowsBase.Tests | Release | 650 |
| RPF.Wpf.Skia.Tests | Release | 175 |
| RPF.Presentation.Tests | Release | 1,881 |
| **Total** | **Release** | **2,744** |

The WindowsBase run includes seven synchronization-context cases and five
name-resolver cases. The Presentation run includes six new data-context cases.
Product and completed test builds retain analyzers and pass with zero
warnings/errors. Initial validation required restoring stale
project assets after installing the pinned SDK; new test analyzer findings were
fixed without disabling the checks.

An additional Debug Presentation run passed 1,879 of 1,881 cases. Both variants of
`NameLookupDoesNotRetainReceiverOrDetachedParent` failed their weak-reference
release assertions in Debug and passed unchanged in Release. These existing
tests call `GC.KeepAlive(retention.Owner)` before releasing the owner; the
configuration difference is consistent with Debug JIT temporary lifetimes.
The Debug failure reports are preserved under `reports/presentation/debug/`;
the tests were not weakened or filtered out of the successful Release run.

The original reference caller's `DataContextPayload` and `NameResolverExchange`
entries both return marker 31 through the real compatibility host. The original
`ConstructorAndDispatch` entry remains a recorded **failure**: its use of
`DispatcherFrame` cannot load because that type and `PushFrame` remain deferred.
Its binary was preserved rather than rewritten to erase the blocker.

A separate reference-compiled `DispatchWithoutFrame` entry passes constructor,
owner `Send`, post priority, copied priority and state checks using a supported
`InvokeAsync` operation wait to pump the queue. Its success establishes this
narrower context slice, not the original frame-dependent caller. The original
caller SHA-256 is `bba0943b7c83886c4ac789a643535789521a76357b2f1e8024dc34a3adbc0db6`;
the supplemental caller is
`2b8a8199eb04041e772aaa973f806b76c7c2ebc37c68bb1df09c0d0035d15450`.
Each entry ran in a fresh process against a coherent snapshot; successful entries
verified the required private implementation owner and unchanged caller hashes.

Selected public metadata matches Microsoft WindowsDesktop 10.0.12 references:
context constructors/Send/Post/CreateCopy, the data-context event delegate, and
all name-resolver methods/accessors, including parameter names and flags. This
comparison does not cover every custom attribute or nullable metadata carrier.

Raw logs, TRX reports, compatibility observations, selected-signature comparison,
and runtime hash manifests are retained locally under
`artifacts/parity-continuation-2026-10-16/`. The C# fixtures and reproduction
instructions are tracked under `validation/ParityContinuation/`.

For a suite in the table, build its project with the pinned SDK, then run the
resulting test DLL. For example:

```sh
dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj \
  -c Release -f net10.0 -p:TargetFramework=net10.0 -m:1
dotnet tests/RPF.WindowsBase.Tests/bin/Release/net10.0/RPF.WindowsBase.Tests.dll \
  --report-trx --results-directory /absolute/path/to/new/results
```

Use an absolute results path: this test runner resolves relative output paths
against its executable directory. On this prepared workspace, first source
`/workspace/setup/activate.sh` to select the installed .NET/Rust toolchains.

## Continuation priorities

1. Extend dispatcher handle waits, frames and synchronization-context installation
   with real owner-thread, cancellation and lifetime behavior.
2. Supply framework-owned XAML resolver/reader/writer services and integrate
   forward-reference settlement with actual initialization and name scopes.
3. Continue nonvisual binding modes and remaining template-parent/input contracts
   in prerequisite order. Preserve source identity and reentrant publication
   authority rather than expanding declaration counts alone.
4. Compare each delivered behavior on native Windows WPF and the portable backend,
   then validate macOS on an available native host.

## Workspace hygiene

The work uses C# product, test and validation code. Python is not used. Existing
native assets, package caches and historical evidence are retained. Builds use
bounded parallelism; task-owned transient outputs are cleaned after verification.
