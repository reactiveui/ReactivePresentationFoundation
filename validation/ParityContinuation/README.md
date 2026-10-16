# Public WPF compatibility checks

These C# fixtures compile against Microsoft WPF reference declarations and run unchanged on RPF through its compatibility host. Microsoft implementation assemblies are never executed, and their method bodies are never read.

## Build the reference caller

From the repository root, using the pinned SDK:

```sh
dotnet build validation/ParityContinuation/ReferenceFixture/ParityContinuation.ReferenceFixture.csproj -c Release -m:1 -warnaserror
```

The caller pins Microsoft.WindowsDesktop.App.Ref 10.0.12. The first successful Release build produced SHA-256 `bba0943b7c83886c4ac789a643535789521a76357b2f1e8024dc34a3adbc0db6` with zero warnings or errors. Preserve this binary when comparing RPF builds.

| Entry method on `ParityContinuation.Calls` | Behavior checked | Required owner |
| --- | --- | --- |
| `ConstructorAndDispatch` | Three context constructors, synchronous owner callback, asynchronous priority ordering, copied priority and callback state | `WindowsBase` |
| `DataContextPayload` | Inherited context, local override, clear restoring inheritance, exact old/new/property/sender payload and event removal | `PresentationFramework` |
| `NameResolverExchange` | User implementation of every canonical name-resolver member, overload and event through the genuine interface | `System.Xaml` |

Each method returns 31 only when all its checks pass. These checks establish selected public contract compatibility; they do not establish complete WPF parity or native Windows behavior.

## Recorded results, 16 October 2026

The original frozen caller was run against the final integrated Release .NET 10 RPF products. `DataContextPayload` and `NameResolverExchange` passed with marker 31, the expected private framework actor and an unchanged caller hash. All selected metadata signatures matched the Microsoft references.

The original `ConstructorAndDispatch` remains **blocked** by a `TypeLoadException` for the deferred `System.Windows.Threading.DispatcherFrame` API. Its original binary and failure receipt are retained. This is an observed compatibility limitation.

A separate supplemental genuine-reference library checks the same constructors, owner `Send`, callback state, priority order and copied priority using an `InvokeAsync` sentinel at `ApplicationIdle` followed by the canonical owner-thread operation `Wait()`. This avoids a dependency on frames and passed with marker 31. It establishes the narrower dispatcher-context behavior; it does not resolve or replace the original frame blocker.

Build that caller with:

```sh
dotnet build validation/ParityContinuation/SupplementalFixture/ParityContinuation.SupplementalFixture.csproj -c Release -m:1 -warnaserror
```

Its frozen Release hash is `2b8a8199eb04041e772aaa973f806b76c7c2ebc37c68bb1df09c0d0035d15450`. Run `ParityContinuation.SupplementalCalls.DispatchWithoutFrame` from `ParityContinuation.SupplementalFixture.dll`, requiring the `WindowsBase` owner.

Local receipts are stored under `artifacts/parity-continuation-2026-10-16/compatibility`: three original observations, the supplemental observation, selected metadata comparison, runtime assembly hash manifests and successful hash verification receipts. The original runtime DLL manifest remained unchanged across its three executions; the separate supplemental manifest includes the added supplemental caller and also remained unchanged. These generated artifacts are local validation outputs.

## Run on RPF

The portable host shares the existing [compatibility runner source](../DecoratorRecovery/PortableHost/Program.cs). Build it after the product build has completed, so concurrent builds do not write the same product outputs:

```sh
dotnet build validation/ParityContinuation/PortableHost/PortableHost.csproj -c Release -m:1 -p:BuildProjectReferences=false -warnaserror
```

Stage the host output, the unchanged reference caller, the seven coherent RPF product assemblies and their dependencies together. Follow the [existing runtime snapshot procedure](../DecoratorRecovery/README.md). Run each entry in a fresh process and use a new evidence directory. For example, with absolute `runtime` and `output` paths:

```sh
timeout --signal=TERM --kill-after=2s 20s dotnet "$runtime/PortableHost.dll" \
  "$runtime/ParityContinuation.ReferenceFixture.dll" ParityContinuation.Calls \
  NameResolverExchange "$output" System.Xaml
```

The host records the caller hash before and after execution, real assembly identities and paths, selected-owner loading, exceptions and the success marker in `observation.json`.

## Compare selected public metadata

The metadata tool uses `MetadataLoadContext` and exits successfully when the selected reference and RPF signatures match. It checks constructor and callback signatures for the dispatcher context, the data-context event delegate, and all declared name-resolver methods including event/property accessors. Supply absolute paths to the Microsoft desktop reference directory, matching core reference directory and coherent RPF runtime snapshot:

```sh
dotnet run --project validation/ParityContinuation/Metadata/Metadata.csproj -c Release -- \
  "$desktop_refs" "$core_refs" "$runtime"
```

The tool targets .NET 11 to match the pinned SDK's metadata reader. Its output intentionally reports selected signatures rather than claiming an exhaustive metadata or behavioral comparison.
