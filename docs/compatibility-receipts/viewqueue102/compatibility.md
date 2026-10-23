# Collection-view cross-thread notification queue

This section extends the direct synchronization and owner source-access sections recorded in [collection synchronization compatibility](../../collection-synchronization-compatibility.md). Its canonical source is [dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). It supplies registered `CollectionView` notification queues and `ListCollectionView` shadow replay; the earlier document's descriptions of those mechanisms as pending are historical for this increment.

Each view captures its constructing thread's synchronization registry. Later live source access uses that captured registry's current policy, including when a notification or a derived source access originates on another thread. The public `BindingOperations.AccessCollection` API remains scoped to its calling thread. Registry lookups and weak cache associations are protected independently, while virtual collection hash-code calls and view callbacks run outside the registry lock.

Only default views and views owned by a `CollectionViewSource` are associated with later registration changes. Directly constructed views initialize `AllowsCrossThreadChanges` from the current registration and retain that flag until explicitly associated with a cache. The associations retain views and collection identities weakly. Replacement registration uses the latest policy before updating each cached view, including after a previous view callback reenters registration.

The canonical protected members now perform their corresponding work: `AllowsCrossThreadChanges`, `OnAllowsCrossThreadChangesChanged`, `OnCollectionChanged(object, NotifyCollectionChangedEventArgs)`, `ClearPendingChanges`, and `ProcessPendingChanges`. The source notification entry point preserves forwarding to a derived processor without an added argument guard. The protected drain does not add a dispatcher access guard; derived implementations are responsible for using it in a suitable source-access context. Obsolete logging aliases are outside this increment.

## Queue ordering and authority

A foreign notification without synchronization allowance throws the canonical `NotSupportedException`. With allowance, an owner notification is processed synchronously only when no older queued or active processing exists. Other notifications are posted at `DispatcherPriority.ContextIdle`. A reservation ticket exists before `BeginInvoke` runs, so owner pumping before the worker's post returns cannot overwrite a newer operation. A failed post releases only its own reservation and leaves the notifications available for another post or an explicit drain.

Replay swaps the pending list into a batch. A shared cursor lets nested drains claim each event once. A replay time slice uses the canonical numeric threshold of 50,000 `TimeSpan` ticks, after which surviving leftovers are prepended before events that arrived during replay. A generation revokes both pending and active batch authority when a reset or authoritative snapshot supersedes them. Reset notifications discard older work. Detach revokes pending and active work before unsubscribing from the source. Callback failures release processing ownership and reschedule unprocessed events; a notification already published to a failing subscriber is consumed once.

The queue lock protects queue state only. Dispatcher posting, abort hooks, synchronization callbacks, collection access, filtering, grouping and event publication run outside it. Source accesses can take the queue lock while holding the application source lock; the reverse source-lock acquisition does not occur while holding the queue lock.

## List shadows and editable writes

The list view captures a shadow under registered read access and applies valid positioned add/remove/replace/move notifications to that shadow before occurrence projection and publication. Ordinary positioned events do not enumerate the live source. Under cross-thread allowance, missing or unusable non-reset indices are ignored without taking a future live snapshot or discarding later queued events. This follows the canonical missing-index rejection path. An explicit reset or refresh captures a fresh snapshot and revokes any active replay tail that the snapshot already includes.

A snapshot request retains its identity across the entire application synchronization callback. If that callback runs the supplied action and then refreshes, changes allowance or detaches the view, an older returned proposal cannot overwrite the newer state. Source occurrence versions also reject outer proposals superseded by edit/add reconciliation or projection callbacks. Projection construction uses a detached entry sequence and bounded retries across reentrant source changes. The ordinary nonsynchronized edit-cancellation ordering is preserved.

View-initiated additions and removals acquire registered write access before draining pending notifications. Source indices are then resolved from the updated occurrence projection. Stable duplicate occurrence selection is retained while its occurrence survives; if pending work removed it, an equal visible occurrence may satisfy the removal, including repeated application callback actions. The add transaction uses the actual inserted occurrence, and cancellation removes that occurrence after pending changes have been processed. Currency and the existing defer, edit and grouping engines remain composed with the queue.

Disabling a list view uses its source snapshot hook to retire the shadow and invalidate superseded work. The base enumerable view retains its queued notifications when allowance changes, as its canonical hook does not install a replacement snapshot. It can therefore process a pending worker change after synchronization is disabled rather than permanently losing it.

## Pinned source evidence

All paths below are relative to `src/Microsoft.DotNet.Wpf/src/PresentationFramework/` at the pinned commit.

| Source | Inspected behavior |
| --- | --- |
| `MS/Internal/Data/ViewManager.cs`, 638–671 | Registration replaces synchronization information and updates only cached `ViewTable` records. |
| `System/Windows/Data/CollectionView.cs`, 76–81 | Direct construction initializes the synchronization flag. |
| `System/Windows/Data/CollectionView.cs`, 1158–1253 | Protected notification entry, missing allowance exception, flag hook, clear and drain behavior; no added null or access guards on the inspected entry points. |
| `System/Windows/Data/CollectionView.cs`, 1303–1325 | Protected allowance and internal flag update; base flag changes do not clear the notification log. |
| `System/Windows/Data/CollectionView.cs`, 1796–1943 | Batch swapping, reset coalescing, synchronous owner delivery, bounded replay and prepended leftovers. |
| `System/Windows/Data/ListCollectionView.cs`, 39–51 and 92–105 | Registered read snapshots for initial construction and refresh. |
| `System/Windows/Data/ListCollectionView.cs`, 1040–1135 | Removal drains inside write access, then checks the selected item/index and falls back to an equal visible item. |
| `System/Windows/Data/ListCollectionView.cs`, 1609–1692 | Synchronization changes initialize or retire shadows; unpositioned cross-thread events are rejected before live-source fallback. |
| `System/Windows/Data/ListCollectionView.cs`, 2352–2412 | `ShadowCollection` and `AdjustShadowCopy` are internal implementation members. |
| `MS/Internal/Data/DataBindEngine.cs`, 486–499 and 713 | ContextIdle marshalling and the numeric cross-thread threshold. |
| `Resources/Strings.resx`, `MultiThreadedCollectionChangeNotSupported` | Canonical foreign-notification failure text. |

## Validation scope

The `CollectionViewCrossThreadChangesTests` supplies 33 passing TUnit cases. They cover physical worker add/remove/replace/move bursts, owner ordering, duplicate selection and fallback, repeated writes, reset plus later changes, refresh/detach/disable during replay, edit-cancel and filter reentry, subscriber and post failures, late-returning dispatcher posts, shutdown, cached versus direct registration propagation, callback-spanning snapshot authority including synchronous positioned events after an access action, missing indices, captured owner registry access and protected entry-point guard behavior. The prior source-access worker case is updated to expect registered owner replay. No forced collection is used. Local Linux x64/.NET 10 execution passed all 54 focused cases and the 1,603-case Presentation regression cohort with zero failures/skips. Strict framework and test builds passed with zero warnings/errors. The focused cases are included in the aggregate; see the validation receipt.

This increment does not implement `BindingListCollectionView`, producer `CollectionRegistering`/`CollectionViewRegistering` events, the complete WPF `DataBindEngine` lifecycle or its shutdown-specific public access error. Shutdown posting uses the existing dispatcher and leaves notifications unpublished rather than throwing a post failure back into the synchronized producer. The existing base enumerable projection still rebuilds on notification rather than claiming WPF's complete indexed notification engine. Obsolete protected logging aliases, full WPF parity and Native AOT execution remain outside the acceptance claim. The queue and shadow use ordinary C# storage, synchronization and the existing dispatcher; no WindowsBase or runtime code generation changes are required.
