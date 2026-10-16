# Attached property storage services

`System.Xaml.AttachablePropertyServices` stores CLR values under an [attachable member identifier](attachable-member-identifier.md). Ordinary objects use weak storage keyed by object identity: overriding the object's equality or hash code does not merge its properties with another object's. Identifiers use their value equality.

```csharp
using System.Xaml;

var instance = new object();
var label = new AttachableMemberIdentifier(typeof(MyAnnotations), "Label");
AttachablePropertyServices.SetProperty(instance, label, "Selected");
if (AttachablePropertyServices.TryGetProperty<string>(instance, label, out var text))
{
    Console.WriteLine(text);
}
var count = AttachablePropertyServices.GetAttachedPropertyCount(instance);
var entries = new KeyValuePair<AttachableMemberIdentifier, object>[count];
AttachablePropertyServices.CopyPropertiesTo(instance, entries, 0);
AttachablePropertyServices.RemoveProperty(instance, label);

public static class MyAnnotations { }
```

A later set replaces the value under an equal identifier. Null values are stored and counted, but both retrieval overloads return false for them and clear the output to its default. Generic retrieval uses a runtime `is T` test, without conversion; a missing or incompatible value also returns false and `default(T)`.

An instance implementing `IAttachedPropertyStore` receives calls directly through its five members: `PropertyCount`, `CopyPropertiesTo`, `RemoveProperty`, `SetProperty`, and `TryGetProperty`. Its results and exceptions propagate; retrieval still applies the service's type test. There is no `IServiceProvider.GetService` lookup. An object implementing only `IServiceProvider` uses ordinary weak storage.

A null instance makes set/copy a no-op, count return zero, and remove/get return false, even with otherwise invalid identifiers, arrays, or indices. For a non-null instance, set rejects a null `name` before delegating to its store. Other operations preserve their path-dependent validation: an ordinary object without storage can ignore invalid arguments, while a populated dictionary or an object's own store determines validation and exception behavior. Callers should supply valid identifiers and destination arrays rather than depend on these edge cases.

Ordinary storage uses a `ConditionalWeakTable` with ephemeron lifetime: neither the storage nor a stored value referring back to its owner keeps that owner alive. Published dictionaries are immutable snapshots. Mutations copy a snapshot and publish it with compare-and-swap, retrying after a competing or reentrant update. Identifier hashing and equality can execute user code without a service mutation lock held. Reads and copies observe a snapshot; several service calls do not form a transaction. An object's own store remains responsible for its concurrency and lifetime behavior.

The public service is static, and the interface has five abstract methods including the property getter. Both retain canonical nullable-oblivious signatures; `TryGetProperty<T>` has no generic constraint. The [validation records](../validation/AttachablePropertyServices/README.md) cover deep public metadata, interface implementation maps, direct delegation, invalid arguments, type tests, reentry, concurrent writers, and garbage collection. This is a CLR storage contract; XAML parsing, serialization, and dependency-property integration are outside this slice.
