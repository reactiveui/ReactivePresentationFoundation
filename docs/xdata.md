# `XData` XML content

`System.Windows.Markup.XData` is a sealed `System.Xaml` data holder with a
default constructor and two public properties: `Text` (`string`) and
`XmlReader` (`object`). `Text` is its content property. The object lets an
application supply either the XML text or an `XmlReader`; it does not itself
load the XML into framework objects.

```csharp
var data = new System.Windows.Markup.XData { Text = "<settings><mode>fast</mode></settings>" };
var reader = (System.Xml.XmlReader)data.XmlReader;
while (reader.Read())
{
    // Consume the XML nodes.
}
```

## Text and reader behavior

Assigning `Text` preserves the exact string reference and content. It does not
parse, normalize, or validate XML. Accessing `XmlReader` lazily creates and
caches a reader over the current text. Reader construction does not parse the
document; malformed XML errors surface when the caller advances the reader with
`Read`. The generated reader uses document conformance, prohibits DTDs, checks
characters, preserves comments, processing instructions and whitespace, does
not close its input, and is synchronous.

Assigning `XmlReader` retains the value only when it is an `XmlReader`. That
assignment clears `Text` and does not advance, inspect, or serialize the reader.
Because the public property type is `object`, null and other object values are
accepted by the setter but leave no usable reader; the next `XmlReader` getter
tries to create one from the now-null text and throws `ArgumentNullException`
(`s`). A default instance behaves the same way when its reader is first
requested.

Each assignment invalidates the alternate representation, including assigning
the same text again. Replacing text discards the cached reader reference and a
later getter makes a fresh reader. Replacing or clearing a reader does not
close the previous reader. `XData` also does not close a supplied or generated
reader: the caller that consumes the reader owns its lifetime. Reader getters
return the same cached instance, even after it reaches EOF or is closed, so
callers that need to read again should assign new text or a new reader.

XML errors belong to `System.Xml.XmlReader`. For example, plain text and an
unclosed element can be assigned successfully and fail on `Read`; multiple
document roots also fail during reading. DTD input fails because the generated
reader prohibits DTDs. `XData` does not catch or translate these parser
exceptions. Assigning null text invalidates any previous reader and the next
reader access throws the same `ArgumentNullException` noted above.

## XAML integration boundary

The type's `ContentProperty("Text")` metadata describes its public XAML-facing
shape. It does not by itself make every XAML parser recognize or instantiate
`XData`, route markup into its properties, or interpret the contained XML.
RPF's portable XAML compiler has a bounded type and markup-extension set; this
type does not add general `x:XData` parsing, arbitrary markup-extension support,
or an XML-to-object loader. Use the `XmlReader` directly in application code
when you need to process the XML. See the [consumer controls and XAML guide](consumer/controls-and-xaml.md)
for the portable compiler boundary.

## Validation evidence

The focused validation record compares selected public metadata from the
WindowsDesktop 10.0.13 reference assembly with the RPF assembly, and compares
public behavior from one unchanged 30-case probe against the official
managed WindowsDesktop 10.0.12 runtime asset and RPF. The retained observation
files are byte-identical. These checks establish this managed contract on the
recorded .NET 10 Linux environment; they do not establish native Windows WPF
behavior or complete XAML parser parity. The [validation README](../validation/XDataV2/README.md)
documents inputs, commands, coverage and evidence files.
