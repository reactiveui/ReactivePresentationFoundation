# ValueSerializer context authority

The context-bearing `ValueSerializer.GetSerializerFor` overloads consult `IValueSerializerContext` before ordinary fallback validation. A user context may supply a serializer even when the requested `Type` or `PropertyDescriptor` is null. Its exact returned instance is used.

```csharp
ValueSerializer selected = ValueSerializer.GetSerializerFor(
    type: null, context: applicationContext);
```

Each lookup invokes only the corresponding context overload once. If the context or its result is null, the ordinary one-argument lookup runs and rejects a null identity with `ArgumentNullException`, using `type` or `descriptor` as its parameter name. An exception thrown by the context propagates as the original exception before fallback validation. A callback can perform a bounded independent lookup; its outer selection remains authoritative.

Ordinary lookups without a context retain their null validation. Public declarations, nullable annotations, fields, metadata selection, serializer activation, caching and converter adaptation are unchanged by this section. Converter eligibility and null-input conversion are separate pending work.

These rules were established through public System.Xaml calls in the pinned official managed runtime and unchanged genuine-reference/actual-SDK consumers on RPF. The validation is managed Linux evidence; it does not certify native Windows behavior or a complete XAML reader/provider implementation. See [validation receipts](../validation/value-serializer-context/README.md).
