# ModifierKeysConverter

`System.Windows.Input.ModifierKeysConverter` is a public, non-sealed `TypeConverter` in WindowsBase. It converts text to `ModifierKeys`, formats modifier combinations, and exposes the static `IsDefinedModifierKeys(ModifierKeys)` method. The product implementation lives in `RPF.WindowsBase`; the `WindowsBase` facade preserves canonical caller binding.

## Conversion behavior

Parsing trims the input and each `+`-separated token, recognizes names with ordinal case-insensitive comparison, and combines repeated modifiers with bitwise OR. Culture and context do not affect parsing or formatting.

| Modifier | Accepted names | Output name |
| --- | --- | --- |
| Control | Ctrl, Control | Ctrl |
| Alt | Alt | Alt |
| Windows | Win, Windows | Windows |
| Shift | Shift | Shift |

Formatting orders names as `Ctrl+Alt+Windows+Shift`, omitting absent modifiers. `ModifierKeys.None` formats as the empty string. All 16 combinations of the four defined bits are valid; negative values and any additional bits are invalid.

An empty token terminates parsing and returns the accumulated prefix. Consequently, empty or whitespace-only input, `+Ctrl`, and `++` produce `None`; `Ctrl+`, `Ctrl++Alt`, and `Ctrl+ +bad` produce `Control`. Duplicate names are accepted. The text `None`, numeric strings, comma-separated names, and unknown names raise `NotSupportedException`, with the trimmed offending token in `Unrecognized ModifierKeys 'token'.`. A leading empty token can prevent a later invalid token from being examined. Null and other non-string inputs raise `NotSupportedException`.

`CanConvertFrom` returns true only for `string`. `CanConvertTo` returns true only when the destination is `string` and `context.Instance` is a valid boxed `ModifierKeys`; a null context returns false. It reads `Instance` once and propagates exceptions from that property. Actual string formatting works without a context, even though `CanConvertTo(null, typeof(string))` returns false.

`ConvertTo` rejects a null destination with `ArgumentNullException` for `destinationType`, and unsupported destinations with `NotSupportedException`. String conversion rejects undefined bits with `InvalidEnumArgumentException` for `value`. Its direct enum cast also accepts a boxed `Int32` (for example, `1` formats as `Alt`); null raises `NullReferenceException`, and incompatible boxed values raise `InvalidCastException`.

`ModifierKeys` carries the canonical Type-valued discovery attribute:

```csharp
[System.ComponentModel.TypeConverter(typeof(ModifierKeysConverter))]
```

`TypeDescriptor.GetConverter(typeof(ModifierKeys))` and property-descriptor conversion discover this converter. This verified section includes the discovery attribute's constructor overload. The converter-v12 snapshot below is historical and covers the converter plus the `TypeConverterAttribute` discovery path. Complete enum and serializer coverage was added in serializer-v13; see the [ModifierKeysValueSerializer guide](modifier-keys-value-serializer.md) and its [validation records](../validation/ModifierKeysValueSerializer/README.md).

## Evidence and limits

The historical converter-v12 snapshot compares the converter's public declarations, parameter names, flags, nullable metadata, and attribute constructor signatures with `Microsoft.WindowsDesktop.App.Ref` **10.0.13**. An unchanged typed caller compiled against that reference runs against genuine **10.0.12 WindowsBase** and against the product actor. Its complete retained public observation matrix contains **89 rows**, with exact product/oracle equality, including exception types, messages, and parameter names. These genuine managed WindowsBase observations execute on Linux with `COMPlus_ReadyToRun=0`. This older snapshot does not include the later full-enum and serializer scope.

Public MIT WPF **v10.0.0** C# source additionally guides parser behavior and formatting order; its URL, license, and hashes are retained. This guidance is distinct from the genuine runtime matrix.

The independent root review records **2/2 focused tests passing without coverage and 2/2 with coverage**. One unfiltered actual-DLL Cobertura report covers the whole converter file at **54/54 executable lines and 48/48 branches (100% each)**. These are converter-file execution counts, not a measure of overall WPF or enum completeness. Root and worker evidence are retained separately.

The frozen actor is `artifacts/input-converters-wb-composed-v12/actor/RPF.WindowsBase.dll`, SHA-256 `8cc8e8c6ca1b5e5ec919a07d6ec3fbdb875949affad2f786800050cc0de42512`, MVID `84908683-bade-46e2-80a4-63ecf82e9572`. The composed actor also includes the WindowsBase and PresentationCore facades, System.Xaml, and RPF.Core; this validation does not require PresentationFramework. Retained product-build logs report zero warnings and errors for WindowsBase, PresentationCore, the WindowsBase facade, and downstream PresentationFramework. See the [validation guide](../validation/ModifierKeysConverter/README.md) for identities, raw records, scope, and rerun instructions.
