# XAML exception family

`System.Xaml.XamlSchemaException`, `XamlObjectWriterException` and
`XamlInternalException` derive from `XamlException`. They represent schema,
object-writing and internal XAML processing errors respectively. Applications
can catch a specific type or catch `XamlException` for the shared contract.

```csharp
using System.Xaml;

var cause = new InvalidOperationException("Invalid member value");
var error = new XamlObjectWriterException("Cannot create the object", cause);
Console.Error.WriteLine(error.Message);
```

This work supplies the three exception contracts. It does not add schema,
object-writer or parser integration or establish which failures a loader
reports with these types.

## Construction and inherited coordinates

Each type declares exactly three public constructors and one protected
serialization constructor. For example, the schema exception has:

```csharp
public XamlSchemaException();
public XamlSchemaException(string message);
public XamlSchemaException(string message, Exception innerException);
protected XamlSchemaException(SerializationInfo info, StreamingContext context);
```

`XamlObjectWriterException` and `XamlInternalException` have the same signatures
with their own type names. The canonical reference parameters have oblivious
nullable metadata; the declarations preserve that metadata, while accepting
null messages and causes at runtime. The types add no public coordinate
constructor, declared methods or properties.

`LineNumber` and `LinePosition` are inherited from
[XamlException](xaml-exception.md). Both start at zero. Callers can read them,
and derived types can assign them through protected setters. Assigned values,
including negative values and integer extremes, are retained unchanged.

## Message behavior

`XamlSchemaException` and `XamlObjectWriterException` forward the supplied
message to the base class. An omitted or null message produces the standard
exception message naming the concrete type; an empty message remains empty.
The message-and-cause constructors retain the supplied inner exception.

`XamlInternalException` prefixes each publicly constructed message with
`Internal XAML system error: `, including the trailing space. Omitted, null
and empty messages all produce that prefix alone:

```csharp
new XamlInternalException("Unexpected state").Message
// "Internal XAML system error: Unexpected state"
new XamlInternalException((string)null).Message
// "Internal XAML system error: "
```

All three inherit coordinate formatting. A zero line leaves the message
unchanged even when position is nonzero. A nonzero line adds a line suffix,
and a nonzero position adds the position as well. For message `Invalid value`,
line 3 and position 5 produce:

```text
'Invalid value' Line number '3' and line position '5'.
```

Coordinate numbers use the current culture. The observed managed oracle uses
English labels; the evidence does not establish localized satellite resources.
The types also inherit `Source`, `HelpLink`, `Data` and `HResult` behavior.

## Serialization contract

Each protected serialization constructor forwards to `XamlException` without
adding or transforming data. In particular, restoring `XamlInternalException`
does not prepend its public-constructor prefix again. Inherited `GetObjectData`
stores `Line` and `Offset` alongside the base exception entries, and the
protected constructor restores them.

The recorded direct calls reject null serialization input/output with
`ArgumentNullException`. Missing `Line`, `Offset` or `Message` entries throw
`SerializationException`; omission of `ClassName` succeeds in the observed
runtime. Validation uses `SerializationInfo` and the constructor directly,
without `BinaryFormatter`.

## Compatibility evidence

The complete recorded public/protected metadata matches
`Microsoft.WindowsDesktop.App.Ref` 10.0.13 `System.Xaml.dll` for both the
source-linked module and composed product. This includes type and member
flags, attributes, parameter names, modifiers and nullable metadata. The
normalized family contract SHA256 is
`d6a0baf3cb46a881cf92093a1eaf3123259194cf36c54ecdc2f858a077b054c8`.

The behavior caller was compiled against the genuine reference assembly and
then executed unchanged against the official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 managed assembly, the
source-linked module and the actual composed product. All 2,313 construction
and inherited-state cases across `en-US`, `fr-FR` and `ar-SA`, plus three
serialization matrices, produced byte-identical observations. The official
assembly ran on Linux .NET 10 with ReadyToRun disabled.

The shared strict net10.0 Release product build completed in 6.62 seconds with
zero warnings and errors. The focused test replays the unchanged caller
against the staged actual product DLL and verifies its module identity.
Both the implementation run and independent root run passed 1/1 tests with
zero skips. Whole-file coverage of the three new source files is 24/24
executable lines (100%), with no exclusions or partial ranges. Reported
branches are 0/0, so branch coverage is not applicable and its percentage is
null. The 98% whole-file gate passed.

These records do not establish 10.0.13 runtime behavior, native Windows
execution, localized resources or complete XAML pipeline parity. See the
[validation README](../validation/XamlExceptionFamily/README.md) for provenance,
retained records and reproduction commands. The existing
[XamlParseException](xaml-parse-exception.md) has its own validation record.
