# XamlParseException

`System.Xaml.XamlParseException` represents an error encountered while parsing
XAML. It derives from `XamlException`, so applications can catch either the
specific parse exception or the broader XAML exception type.

```csharp
using System.Xaml;

try
{
    LoadMarkup();
}
catch (XamlParseException error)
{
    Console.Error.WriteLine(error.Message);
    Console.Error.WriteLine($"Line {error.LineNumber}, position {error.LinePosition}");
}
```

This describes the exception contract. The compatibility work did not add parser
integration or establish which failures a particular loader reports with this
type.

## Construction and inherited coordinates

The three public constructors accept no arguments, a message, or a message and
an inner exception:

```csharp
new XamlParseException();
new XamlParseException("Invalid markup");
new XamlParseException("Invalid markup", cause);
```

There is no public constructor accepting line coordinates. `LineNumber` and
`LinePosition` are inherited from `XamlException`: callers can read them, and a
derived exception can assign them through their protected setters. Both start
at zero. Assigned values, including negative values, are retained unchanged.

## Message behavior

Message construction and coordinate formatting are inherited from
[XamlException](xaml-exception.md). A null or omitted message produces the
standard exception message naming `System.Xaml.XamlParseException`; an empty
message stays empty. The message-and-cause constructor preserves the supplied
inner exception.

A zero line leaves the message unchanged, even when the position is nonzero.
A nonzero line adds the line suffix, and a nonzero position adds the position
as well. For a message of `Invalid markup`, line 3 and position 5 produce:

```text
'Invalid markup' Line number '3' and line position '5'.
```

Coordinate numbers use the current culture. The observed managed oracle uses
English labels; these observations do not establish localized resource behavior.

## Serialization contract

The protected `XamlParseException(SerializationInfo, StreamingContext)`
constructor forwards to the base constructor. The type declares no additional
methods or properties. It inherits `GetObjectData`, including the `Line` and
`Offset` entries and base exception data, and restores that data through its
protected constructor. Validation calls these APIs directly and does not use
`BinaryFormatter`.

## Compatibility evidence

The complete recorded public/protected metadata matches
`Microsoft.WindowsDesktop.App.Ref` 10.0.13 `System.Xaml.dll` for both the
source-linked module and the composed product. The comparison includes type
and member flags, attributes, parameter names, modifiers and nullable metadata.
The normalized contract SHA256 is
`a393071aff5cad77806b2e35aceabaf9a2e3a5a2cdf3552e9e1b2b02a50b1e4b`.

Managed behavior uses the distinct official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 assembly on Linux .NET 10
with ReadyToRun disabled. All 387 construction and inherited-coordinate cases
across `en-US`, `fr-FR` and `ar-SA`, plus direct serialization, restoration and
invalid-record edges, produced byte-identical observations for the oracle,
source-linked module and actual product.

The strict net10.0 Release product build recorded zero warnings and errors.
The source-linked Debug focused tests passed all three tests with zero skips.
Whole-file coverage of `XamlParseException.cs` is 12/12 executable lines (100%)
with no exclusions or partial ranges. There are 0/0 reported branches, so branch
coverage is not applicable (the receipt percentage is null). The 98% whole-file
coverage gate passed.

These records do not establish 10.0.13 runtime behavior, native Windows
execution, localized satellite-resource behavior, or full XAML loader parity.
See the [validation README](../validation/XamlParseException/README.md) for
provenance, retained records and reproduction commands.
