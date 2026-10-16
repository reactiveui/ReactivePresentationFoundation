# XAML reader and XML writer exceptions

`System.Xaml.XamlObjectReaderException` represents an error encountered while reading XAML objects. `System.Xaml.XamlXmlWriterException` represents an error encountered while writing XAML XML. Both derive from `XamlException` and carry the inherited XAML line and position information.

## Construction and exception data

Each type has public parameterless, message, and message-plus-inner-exception constructors. The parameterless form uses the standard runtime exception message; the message form preserves supplied text and uses the base exception default for null; and the chained form retains the supplied inner exception. The focused checks also cover `HResult`, `Source`, `HelpLink`, `Data`, culture-sensitive coordinate formatting, and the identity of stored data and causes. Coordinate values are retained as supplied. When the inherited line and position are nonzero, they are appended to the message using the current culture; zero values add no coordinate text.

Both types expose a protected `(SerializationInfo, StreamingContext)` constructor callable by exception subclasses. It restores the exception message and data plus the XAML `Line` and `Offset` entries. Missing required entries fail with `SerializationException`; missing `ClassName` is accepted by the observed runtime. The constructors are part of the API shape, but these exception types are not marked `[Serializable]`. The validation calls the protected constructor through typed derived classes and does not use `BinaryFormatter`.

## Scope

The parity fixture compares direct constructor behavior and serialization-constructor behavior for these two exception types. It does not exercise XAML parsing, object graph traversal, or a complete reader/writer pipeline. The genuine managed reference run used the official `System.Xaml` runtime assembly from .NET 10.0.12 on Debian GNU/Linux 13; canonical public/protected metadata was checked against the WindowsDesktop reference pack 10.0.13. This is bounded managed-runtime evidence, not native Windows or full-platform parity.

See the [parity record](../validation/XamlReaderWriterExceptionsParity/README.md) for evidence, identities, and reproduction.
