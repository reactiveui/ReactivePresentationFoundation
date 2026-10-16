# Key conversion and serialization

`System.Windows.Input.Key`, `KeyConverter`, and `KeyValueSerializer` belong to `WindowsBase`. The product implements them in `RPF.WindowsBase` and exposes them through the canonical `WindowsBase` facade. `Key` moved from generated PresentationCore declarations into WindowsBase so its converter and serializer attributes can refer to their canonical owners without introducing a WindowsBase-to-PresentationCore dependency cycle. Only the generated `Key` schema entry was removed; the remaining input enums retain their existing placement.

`Key` is an `int` enum without `[Flags]`. Its complete canonical name/value set is retained. Same-value aliases follow genuine runtime field order, which differs from the alphabetized aliases in the reference stub. That ordering matters to observable enum formatting.

## Conversion behavior

`KeyConverter` is a public, unsealed `TypeConverter`. It accepts strings, trims surrounding whitespace, and parses letters, digits, enum names, and customary case-insensitive aliases. Empty or whitespace-only input becomes `Key.None`. Examples include `" Ctrl "` → `Key.LeftCtrl`, `"pgup"` → `Key.PageUp`, and `"9"` → `Key.D9`. Numeric strings and comma-separated enum names follow enum parsing behavior; parsing is not a validation guarantee for the defined key range.

Output conversion supports strings. `Key.None` becomes an empty string; digit keys become `"0"` through `"9"`; letter keys become uppercase letters; `Back`, `LineFeed`, and `Escape` become `"Backspace"`, `"Clear"`, and `"Esc"`. Other defined values use enum formatting. Undefined numeric keys cannot be converted to strings. Unsupported source/destination types, nulls, invalid text, and incorrect boxed value types preserve the observed canonical exception type, message, and argument parameter.

`CanConvertTo` requires a string destination and a context whose non-null instance is a defined `Key`. Direct `ConvertTo` can succeed without that context. A context containing another boxed type can throw while checking the capability, matching the genuine converter. Conversion text does not depend on the supplied culture.

`KeyValueSerializer` derives from `System.Windows.Markup.ValueSerializer` and delegates string conversion through `TypeDescriptor.GetConverter(typeof(Key))`. Its `CanConvertFromString` always returns true, including for text that conversion will reject. Its `CanConvertToString` accepts keys from `None` through `OemClear`; direct conversion also supports `DeadCharProcessed` through the converter. Capability checks therefore have a narrower upper bound than direct output conversion.

## Discovery metadata

Both enum discovery attributes use the canonical **Type constructor**:

```csharp
[TypeConverter(typeof(KeyConverter))]
[ValueSerializer(typeof(KeyValueSerializer))]
```

An initial inference based only on serialized attribute blobs was wrong: Type and string constructor payloads can look identical. The final comparison includes constructor signatures as well as blobs and confirms both Type overloads. Public/protected declarations, flags, bases, interfaces, parameter names, nullable metadata, fields, and constants were compared for all three types. Reference-stub alias field ordering is distinguished from equality of the canonical name/value set and genuine runtime ordering.

## Frozen validation evidence

The root v12 review on 2026-10-16 passed against `artifacts/input-converters-wb-composed-v12/actor`. An unchanged typed caller compiled against the canonical **Microsoft.WindowsDesktop.App.Ref 10.0.13** declarations produced **954/954 matching public observation rows** against genuine managed WindowsBase and the actual product DLL. Rows include return types/values and exception types/messages/parameters. The genuine oracle ran with ReadyToRun disabled. Public MIT WPF v10.0.0 C# guidance was inspected after the public oracle; retained source URLs, hashes, and license are supplementary provenance.

The root independently passed **4/4 focused tests** in both collector and plain runs. One unfiltered actual-DLL Cobertura report covered both complete converter source files: **67/67 executable lines and 181/181 branches (100% each)**. These are scoped file counts, not whole-assembly or repository coverage. The enum has **zero PE methods and zero PDB sequence points**, so its executable coverage denominator is **N/A**, supported by a separate declaration proof.

The first worker coverage attempt passed lines but failed branches at **163/181 (90.06%)**. Meaningful misspelled, truncated, appended, and case-varied alias inputs were added and checked against the genuine oracle before the final complete run. Failed evidence remains separately labelled. The earlier 653-row supplementary source fixture is historical and is not the final actual-product acceptance result.

The independent launcher pinned original and runner DLL/PDB/caller identities before collection, passed immutable expected paths/MVIDs to the tests, and verified every tracked original and copy after collector restoration. Instrumented on-disk hashes were not treated as pristine during collection.

Root producer builds passed with zero warnings/errors: WindowsBase in 18.60 seconds, PresentationCore in 28.06 seconds, and the WindowsBase facade in 5.92 seconds. The downstream PresentationFramework composition also passed in 54.79 seconds. [Retained build logs and source/dependency guards](../validation/KeyConverter/records/product-build) are distinct from the actual-product runtime verification.

See the [validation guide](../validation/KeyConverter/README.md) for exact identities, receipts, and the root rerun command. This evidence establishes the frozen key-family scope, not full WPF parity.
