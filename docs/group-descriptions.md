# Group descriptions

`System.ComponentModel.GroupDescription` is the abstract WindowsBase foundation for describing group membership, explicit group names and group ordering. Derive it and implement `GroupNameFromItem(object item, int level, CultureInfo culture)`. The type is also forwarded through the WindowsBase facade. This section adds the grouping description primitive; a collection-view engine and `PropertyGroupDescription` remain separate work.

Existing WPF subclasses use the same base API:

```csharp
using System.ComponentModel;
using System.Globalization;

public class InitialGroupDescription : GroupDescription
{
    public override object GroupNameFromItem(object item, int level, CultureInfo culture)
        => item is string { Length: > 0 } text
            ? text[..1].ToUpper(culture)
            : string.Empty;
}
```

Call `GroupNameFromItem` to obtain a grouping key, or supply the description to an application-owned grouping implementation. Automatic collection-view grouping remains pending.

`NamesMatch` uses null-safe object equality. Null and identical references are handled directly. For distinct nonnull names, the left group name supplies equality; its original error propagates. Derived descriptions can override matching and the protected property-change event and notification method. Subscribers using `INotifyPropertyChanged` use those same virtual event accessors. Explicitly supplied null event arguments are forwarded unchanged.

`GroupNames` lazily creates one owned `ObservableCollection<object>`. Names mutations are accepted before the owner publishes `GroupNames`; later collection handlers then observe the accepted state. The serialization predicate checks contents without creating a collection.

`SortDescriptions` lazily creates the current `SortDescriptionCollection` and publishes its association. Every `CustomSort` write accepts the supplied comparer, including repeated and null writes. If sort criteria were initialized, the write detaches that collection and discards the current association without clearing the escaped collection's contents. It publishes `SortDescriptions` before `CustomSort`. A later getter creates a distinct empty current collection. Mutations of the detached old collection no longer notify the owner or affect current criteria or serialization.

An active sort mutation accepts its value before clearing a nonnull custom comparer and publishing `CustomSort`, then `SortDescriptions`. Indexed replacement follows the underlying corrected collection's Remove and Add notifications, so both owner notifications remain observable. Storage logic does not call comparer equality or comparison. Original callback errors propagate without rolling accepted state back; accepted reentrant state is not overwritten after callbacks return.

The first sort getter accepts its collection before notification. Nested reads see that same collection. If the callback resets the association, the outer getter returns the field's resulting null instead of restoring a stale collection. If the first notification throws, a retry uses the already accepted association without repeating its creation notification. These boundaries were observed through public APIs on the pinned official managed implementation and are covered by targeted source tests.

Instances have no dispatcher restriction. Independent physical-thread use and synchronized handoff are tested; concurrent unsynchronized mutation of one instance is not promised. Active escaped collections retain their owner through their subscriptions. Detaching old criteria removes that connection. Unrooted owner/collection/subscriber cycles can collect while their creating thread remains alive, with intentionally held graphs as positive controls.

The frozen allocation actor observed 48 bytes for a fieldless derived instance, or 200 bytes for constructing it and first reading either collection. Warm collection reads, serialization checks, identical preboxed-name matching, and notifications using cached event arguments allocate 0 bytes in the measured cases. Repeated or alternating `CustomSort` writes allocate 24 bytes per operation. The positive controls allocate 24 and 4,120 bytes. These are managed allocation observations for this environment, not timing or native WPF performance claims; user callback costs are separate.

The [validation record](validation/group-description-foundation/README.md) and [C# fixtures](../validation/GroupDescriptionFoundation/README.md) provide qualified before/after evidence and reproduction guidance. Official observations use the signed, pinned 10.0.13 managed asset under Linux with ReadyToRun disabled. They do not certify native WPF or Windows UI behavior. The historical three original callback probes that never entered their intended boundary, and the original cost target with a disproven stable-alias assumption, remain explicitly qualified rather than being treated as successful boundary proofs.
