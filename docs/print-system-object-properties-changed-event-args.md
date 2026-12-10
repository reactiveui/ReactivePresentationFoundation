# Print-system properties-changed payload

> **Status:** `System.Printing.PrintSystemObjectPropertiesChangedEventArgs` is a bounded accepted passive event-data contract in physical `System.Printing`. RPF supplies no property-change event producer, printer-object notification pipeline, spooler integration, or native printing behavior for this type.

`System.Printing.PrintSystemObjectPropertiesChangedEventArgs` is the plural WPF property-notification payload in the canonical `System.Printing` owner. Construct it with a `StringCollection`; `PropertiesNames` returns that same collection reference. The constructor accepts `null` under WPF's nullable-oblivious contract, and later mutations to a supplied collection remain visible.

```csharp
using System.Collections.Specialized;
using System.Printing;

var names = new StringCollection { "QueueStatus", "Comment" };
using var change = new PrintSystemObjectPropertiesChangedEventArgs(names);

names.Add("Location");
bool sameCollection = ReferenceEquals(names, change.PropertiesNames); // true
string addedName = change.PropertiesNames[2];                         // "Location"
```

The public constructor parameter is named `events`. It stores the supplied reference in the canonical mutable private field `propertiesNames`; the public getter-only, nonvirtual `PropertiesNames` property returns that field. Construction performs no null check, copy, enumeration, normalization, deduplication, or property lookup. The class is public and unsealed, derives directly from `EventArgs`, and declares no event. Concurrent reads of the stored reference do not make `StringCollection` mutation thread-safe.

## Disposal contract

The type implements `IDisposable` to match WPF metadata. Disposal follows the canonical virtual path but does not clear, copy, freeze, or dispose the collection. The contract does not subscribe to a print system, produce notifications, query a printer, or invoke native printing services.

| Surface | Canonical portable behavior |
| --- | --- |
| `public void Dispose()` | A final virtual interface slot. It dispatches `Dispose(true)`, calls `GC.SuppressFinalize(this)`, and then calls `GC.KeepAlive(this)`. |
| `protected virtual void Dispose(bool A_0)` | An override point whose base body is empty. Both Boolean values leave `PropertiesNames` unchanged. |

Public disposal can be called repeatedly. Each call dispatches the protected override with `true`; the base class has no disposed flag and does not clear the collection. A derived class can observe each call and manage its own resources, so consumers should still honor `IDisposable` when the runtime type may be derived.

The official Windows runtime is implemented in C++/CLI and contains a private empty destructor, a runtime-only false-path finalization call, and a marshal descriptor on the protected Boolean parameter. Those implementation-profile details are absent from the official reference contract. RPF preserves the accessible reference surface, private storage, getter behavior, and public runtime disposal sequence while using the empty portable base body for `Dispose(bool)`.

## Ownership and delivery boundary

The type is physically owned by strong-named `System.Printing, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` and is built from the `RPF.System.Printing` project for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The retained isolated validation package proves all four assembly assets and direct package consumption; release-feed and `ReactiveUI.RPF.Sdk` selection depend on the selected release.

This carrier alone does not connect to a printer, enumerate queues, monitor jobs, identify which `PrintSystemObject` changed, raise an event, marshal a Windows notification, or communicate with a spooler or driver.

## Validation scope

The parity record is in `validation/PrintSystemObjectPropertiesChangedEventArgsParityV4000`. It binds the implementation to the WPF 10.0.13 reference assembly, win-x64 runtime assembly, and source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The [dated validation dossier](validation/print-system-object-properties-changed-event-args-2026-10-19/README.md) records exact authority hashes, the reviewed 33-file archive, the 31-path integrated subset, selected metadata and IL, strict builds, focused tests, whole-file coverage, three caller forms, package evidence, and guarded exact-current composition. The retained technical results do not establish event production, printer discovery or monitoring, spooler or driver integration, Windows execution, or complete `System.Printing` compatibility.
