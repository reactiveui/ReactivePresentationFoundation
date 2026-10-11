# Portable dispatcher lifetime scopes

`RPF.Threading.DispatcherLifetime.PreventShutdown(dispatcher)` protects a synchronous operation that needs a live portable dispatcher. While a scope is active, `InvokeShutdown()` throws `InvalidOperationException` before publishing shutdown notifications, changing shutdown flags or cancelling queued work. Queue processing continues.

Acquire and dispose the scope on the dispatcher's owner thread. Nested scopes protect shutdown independently. Disposal is idempotent. Rejected foreign-thread disposal leaves the scope available for its owner to release. A dispatcher that has started shutdown rejects new scopes.

Declare the namespace through the project:

```xml
<ItemGroup>
  <Using Include="RPF.Threading" />
</ItemGroup>
```

Keep the scope within the synchronous owner operation:

```csharp
using (DispatcherLifetime.PreventShutdown(dispatcher))
{
    PresentResponse();
}
```

An `await` can resume on a different thread, so release the scope before leaving the synchronous callback. RPF's portable browser frontend uses this scope while a script-dialog handler executes. Windows applications selecting the native Microsoft WPF backend retain that backend's dispatcher behavior.
