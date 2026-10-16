# XamlException

`System.Xaml.XamlException` represents an error while processing XAML. It carries
an optional inner exception and source coordinates so a loader or application
can report where a failure occurred.

```csharp
using System.Xaml;

try
{
    LoadMarkup();
}
catch (XamlException error)
{
    Console.Error.WriteLine(error.Message);
    if (error.LineNumber != 0)
    {
        Console.Error.WriteLine($"Line {error.LineNumber}, position {error.LinePosition}");
    }
}
```

## Construction and coordinates

The public constructors accept no arguments, a message, a message with an inner
exception, or a message with an inner exception and source coordinates. The
coordinate overload is:

```csharp
new XamlException(message, innerException, lineNumber, linePosition);
```

`LineNumber` and `LinePosition` are public read-only properties. A derived
exception can set them through the protected setters. Values are retained as
provided; zero is the sentinel used to indicate that no line is available.
There is no validation or normalization of negative values.

## Message behavior

When `LineNumber` is zero, `Message` returns the base exception message. This
includes the standard exception message when no message was supplied and keeps
an explicitly empty message empty. A nonzero line adds a line-number suffix;
a nonzero position adds both line and position. For example:

```csharp
new XamlException("Invalid value", null, 12, 4).Message
// 'Invalid value' Line number '12' and line position '4'.
```

The coordinate numbers use the current culture, including its negative sign.
The labels and punctuation in the observed managed implementation are English.
The behavior comparison checked `en-US`, `fr-FR`, and `ar-SA`, plus a custom
negative sign. The record does not establish localized satellite-resource
behavior or behavior on every runtime and platform.

## Serialization contract

The type retains the protected
`XamlException(SerializationInfo, StreamingContext)` constructor and the
`GetObjectData` override. Serialization stores the source line as `Line` and
the position as `Offset`, together with base `Exception` data. Deserialization
restores these values; missing required entries follow the base serialization
contract and throw `SerializationException`.

This describes direct `SerializationInfo` calls and construction from a
`SerializationInfo` record. It does not recommend or rely on `BinaryFormatter`,
which was not used in validation.

## Compatibility evidence

The public and protected metadata was read from the Microsoft
`Microsoft.WindowsDesktop.App.Ref` 10.0.13 `System.Xaml.dll`. The recorded
metadata comparison matches the public/protected constructors, members,
accessibility, parameter names, attributes, modifiers, and nullable metadata.
Its normalized contract SHA256 is
`341d01cb87959afb6772c592cff5e3442a0ba49c4dd7637fd2828d97d76cfb6f`.

Managed behavior was compared with the available official
`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.12 assembly, executed on
Linux .NET 10 with ReadyToRun disabled. The 342 message/coordinate combinations
across three cultures, direct serialization and round trip, missing-record
edges, protected-setter mutation, and custom negative sign produced byte-
identical JSON observations. The runtime record is not evidence for 10.0.13
runtime behavior, native Windows execution, localized satellite-resource
behavior, or complete XAML loader parity.

The product source is linked directly into an isolated strict module.
Six focused tests pass with no skips. Whole-file source coverage is 37 of 37
lines and 4 of 4 branches (100%), with no exclusions or partial source ranges.
The retained records and reproduction steps are in the
[XamlException validation README](../validation/XamlException/README.md).

For the derived parsing exception and its narrower constructor surface, see
[XamlParseException](xaml-parse-exception.md).
