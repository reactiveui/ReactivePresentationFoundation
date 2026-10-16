# Data synchronization contracts

`System.Windows.Data.CollectionSynchronizationCallback` and `System.Windows.Data.ValueUnavailableException` define two small public contracts used around data binding. The delegate lets a consumer provide an access operation for a collection; the exception represents an unavailable requested value.

## Collection synchronization callback

The delegate signature is:

```csharp
void CollectionSynchronizationCallback(
    IEnumerable collection,
    object context,
    Action accessMethod,
    bool writeAccess)
```

`collection` is the collection being accessed, `context` is consumer-supplied synchronization context, `accessMethod` is the operation that accesses the collection, and `writeAccess` says whether that operation modifies it. A consumer can implement the delegate to coordinate access according to its own synchronization policy. The declaration is only a callback contract: it does not itself acquire a lock or perform access. It makes no promise about cross-thread UI marshalling, rendering, or native platform behavior.

## Value unavailable exception

`ValueUnavailableException` derives from `SystemException`. It has three public constructors: a parameterless constructor, one taking a message, and one taking a message and inner exception. It also has a protected `(SerializationInfo, StreamingContext)` constructor for formatter-based derived exception types. The public declaration has no `[Serializable]` attribute, matching the .NET 10.0.13 reference contract.

The parameterless instance uses the base system exception default message, `System error.`. An explicit non-null message is preserved, including an empty string. A null message follows `SystemException` behavior and produces the exception type fallback text. The exception uses `HResult` `-2146233087` (`0x80131501`). The inner-exception constructor preserves its cause. The protected serialization constructor delegates to the base exception implementation, including inherited exception state.

## Validation scope

The [data synchronization contract parity record](../validation/DataSynchronizationContractsParity/README.md) documents the public metadata comparison and runtime observations. It covers the delegate signature and consumer invocation behavior, plus `ValueUnavailableException` construction, culture-sensitive message cases, derived-type behavior, serialization, and inherited exception state. It does not establish a collection locking implementation, UI-thread marshalling, rendering behavior, or native platform behavior.
