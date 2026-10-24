# CollectionViewSource provider integration

This section connects CollectionViewSource to the existing WindowsBase
DataSourceProvider lifecycle and adds PresentationFramework DataChangedEventManager.
The provider event uses the new WeakEventManager foundation and typed listener
lists, preserving handler targets weakly.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
PresentationFramework System/Windows/Data/CollectionViewSource.cs and
DataChangedEventManager.cs, and .NET WindowsDesktop 10.0.13 reference metadata.

Provider identity changes detach the preceding weak subscription, attach the new
subscription before InitialLoad, and resolve views from provider.Data. Lazy View
initialization also resolves the provider's current Data. Existing revision
checks preserve RPF's latest-source publication behaviour during synchronous
reentry. Static default-view admission retains its existing collection contract.

The manager preserves WPF's asymmetric null guards: AddListener checks source
then listener; RemoveListener checks listener; handler methods check handler.
Adding a handler to a null source can therefore fail in StartListening with
NullReferenceException rather than rejecting the source argument up front.

This cohort does not add ObjectDataProvider or XmlDataProvider, complete optional
weak-table switches, or establish full WPF/runtime/native AOT parity.

DataChangedEventManager retains one narrowly scoped RCS1225 suppression: its
canonical public class is nonsealed despite having a private constructor.
Branching and ordinary style diagnostics were corrected without suppression.

The nine selected declared API metadata lines match after declaration-order
normalization. The snapshot inspector also emits a private CurrentManager
property from the implementation, which reference assemblies omit; this private
property is excluded from the public/protected comparison.

The typed provider smoke test passed under JIT and linux-x64 Native AOT. It
covers synchronous initial query, data publication, view replacement and
subscription detachment. Native publishing reported IL2104 trim warnings from
WindowsBase and PresentationFramework; this evidence does not establish general
trimming or Native AOT compatibility. Required reactive-memory, multi-agent and
TUnit MCP services were unavailable, so validation uses direct local TUnit.

Local commands used:

```sh
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -f net10.0 --no-restore -p:BuildProjectReferences=false
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore -p:BuildProjectReferences=false
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/(CollectionViewSourceProviderTests|DataChangedEventManagerTests)/*' --progress off --no-ansi
```

Validation: strict Debug net10.0 framework and test builds passed with zero
warnings/errors. All 18 new cases passed. The accumulated cohort passed 1,802
core cases and 19 isolated implicit-style cases, 1,821 distinct cases including
the new cases. The separate style process avoids the documented existing
DecoratorRecovery throwing-fixture interaction; this is not a full-solution run.
