# Content position

`System.Windows.Documents.ContentPosition` is a public abstract marker class in PresentationCore for a content-specific position. Its implicit parameterless constructor is protected, so an external subclass can call it, but callers cannot instantiate the base class directly. The base class defines no position coordinates, comparison, navigation, or validation operations.

`Missing` is a public static readonly field of type `ContentPosition`. It holds a non-null singleton representing a non-existent position. Repeated and concurrent reads return the same reference. Its implementation is a private nested subclass of `ContentPosition`; ordinary derived positions are distinct from that sentinel. The base and sentinel retain inherited `object` equality, hashing, and string behavior.

```csharp
System.Windows.Documents.ContentPosition missing =
    System.Windows.Documents.ContentPosition.Missing;
bool sameMissing = ReferenceEquals(
    missing, System.Windows.Documents.ContentPosition.Missing); // true
var position = new BookmarkPosition();
bool isMissing = ReferenceEquals(position, missing); // false

class BookmarkPosition : System.Windows.Documents.ContentPosition
{
    public BookmarkPosition() : base() { }
}
```

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/ContentPositionParityV1433/Guidance/ContentPosition.cs.txt), with its retained license in the same Guidance directory. It preserves oblivious nullable annotations and the implicit protected parameterless constructor.

The [validation record](../validation/ContentPositionParityV1433/README.md) reports raw public/protected metadata equality against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 (20 mutation controls rejected), a genuine-reference caller pass, and six focused cases passing. Focused coverage was 1/1 executable source lines (100%); no branch outcomes were reported.

This scope covers the standalone position marker and missing-position sentinel only. It does not establish `DocumentPaginator` integration, a pagination engine, page generation, position mapping, navigation, layout behavior, full WPF parity, acceptance on other target frameworks, or Windows-runtime replay.
