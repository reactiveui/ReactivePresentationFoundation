# Dispatcher thread lookup

`Dispatcher.FromThread(thread)` discovers an existing dispatcher without creating
one. Use `Dispatcher.CurrentDispatcher` on the owner thread when creation is
intended:

```csharp
var before = Dispatcher.FromThread(Thread.CurrentThread); // May be null.
var dispatcher = Dispatcher.CurrentDispatcher;
var same = Dispatcher.FromThread(Thread.CurrentThread); // Same instance.
```

Only `CurrentDispatcher` publishes the canonical association. RPF's independent
public `new Dispatcher()` and `new Dispatcher(TimeProvider)` constructors are
extensions; they neither publish nor replace that association. Lookup of an
unstarted thread, or a thread that has not requested `CurrentDispatcher`, returns
null. Foreign threads may look up the published instance, but lookup does not
transfer ownership or grant dispatcher access.

The registry uses weak thread keys and weak dispatcher values. The owner thread's
thread-static cache keeps its current dispatcher alive while the thread runs.
After termination, retaining the `Thread` alone does not retain its dispatcher;
lookup returns null once that dispatcher has been collected. A strongly held
dispatcher remains discoverable after its owner terminates. Shutdown does not
remove a live association, and lookup does not restart or replace a shut-down
dispatcher. An unreachable thread and dispatcher can both be collected.

Passing null throws `ArgumentNullException` with parameter name `thread`. This is
a tested RPF policy whose official runtime behavior remains explicitly unverified.

## Validation and scope

The public `FromThread` and `CurrentDispatcher` metadata matches the official
.NET 10.0.13 reference, including oblivious nullable annotations. The official
.NET 10.0.12 public null, current-thread, and unstarted-thread probes all stopped
in the dispatcher type initializer because `user32.dll` was unavailable. They
establish no official null or lifecycle behavior, or native WPF parity.

Seven focused tests and an independent root rerun passed against the frozen
product assembly. Changed-source coverage passed at 9/9 executable lines and
6/6 branches. Shared caller source compiled against both RPF and the official
reference; separately, a host executed the unchanged genuine reference-compiled
`Genuine.dll` through the WindowsBase façade and verified identity, non-creating
lookup, and ownership. That binary's SHA-256 remained unchanged before and after
execution. Evidence boundaries and reproduction commands are in
[the validation record](../validation/DispatcherLookup/README.md).
