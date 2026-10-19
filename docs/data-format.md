# Data-format value carrier

> **Status:** This managed carrier is accepted from the exact successor-validation base `421dd8b83bdb28a09133781ee5dcf46c3522e36d` within the evidence boundary below.

`System.Windows.DataFormat` is a sealed passive carrier in `PresentationCore.dll`. It pairs a format-name reference with a signed integer identifier.

```csharp
using System.Windows;

var name = new string(['a', 'p', 'p', '/', 'r', 'e', 'c', 'o', 'r', 'd']);
var format = new DataFormat(name, id: -1);

Console.WriteLine(ReferenceEquals(name, format.Name)); // True
Console.WriteLine(format.Id);                         // -1
```

## Construction

The constructor accepts every nonempty string, including whitespace and strings containing an embedded null character. It stores the same string object and preserves every signed `Int32` value, including `Int32.MinValue` and `Int32.MaxValue`. `Name` and `Id` return those stored values through getter-only properties.

A null name throws `ArgumentNullException` with `ParamName` equal to `name`. An empty name throws `ArgumentException(String)`; its `ParamName` is null. The neutral message is:

```text
Empty string is not a valid value for parameter 'format'.
```

The carrier includes that one resource in the neutral assembly and in the 13 WPF cultures `cs`, `de`, `es`, `fr`, `it`, `ja`, `ko`, `pl`, `pt-BR`, `ru`, `tr`, `zh-Hans`, and `zh-Hant`. Lookup follows `CurrentUICulture`; normal parent fallback includes `fr-FR` to `fr`.

## Contract shape

The public WPF 10.0.13 surface contains five rows: one constructor, two properties, and two nonvirtual getters. The type is public, sealed, concrete, nongeneric, and derives directly from `System.Object`. The string parameter, property, and getter use nullable-oblivious metadata.

The WPF source declares the inaccessible cross-assembly interface `System.Private.Windows.Ole.IDataFormat<DataFormat>` and its explicit static `Create` member. Compiled runtime metadata contains that generic row plus a nongeneric `IDataFormat` row, virtual/final/new-slot getter flags, and one MethodImpl mapping for `Create`. The public reference assembly has no interface row or `Create` and uses nonvirtual getters. RPF has no admitted owner for the private helper, so the accepted implementation deliberately follows the REF shape. The validation record keeps all compiled runtime differences visible instead of claiming complete runtime-private equality.

## Scope

Construction does not register a clipboard format, allocate a Windows clipboard identifier, consult the plural `DataFormats` catalog, cache or normalize a name, or call OLE or native code. The type adds no value equality or custom `ToString()` behavior. Two instances with equal values remain separate objects.

The [validation dossier](validation/data-format-2026-10-19/README.md#root-evidence) records the accepted root execution. [Exact authority and state pins](validation/data-format-2026-10-19/PINS.md) identify the source, reference/runtime assets, reviewed predecessors, and successor-validation base. The stable-path [root result ledger](validation/data-format-2026-10-19/ROOT-RESULTS-PENDING.md) and [exact-421 successor record](validation/data-format-2026-10-19/EXACT-421-SUCCESSOR.md) contain the receipt-backed results.
