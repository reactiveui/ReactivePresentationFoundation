# Dispatcher processing scopes

`Dispatcher.DisableProcessing()` temporarily prevents the owning dispatcher
thread from entering managed queue-processing loops. Dispose the returned
`DispatcherProcessingDisabled` value to restore processing:

```csharp
var dispatcher = Dispatcher.CurrentDispatcher;

using (dispatcher.DisableProcessing())
{
    UpdateStateWithoutReentrantCallbacks();
}
```

Acquiring a scope and releasing an active scope require the dispatcher owner
thread. A foreign-thread attempt throws `InvalidOperationException` and leaves
the scope available for release on its owner. Repeated disposal of a token
already disposed on its owner is a no-op. A default-constructed token is inert
and can be disposed from any thread.

Nested scopes are counted independently, so disposing an outer scope does not
restore processing while an inner scope remains active. Copying a token shares
one release lease: disposing any copy restores that scope once, and disposing
other copies again is harmless. Token equality and hashing identify the same
dispatcher while the token is active; after disposal, the disposed copy has the
same empty identity as a default token.

Queue admission remains available while processing is disabled. `Pump`,
`Dispatcher.PushFrame`, and a nonzero wait on a pending operation throw
`InvalidOperationException` during the scope. A zero-timeout wait may inspect a
pending operation without pumping, and waits for already completed or aborted
operations are allowed. If a callback retains an active token, the dispatcher
guards the next queue-processing step and leaves later work pending until the
token is disposed.

## Validation and scope

The public `DispatcherProcessingDisabled` shape matches the official .NET 10.0.13
reference metadata. Its default-value behavior matches the official .NET 10.0.12
runtime, including default equality and no-op disposal. That runtime's active
dispatcher path could not be exercised in this Linux environment: initializing
the official dispatcher requires `user32.dll`. No native WPF message-pump or
COM-pumping behavior is claimed.

Five focused tests exercise token equality and copies, nested suppression,
queue retention, owner-thread access, callback-retained scopes, waits, frames,
and shutdown. They pass against the actual WindowsBase product DLL. The scoped
coverage receipt reports 32/32 executable lines and 22/22 branches (100% each)
across the two new source files and selected changed guards in the existing
dispatcher and frame files. The WindowsBase façade also builds in Release with
strict warnings and errors. Evidence and reproduction details are in
[the validation record](../validation/DispatcherProcessing/README.md).
