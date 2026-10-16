# FontWeight and FontWeights

`System.Windows.FontWeight` is a public plain struct in `PresentationCore` implementing only `IFormattable`. It has no record-generated members, public properties, `IComparable`, or `IEquatable<FontWeight>` interface. `FontWeights` is a static class exposing 16 named weights and aliases.

`default(FontWeight)` and `new FontWeight()` represent Normal (400). `FromOpenTypeWeight(int weightValue)` accepts every integer from 1 through 999; values outside that range throw `ArgumentOutOfRangeException` for `weightValue`. `ToOpenTypeWeight()` returns the numeric weight, and `GetHashCode()` returns that same integer.

`Compare(left, right)` returns the numerical difference, not merely its sign. The six operators (`==`, `!=`, `<`, `<=`, `>`, `>=`), typed `Equals(FontWeight obj)`, and object equality use the same weight ordering. Object equality returns false for null and other types.

| Weight | FontWeights properties | Canonical text |
| --- | --- | --- |
| 100 | Thin | Thin |
| 200 | ExtraLight, UltraLight | ExtraLight |
| 300 | Light | Light |
| 400 | Normal, Regular | Normal |
| 500 | Medium | Medium |
| 600 | DemiBold, SemiBold | SemiBold |
| 700 | Bold | Bold |
| 800 | ExtraBold, UltraBold | ExtraBold |
| 900 | Black, Heavy | Black |
| 950 | ExtraBlack, UltraBlack | ExtraBlack |

`ToString()` emits the canonical name above or the numeric weight using the current culture. The explicit `IFormattable.ToString(string format, IFormatProvider provider)` ignores `format`; named weights ignore the provider, while numeric weights use it. A null provider uses the current culture. For example, UltraLight formats as `ExtraLight`; weight 350 formats as `350`, even with format `"X"`.

Converter discovery uses the canonical **Type-valued constructor**:

```csharp
[System.ComponentModel.TypeConverter(typeof(FontWeightConverter))]
```

The earlier converter validation compared serialized attribute blobs alone and missed the distinction between `TypeConverterAttribute(string)` and `TypeConverterAttribute(Type)`. Constructor-aware comparison now verifies the Type overload. See the [converter guide](font-weight-converter.md) for parsing and serialization behavior.

## Evidence and limits

Public declarations, member and parameter names, flags, interface lists, nullable metadata, attribute constructor signatures, and attribute blobs match `Microsoft.WindowsDesktop.App.Ref` **10.0.13** for these two types. Sequential layout flags and packing match. The reference `ClassLayout` size **1** belongs to a fieldless reference stub; it is not a production storage requirement. Product `Marshal.SizeOf<FontWeight>()` is **4**, consistent with public source guidance for integer storage. The metadata receipt explicitly retains this size exception.

Behavioral expectations use **SOURCE GUIDANCE: official public MIT-licensed WPF v10.0.0 C# source**, retained with license, URLs, hashes, and product attribution. Genuine **10.0.12** native WPF execution is blocked on Linux by module initialization requiring `api-ms-win-crt-heap-l1-1-0.dll`. Source-subset execution and compiled-caller replay are not genuine runtime observations; no genuine runtime parity claim is made.

The guarded actor run passes **6/6 focused tests**, covering all 999 valid weights, default construction, aliases, comparison, equality, hash values, range errors, formatting/providers, metadata, and canonical caller execution. Whole-file coverage for `FontWeight.cs` and `FontWeights.cs` is **47/47 executable lines and 28/28 branches (100% each)**. The launcher snapshots **131 DLL/PDB files** before collection, verifies loaded module paths and MVIDs during execution, and verifies restoration afterward. Initial unguarded output is retained as preflight history, not acceptance evidence. The root independently reran the guarded checks; [the validation guide](../validation/FontWeightValueParity/README.md) links its records.

The composed actor's strict builds passed with **0 warnings and 0 errors**: PresentationCore **40.28 seconds**, PresentationFramework **72.10 seconds**. PresentationCore SHA-256: `ddda71e9b13c062d059cc75fd4b26dc57419e9200c275d25d681f79b18fa0296`; MVID: `a5e3ee8e-8da2-44ce-8fcb-695b6898c43a`.

RichXaml/RichHtml alias parsing is a separate consumer change; this value-family evidence does not validate it.
