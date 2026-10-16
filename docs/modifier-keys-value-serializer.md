# ModifierKeysValueSerializer

`System.Windows.Input.ModifierKeysValueSerializer` is a public, non-sealed `ValueSerializer` with a public parameterless constructor and four overrides. Its implementation lives in `RPF.WindowsBase`; the `WindowsBase` facade preserves binding for canonical callers.

## Conversion and discovery

| Method | Behavior |
| --- | --- |
| `CanConvertFromString` | Always returns true, including for null or invalid text. |
| `CanConvertToString` | Returns true only for a boxed `ModifierKeys` containing defined bits; all 16 combinations are accepted. Null, other boxed types, negative values, and extra bits return false. |
| `ConvertFromString` | Obtains the currently registered `ModifierKeys` converter through `TypeDescriptor` and calls its `ConvertFromString(value)` overload. |
| `ConvertToString` | Obtains the currently registered converter and calls `ConvertToInvariantString(value)`. |

The serializer does not access the supplied `IValueSerializerContext`. Conversion passes a null converter context. Reading passes a null culture to the converter; writing passes the invariant culture. The capability checks do not consult the registered converter and do not guarantee that an actual conversion will succeed.

With the default converter, parsing accepts modifier aliases such as `Ctrl` and `Win`, combines `+`-separated names, and preserves the converter's empty-token prefix behavior. Formatting uses `Ctrl+Alt+Windows+Shift` order and formats `None` as an empty string. The [converter guide](modifier-keys-converter.md) describes its parsing and failure behavior. For example, `CanConvertFromString("bad", null)` returns true while conversion raises `NotSupportedException`. A boxed integer fails the write capability check even though the default converter can format a boxed `Int32`.

A `TypeDescriptionProvider` can replace actual read and write behavior, including accepting values rejected by the capability check. Provider exceptions propagate unchanged. The retained genuine observations verify provider delegation, null converter context, invariant write culture under `fr-FR`, capability behavior, errors, and restoration of the default provider.

The complete `ModifierKeys` enum surface is included in this section's canonical metadata comparison: its `Int32` underlying type, constants (`None=0`, `Alt=1`, `Control=2`, `Shift=4`, `Windows=8`), flags, fields, and attributes. Both discovery attributes use the **Type-valued constructor**:

```csharp
[TypeConverter(typeof(ModifierKeysConverter))]
[Flags]
[ValueSerializer(typeof(ModifierKeysValueSerializer))]
```

`ValueSerializer.GetSerializerFor` discovers the serializer for the enum and for a property of that enum type. The constructor-aware comparison distinguishes Type and string attribute overloads even when their serialized payloads look alike.

## Verified snapshot

The serializer-v13 snapshot passed independent root acceptance: complete enum and serializer metadata matches `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, and **111/111 genuine WindowsBase 10.0.12 public observations** match exactly, including errors. An unchanged caller compiled against the canonical reference executes on both runtimes. The genuine managed WindowsBase matrix runs on Linux with `COMPlus_ReadyToRun=0`; this section has no native-runtime blocker.

The root focused suite passes **2/2 plain and 2/2 with coverage**. One unfiltered actual-DLL Cobertura report covers the entire serializer file at **4/4 executable lines and 2/2 branches (100% each)**. Enum declarations and attributes add no executable lines. These counts describe this file, not overall WPF completion.

The frozen actor is `artifacts/modifier-keys-serializer-composed-v13/actor/RPF.WindowsBase.dll`, SHA-256 `e80fb12edafaabdb9d9c87b5aa4e14bf1449b197c0fdd778426fdbb550ed1c23`, MVID `636a12c2-a5ce-41c9-bc30-39a1d1b8fb68`. See the [validation guide](../validation/ModifierKeysValueSerializer/README.md) for root and worker records, frozen caller fixtures, identity checks, coverage scope, and exact replay instructions.
