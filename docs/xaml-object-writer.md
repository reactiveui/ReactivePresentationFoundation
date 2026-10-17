# XAML object writer

`System.Xaml.XamlObjectWriter` builds a CLR object graph from XAML nodes using a `XamlSchemaContext`. Use it when a reader or application supplies nodes and you need construction settings, initialization callbacks, name resolution or direct control over the node stream. For text and file convenience methods, see [XAML services](xaml-services.md).

```csharp
using System.Xaml;

var schema = new XamlSchemaContext();
using var writer = new XamlObjectWriter(schema);
writer.WriteStartObject(schema.GetXamlType(typeof(string)));
writer.WriteStartMember(XamlLanguage.Initialization);
writer.WriteValue("Hello");
writer.WriteEndMember();
writer.WriteEndObject();
var value = (string)writer.Result;
```

The two constructors require a non-null schema context and optionally accept `XamlObjectWriterSettings`. A null settings argument uses defaults. The writer takes a shallow settings snapshot: later property changes on the supplied settings do not change that snapshot, while referenced root objects, name scopes and delegates retain their identities. The standalone settings copy constructor rejects null. `SchemaContext` returns the supplied context, and `Result` starts null and exposes the last published value.

## Construction and services

Object/member/value nodes drive construction, type conversion and assignment. `WriteGetObject` retrieves an existing collection or dictionary through its member rather than constructing a replacement. The recorded cases include constructor and factory arguments, collection insertion, dictionary keys, event assignment, duplicate-member rejection and markup-extension `ProvideValue` calls. Application constructors, getters, setters, converters, initialization methods and extension callbacks execute as part of this process and may throw or have side effects.

`RootObjectInstance` supplies an existing compatible root. Settings also include initialization/property callbacks, `XamlSetValueHandler`, external name-scope registration, `IgnoreCanConvert`, `SkipDuplicatePropertyCheck` and `SkipProvideValueOnRoot`. Protected virtual hooks allow derived writers to participate in initialization and member assignment. The presence of other settings, including `AccessLevel` and `PreferUnconvertedDictionaryKeys`, does not establish complete access-control or dictionary-policy enforcement beyond the recorded cases. `AccessLevel` retains its canonical type owner in `System.Windows.Extensions`.

The writer supplies converter and extension services for the current target/member, root, schema, destination type, URI, namespaces, types, names and active ambient objects. `IXamlObjectWriterFactory` creates a child writer sharing the schema and returns a copy of the parent's settings. Name handling includes self/back references and delayed forward-reference assignment; unresolved references fail when the root is completed. `RootNameScope` is a writer-owned wrapper, can consult an external scope, and throws `NullReferenceException` before a root has started. Ambient lookup searches the active object frames; completed-object ambient history is not retained, including when `searchLiveStackOnly` is false.

`IXamlLineInfoConsumer` accepts coordinates through `SetLineInfo` for subsequent errors. Invalid transitions and construction/conversion/callback failures can leave partially initialized objects and a previously published result. The writer provides no transactional rollback. `Clear()` discards the pending stream, names, fixups and coordinates while retaining the published `Result`. Successful close completes pending work; later node operations reject use after disposal.

## Scope and validation

The [17 October 2026 validation record](validation/xaml-object-writer-services-2026-10-17/README.md) records the final v289 actual .NET 10 product run: all 200 unchanged genuine public observations match, comprising 110 successful operations and 90 expected API failures. Three separate source-guided supplement groups passed and are excluded from those 200 observations. Whole-file coverage for all 15 new executable writer/settings files plus the complete existing `XamlException.SetLineInfo` method is 547/547 executable lines and 334/334 branches. The factory interface's two abstract methods have no executable bodies, as proved from the paired actual PE/PDB.

Strict metadata comparison against WindowsDesktop 10.0.13 passes all 85 selected rows across writer, settings, factory and services, without an owner exemption. Behavioral observations come from genuine unmodified 10.0.12 managed runtime assemblies. Deferred loaders, schema converter/interception attributes, qualified factory methods, custom name-scope boundaries, unusual fixup tokens and uncommon directive streams remain outside this bounded claim. The record establishes neither native Windows execution nor all-framework, package, full serializer or whole-WPF compatibility.

Strict Release System.Xaml builds also pass on .NET 8, 9 and 11 with zero warnings/errors and unchanged source guards. Those additional checks establish compilation only; the recorded runtime, metadata and coverage results remain .NET 10.

The separate [04:32 UTC hourly regression](validation/hourly-regression-2026-10-17-0432/report.md) records eight consumer and four producer rebuilds, 2,884 passing existing Linux .NET 10 tests and two successful samples against the captured composed source. This operational result does not expand the focused oracle, metadata or coverage scope above.
