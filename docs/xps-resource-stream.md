# XPS resource stream carrier

> **Publication status:** Accepted portable managed API. The dated dossier records the strict builds, focused tests, exact metadata comparison, and whole-file coverage used for admission.

`System.Windows.Xps.Serialization.XpsResourceStream` is a small managed carrier in the physical `ReachFramework` assembly and proposed `RPF.ReachFramework` package. It keeps a `Stream` reference together with its resource `Uri`, exposes both through getter-only properties, and can clear both references.

The type belongs to `System.Windows.Xps.Serialization`. Despite its relation to XPS resources, it is not declared in `System.Windows.Xps.Packaging`.

## Store and read a resource pair

```csharp
using System;
using System.IO;
using System.Windows.Xps.Serialization;

var stream = new MemoryStream([0x52, 0x50, 0x46]);
var uri = new Uri("resources/image.bin", UriKind.Relative);
var resource = new XpsResourceStream(stream, uri);

bool sameStream = ReferenceEquals(stream, resource.Stream); // true
bool sameUri = ReferenceEquals(uri, resource.Uri);           // true
```

The constructor stores both arguments by reference. It does not copy, open, read, seek, validate, or normalize either value. The getters return the same references. The WPF-compatible signatures are nullable-oblivious, and null arguments are accepted and retained.

The getter-only properties do not allow an arbitrary replacement through a setter; `Initialize()` can clear them. They do not make the supplied stream immutable: caller code can still read it, write it, seek it, or dispose it according to that stream's own contract.

## Clear the carrier

`Initialize()` clears the stored URI and stream references:

```csharp
resource.Initialize();

bool streamCleared = resource.Stream is null; // true
bool uriCleared = resource.Uri is null;       // true
```

Calling `Initialize()` repeatedly is harmless. The method only detaches the references. It does not dispose, close, flush, rewind, truncate, or otherwise mutate the stream, and it does not mutate the URI. `XpsResourceStream` does not implement `IDisposable` and does not take ownership of the supplied stream. The caller remains responsible for the stream's lifetime.

## Compatibility boundary

The proposed portable contract is limited to reference storage, getters, null acceptance, and reset behavior. It does not:

- create, locate, acquire, release, package, serialize, or sign an XPS resource;
- interpret the URI or connect it to a package part;
- perform stream I/O or provide synchronization;
- call a printer, native API, or Windows service;
- provide an XPS serializer or packaging backend.

The source for this behavior uses only managed BCL references and builds for the declared `net8.0`, `net9.0`, `net10.0`, and `net11.0` targets. This does not establish Windows XPS behavior or whole-WPF compatibility.

See the [dated validation dossier](validation/xps-resource-stream-2026-10-18/README.md) for exact authority pins and retained root results.
