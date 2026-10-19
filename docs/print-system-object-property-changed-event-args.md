# Print-system property-change event data

> **Status:** `System.Printing.PrintSystemObjectPropertyChangedEventArgs` is a bounded accepted passive event-data contract in physical `System.Printing`. It carries a property name and exposes the canonical `IDisposable` surface. RPF does not currently provide an event producer, printer-object notification pipeline, spooler integration, or native printing behavior for this type.

Create the payload directly when consumer-owned code needs the WPF-compatible carrier:

```csharp
using System.Printing;

var property = new string(['J', 'o', 'b', 'N', 'a', 'm', 'e']);
using var change = new PrintSystemObjectPropertyChangedEventArgs(property);

Console.WriteLine(change.PropertyName);
```

The public constructor stores the exact `string` reference supplied as `eventName`. The getter-only, nonvirtual `PropertyName` property returns that reference. The nullable-oblivious signature also accepts `null` at runtime. The base implementation performs no null check, copy, normalization, comparison, lookup, or property access.

The class is public and unsealed, derives from `EventArgs`, and implements `IDisposable`. It declares no event. Constructing the object therefore records data only; it neither observes a `PrintSystemObject` nor reports a change by itself.

## Disposal contract

The disposable shape is observable even though the base carrier owns no managed or native printing resource:

| Surface | Canonical portable behavior |
| --- | --- |
| `public void Dispose()` | A final virtual interface slot. It dispatches `Dispose(true)`, calls `GC.SuppressFinalize(this)`, and then calls `GC.KeepAlive(this)`. |
| `protected virtual void Dispose(bool A_0)` | An override point whose base body is empty. Both `true` and `false` leave `PropertyName` unchanged. |

Public disposal can be called repeatedly. Each call dispatches the protected override with `true`; the base type has no disposed flag and does not clear the stored name. A derived class can observe those calls and manage its own resources, so consumers should still honor `IDisposable` when the runtime type may be derived.

The official Windows runtime is implemented in C++/CLI and contains a private empty destructor plus a runtime-only false-path finalization call. Those private details are absent from the official reference contract. RPF preserves the public and protected reference surface and the public runtime call sequence while using the canonical empty portable base body for `Dispose(bool)`. This evidence does not claim that the base carrier releases a printer handle, cancels work, unregisters a listener, or invokes a native API.

## Ownership and delivery

The type is physically owned by strong-named `System.Printing, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` and ships through `RPF.System.Printing` for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Applications using the portable stack should normally select the complete matching package graph through `RPF.Sdk`; bounded headless consumers can reference `RPF.System.Printing` directly.

RPF currently supplies no `PrintSystemObject` property-change event producer or subscription service that constructs this payload. The type alone does not connect to a printer, enumerate queues, monitor jobs, dispatch notifications, marshal from Windows, communicate with a spooler or driver, or establish broader `System.Printing` compatibility.

The [dated validation dossier](validation/print-system-object-property-changed-event-args-2026-10-19/README.md) records the exact WPF 10.0.13 authorities, selected metadata and IL, strict focused testing, product coverage, callers, package evidence, mutation controls, reviewed packet, retained evidence subset, and exact-base guarded composition. The retained [technical fixture](../validation/PrintSystemObjectPropertyChangedEventArgsParityV3988/README.md) provides the focused tests and static records; evidence-only caller and host projects were reviewed but intentionally omitted from the delivered payload.
