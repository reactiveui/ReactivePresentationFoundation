# XAML services

`System.Xaml.XamlServices` provides 14 convenience overloads for parsing XAML text, loading object graphs, saving existing graphs and copying XAML node streams. It composes the [XML reader](xaml-xml-reader.md), [object writer](xaml-object-writer.md), [object reader](xaml-object-reader.md) and [XML writer](xaml-xml-writer.md), so each component's supported types and behaviors also bound these operations.

```csharp
using System.Xaml;

var value = XamlServices.Parse(
    "<x:String xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">Hello</x:String>");
string markup = XamlServices.Save(value);
```

`Parse(string)` reads markup text. `Load` accepts a file name/URI, `Stream`, `TextReader`, `XmlReader` or `XamlReader`. `Save` returns a string or writes to a file name, `Stream`, `TextWriter`, `XmlWriter` or `XamlWriter`. Null input/output arguments are rejected; a null graph is a valid save input and is serialized as XAML null. `Transform` accepts a reader and writer, with an optional overload taking an explicit `closeWriter` Boolean.

## Copying nodes and ownership

`Transform` calls `Read()` first, then writes each subsequent node until end of input. If the reader is already positioned on a node, that current node is skipped. It delegates node validity to the receiving writer; it does not add root-depth validation. When both sides support line information and the consumer requests it, nonzero line coordinates are passed before the node is written.

The two-argument `Transform` closes the writer after successful completion. Passing `closeWriter: false` leaves it open. Reader or writer callback failures propagate and prevent that final close; a close failure also propagates. The bridge leaves the supplied reader open. Use explicit application cleanup where required.

`Load` consumes supplied stream/text/XML/XAML readers while leaving those supplied inputs open. `Save` leaves supplied streams and text writers open, closes a supplied `XmlWriter`, and closes a supplied `XamlWriter` on success. Serialization failures can leave partial output and have different cleanup behavior for wrapped XML outputs. These overloads do not provide transactional output.

String, file, stream and text-writer save overloads use formatted XML without an XML declaration. The recorded stream output uses UTF-8 with a BOM; returned text has no BOM. A supplied `XmlWriter` controls its own formatting. Saving reads application getters, converters and serializers while describing the graph; loading constructs objects and invokes setters, initialization and markup extensions. Application callbacks and their errors are observable.

## Scope and validation

The final v289 actual .NET 10 run matches all 151 unchanged genuine public observations: 87 successes and 64 expected failures, with zero stable differences under the frozen comparison policy. Five independent source-guided probes passed separately. Whole `XamlServices.cs` coverage is 79/79 executable lines and 16/16 branches; the changed existing `XamlWriter.WriteNode` unknown-node throw span is 1/1 line with no branch denominator. Strict metadata comparison passes the 14 services rows within the combined 85-row writer/settings/factory/services scope, without an owner exemption.

See the [dated validation and reproduction record](validation/xaml-object-writer-services-2026-10-17/README.md) for complete raw observations, diagnostics, identities and comparison policies. Genuine observations use unmodified WindowsDesktop 10.0.12 managed runtime assemblies, with 10.0.13 references used for declarations. This scope does not establish native WPF graphs, exhaustive markup grammar or object-writer settings, XML DTD/security behavior, reentrant/adversarial readers, concurrency, all-framework or package acceptance, or whole-WPF compatibility.

Strict Release System.Xaml builds also pass on .NET 8, 9 and 11 with zero warnings/errors and unchanged source guards. Those additional checks establish compilation only; the recorded runtime, metadata and coverage results remain .NET 10.

The separate [04:32 UTC hourly regression](validation/hourly-regression-2026-10-17-0432/report.md) records eight consumer and four producer rebuilds, 2,884 passing existing Linux .NET 10 tests and two successful samples against the captured composed source. This operational result does not expand the focused oracle, metadata or coverage scope above.
