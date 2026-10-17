# DoubleCollection

`System.Windows.Media.DoubleCollection` is a sealed `Freezable` collection of doubles. It implements `IList<double>`, non-generic `IList`, and `IFormattable`. Use it when an API needs an owned, observable sequence that can be cloned or frozen.

```csharp
using System.Globalization;
using System.Windows.Media;

var values = DoubleCollection.Parse("1.5, 2 NaN");
values.Add(3);
var text = values.ToString(CultureInfo.InvariantCulture); // "1.5 2 NaN 3"
var editableCopy = values.Clone();
values.Freeze();
```

## Construction and editing

The default constructor creates an empty collection. The capacity constructor reserves storage; the enumerable constructor copies its input and rejects null. Indexing, `Add`, `Insert`, `Remove`, `RemoveAt`, `Clear`, `Contains`, `IndexOf`, and `CopyTo` provide ordinary list operations. Mutations use Freezable preambles and change notifications. Double equality supports finding `NaN` and treats signed zero as equal.

The non-generic interface accepts boxed doubles. Null insertion raises `ArgumentNullException`; an incompatible value raises `ArgumentException`. Wrong-type lookups return false or -1, and wrong-type removal is a no-op. Array copying validates rank, bounds, capacity and element compatibility.

## Parsing and formatting

`Parse` reads invariant numeric text regardless of the current culture. Whitespace (including Unicode whitespace) and a single comma can separate values: `"1 2"`, `"1,2"`, and `"1 , 2"` are accepted. Null, empty and whitespace-only inputs produce a fresh empty collection. Leading, repeated or trailing commas represent missing tokens and raise `InvalidOperationException`; invalid numeric text, quoted numbers and semicolon separators raise `FormatException`.

Scientific notation, `NaN`, `Infinity`, `-Infinity`, and signed zero are supported. Formatting joins values with spaces. Parameterless `ToString()` uses the current culture; the provider overload and `IFormattable.ToString` allow an explicit culture and numeric format. For example, French formatting yields `"1,5 -2,75"`. Use an invariant provider for text intended for `Parse`: localized decimal commas also have separator meaning to the invariant parser.

`DoubleCollectionConverter` accepts strings through `Parse` and formats collections using the requested culture. `DoubleCollectionValueSerializer` parses the same invariant grammar and emits English invariant numeric text using `en-US`. The collection carries both discovery attributes. Unsupported conversions follow the corresponding base converter/serializer behavior.

## Freezing, clones and enumeration

Mutable collections enforce their owning thread through Freezable operations. Freeze before sharing for cross-thread reading; frozen mutation raises `InvalidOperationException`. `Clone()` and `CloneCurrentValue()` produce independent mutable copies. The inherited frozen-copy operations copy mutable inputs and may return an already frozen input itself.

The public nested `Enumerator` implements `IEnumerator<double>`. It caches its current value and validates collection version when advancing or resetting; mutation during enumeration invalidates subsequent advancement. Accessing `Current` before starting or after finishing is invalid. These details matter when mutation occurs inside change callbacks or while holding an enumerator.

## Validation boundary

The [dated dossier](validation/double-collection-2026-10-17/README.md) records exact selected public/protected metadata agreement for the collection, converter, serializer and nested enumerator against genuine WindowsDesktop .NET 10.0.13 reference metadata. Six source-guided TUnit tests passed, with 188/188 executable lines and 76/76 reported branches across all three new files. Strict product builds passed on net8.0, net9.0, net10.0 and net11.0.

This is bounded metadata, build and source-guided behavior evidence. Native Windows WPF behavior remains unobserved: the genuine runtime attempt failed during DirectWriteForwarder initialization. Coverage does not establish complete functional compatibility or all XAML integration behavior.
