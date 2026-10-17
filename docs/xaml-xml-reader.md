# XAML XML reader

`System.Xaml.XamlXmlReader` turns XML containing XAML into the node sequence used by the `XamlReader` API. It accepts XML from a `Stream`, `TextReader`, file name or `XmlReader`, with overloads for a `XamlSchemaContext` and `XamlXmlReaderSettings`:

```csharp
using System.Xaml;

using var input = File.OpenRead("view.xaml");
var settings = new XamlXmlReaderSettings { ProvideLineInfo = true };
using var reader = new XamlXmlReader(input, new XamlSchemaContext(), settings);

while (reader.Read())
{
    Console.WriteLine($"{reader.NodeType}: {reader.Type ?? reader.Member ?? reader.Value}");
}
```

The reader exposes object, member, namespace, and value nodes through the inherited `XamlReader` properties. It resolves names using the supplied schema context and retains that context. Unresolved types and members are represented by unknown schema descriptors, so a caller can inspect the node stream without requiring every name to resolve.

XML attributes and element content become member and value nodes; collection content uses the schema's collection members. Namespace declarations are emitted in scope. The reader handles the observed XAML directives and markup-extension syntax, including positional, named, and nested arguments, and it supports compatibility processing, `xml:lang`, whitespace preservation, base URI, protected-root members, UID handling, and optional line information through reader settings. It does not instantiate objects or evaluate markup extensions; use an object reader/writer pipeline for those operations.

The reader snapshots its settings when constructed. In the observed genuine behavior, closing or disposing it preserves the current node and leaves supplied streams, text readers, and XML readers open, including when `CloseInput` is `true`. Manage those inputs separately. `Read()` advances one node at a time and returns `false` after EOF; malformed XML, unsupported XML constructs, or XAML parse errors can be reported during construction or while reading, depending on the input and error.

The implementation has been compared against the genuine managed `System.Xaml` runtime over the recorded constructor, node-stream, settings, markup, malformed-input, lifecycle, line-information, and ownership cases. This is a bounded compatibility claim for those cases. It does not claim complete XAML language coverage, object construction, native Windows behavior, or equivalence of raw diagnostic stack traces. See the [validation record](../validation/XamlXmlReaderParity/README.md) for the exact scope and retained evidence.
