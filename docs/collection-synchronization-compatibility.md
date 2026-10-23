# Collection synchronization: explicit access section

Canonical source is [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). This section adds real `BindingOperations.EnableCollectionSynchronization` overloads, `DisableCollectionSynchronization` and `AccessCollection`. Collection views are not yet integrated with the registry, and enabling synchronization does not yet allow background collection notifications to update a view.

## Implemented direct access

Registrations belong to the calling **thread**. In the canonical source, `ViewManager.Current` retrieves `DataBindEngine.CurrentDataBindEngine.ViewManager`; the current engine is a `[ThreadStatic]` field. A second UI thread must register independently. A worker calling `AccessCollection` does not inherit another thread's registration. Thread-pool continuations must not be assumed to preserve a registration.

The monitor overload retains the supplied lock object strongly, acquires the actual monitor, supports monitor reentrancy and releases it when the action throws. Applications coordinating a producer must acquire that same monitor around their writes. The callback overload retains the callback method but stores its context and instance target weakly. An expired context is supplied as null. A missing instance target throws the canonical `InvalidOperationException` message. Static callbacks remain valid through a retained sentinel. Invocation uses `MethodInfo.Invoke`, preserving canonical `TargetInvocationException` wrapping and the callback's control over whether and how often the action executes. Registration replacement and disabling affect subsequent direct accesses on the calling thread.

Collection keys preserve reference identity even when collection equality and hash codes collide. They are weak references with a cached virtual collection hash, matching canonical `WeakRefKey` lookup rather than changing it to value equality or runtime identity hashing. Dead collection keys are scavenged on later registrations. A lock object that itself retains the collection can keep it alive, as in the canonical strong-lock storage; the callback path retains neither the supplied context nor callback owner strongly. There is no separate retained delegate or generated expression.

The public reference parameters have oblivious nullable metadata. Enabling checks `collection` then `synchronizationCallback`, or `collection` then `lockObject`; a null callback context is allowed. Disabling checks `collection`. `AccessCollection` adds no argument guards: an unregistered null collection still runs its action, an unregistered null action naturally throws `NullReferenceException`, and a registered callback may handle a null action itself. Direct action exceptions propagate unchanged; exceptions occurring inside the invoked callback retain reflection wrapping. A multicast callback is represented by its `Method` and `Target`, as in WPF, rather than invoking its complete delegate invocation list.

## Pinned evidence

- `System/Windows/Data/BindingOperations.cs`, synchronization public section: guards, parameter names, forwarding and absence of access argument guards.
- `MS/Internal/Data/ViewManager.cs`, `WeakRefKey`: weak collection references, cached `target.GetHashCode()`, reference identity equality and supported null lookup key.
- `MS/Internal/Data/ViewManager.cs`, `SynchronizationInfo`: strong monitor, weak callback context and target, static sentinel, `MethodInfo.Invoke`, expired-target error and monitor/direct action paths.
- `MS/Internal/Data/ViewManager.cs`, `RegisterCollectionSynchronizationCallback`, `GetSynchronizationInfo`, `AccessCollection`, `Current`: replacement, view propagation and current engine lookup.
- `MS/Internal/Data/DataBindEngine.cs`, `CurrentDataBindEngine` and `_currentEngine`: one engine per thread via `[ThreadStatic]`.
- `Resources/Strings.resx`, `CollectionView_MissingSynchronizationCallback`: exact error message.

The missing-callback resource contains the literal characters `\n`, not a line break. `PresentationFramework.csproj` embeds this `.resx`, and `Common/src/System/SR.cs` calls `ResourceManager.GetString` and `string.Format` without escape conversion. The staged error and assertion retain that spelling.

Full path prefix in the WPF tree is `src/Microsoft.DotNet.Wpf/src/PresentationFramework/`. The pinned commit is authoritative; the listed source paths identify the inspected implementation and resource declarations.

## View integration and lifecycle still required

The existing `CollectionView.BuildProjection` enumerates `_sourceCollection` without this registry; construction and `RefreshOverride` call that path. `CollectionView.OnSourceCollectionChanged` currently calls `VerifyAccess` and processes notifications immediately. Its background-thread behavior remains unchanged by this direct access section.

`ListCollectionView` also accesses the source through `_projection.Reset(list)` in construction, `_projection.Apply(args, _sourceList)` in source notification processing, `_projection.Reset(_sourceList)` in refresh, `_sourceList.IsFixedSize` in edit capability getters, `_sourceList.Add`/`IndexOf` and projection rebuilding in `AddNewItemCore`, enumeration/type inference in `ResolveItemType`, and `_sourceList.RemoveAt`/projection rebuilding in `RemoveSourceOccurrence`. `CollectionViewProjection.Reset` and `Apply` must be included in any complete access audit. Locking only the base projection enumeration would leave those reads and writes unprotected.

A followup must coherently register views with their owner-thread registry, propagate synchronization changes to existing and newly created views, synchronize every complete source operation with the correct read/write flag, and preserve projection/currency/event reentrancy boundaries. Cross-thread change acceptance also requires the canonical owner-dispatcher pending-change queue, consistent shadow snapshots, correct ordering with write-held notifications, throttling and lifecycle cleanup. Wrapping arbitrary fragments or public event publication in a new lock is not an adequate substitute and can introduce deadlocks.

`CollectionRegistering` and `CollectionViewRegistering` producer events are not supplied by this section. Canonical registration calls `EnsureCollectionRecord`, raises the first-seen collection event and updates existing views; the current repository only contains the passive event-argument carriers. Future event integration must share first-seen records with this registry rather than introducing independent registration tables.

Canonical `DataBindEngine` shutdown nulls its `ViewManager`; `AccessCollection` then reports `AccessCollectionAfterShutDown`. This repository has no corresponding integrated binding-engine lifetime. This section does not claim that shutdown behavior, automatic cleanup scheduling, view synchronization, full WPF parity or native AOT acceptance. Its code uses ordinary C# monitors, weak references and existing delegate method metadata; no runtime code generation is introduced. Native AOT execution remains a separate validation requirement.

## Validation status

The staged `CollectionSynchronizationTests` uses TUnit assertions and covers metadata, exact null guards, direct null behavior, monitor ownership/reentrancy/contention/release, callback reference identity and read/write flags, callback control over action invocation, static and multicast callbacks, exception wrapping, replacement/disabling, identity-key collisions and thread isolation. Deterministic private-storage checks verify strong monitor storage and weak context/target wrappers and simulate expired weak targets by clearing the wrappers; they do not force GC or claim to be an end-to-end GC lifetime measurement.

Local Linux x64 validation targeting .NET 10 passed all 17 focused synchronization cases and a 1,549-case Presentation regression cohort with no failures or skips. The focused cases are included in that aggregate, rather than an additional unique coverage total. PresentationFramework and the test project built with strict repository analyzers enabled and zero warnings/errors. [Build and test receipts](compatibility-receipts/sync98/README.md) record the results and scope. Full view synchronization and Native AOT execution remain pending.
