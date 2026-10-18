# Font family map

`System.Windows.Media.FontFamilyMap` stores Unicode ranges, a language reference, a target font-family name and a scale factor. You can construct and edit a map without a font owner or native font engine. The [dated validation record](validation/font-family-map-2026-10-18/README.md) records passing portable tests, actual-main validation and bounded source/output binding. The shared source-only archive passes independent review V2955.

The public class is unsealed, derives from `System.Object`, and has a public parameterless constructor and four read/write properties. It can be constructed without a font owner or native font engine:

```csharp
using System.Windows.Markup;
using System.Windows.Media;

var map = new FontFamilyMap
{
    Unicode = "0041-005A,0061-007A",
    Language = XmlLanguage.GetLanguage("en-US"),
    Target = "Example Sans",
    Scale = 1.1,
};

string ranges = map.Unicode; // "0041-005a,0061-007a"
```

The example illustrates the supported contract; the separate frozen caller receipt records the actual 468-check portable replay. Assigning `Target` stores a string and does not discover, load or select a font. The class exposes no public matching, lookup, shaping or rendering method. It retains inherited object equality and hashing rather than comparing property values.

## Defaults and property storage

A new map has `Unicode` equal to `"0000-10ffff"`, `Scale` equal to `1`, and null `Target` and `Language`. Different maps have independent property state. `Target` accepts null, empty, whitespace and arbitrary strings, retaining the assigned reference without validation. `Language` retains the supplied `XmlLanguage` reference, including null and `XmlLanguage.Empty`. The canonical setter makes two sequential assignments; its final assignment preserves `Empty` rather than normalizing it to null.

`Scale` requires a strictly positive value. Values above 100, including positive infinity, clamp to 100. NaN, either sign of zero, negative values and negative infinity throw `ArgumentException` without changing the previous scale. The diagnostic identifies `Scale` in its message; the exception has no parameter name. Defaults need no setter validation.

`Unicode` and `Target` carry `DesignerSerializationOptions(SerializeAsAttribute)`; `Language` and `Scale` do not. The reference signatures retain canonical nullable-oblivious metadata; that does not prevent the null behaviors described here.

## Unicode range text

`Unicode` accepts comma-separated entries containing a hexadecimal number, an inclusive `first-last` range, or a hexadecimal prefix followed by one or more `?` wildcard digits. For example, `"a?"` represents `"00a0-00af"`, and `"10????"` represents `"100000-10ffff"`. Hexadecimal letters are case insensitive. ASCII spaces are accepted around numbers; tabs, newlines, `0x` prefixes, signs and embedded digit spaces are not accepted. Spaces after a wildcard are not consumed: `" A ?"` is accepted, while `"A? "` is rejected.

The getter always emits explicit inclusive ranges, using lowercase invariant hexadecimal with a minimum width of four digits. A single code point `"41"` becomes `"0041-0041"`. Entries retain their original order, duplicates and overlaps; they are not sorted or merged. Surrogate code units are accepted. An empty string describes no ranges and reads back as an empty string; a string containing only spaces is invalid. A trailing comma is accepted, but a leading comma or an empty intervening entry is invalid.

Null input throws `ArgumentNullException` with parameter name `value`. Invalid syntax, reversed ranges or an upper endpoint above `0x10FFFF` throw `FormatException`. Parsing finishes before the stored range array changes, so a failed assignment preserves the old `Unicode` value and all other properties.

The canonical hexadecimal reader uses unchecked signed 32-bit accumulation and does not validate a lower endpoint as a Unicode scalar. Very long inputs can wrap, and wrapped negative intervals can be accepted; `"100000000"` becomes `"0000-0000"`, while `"FFFFFFFF"` becomes `"ffffffff-ffffffff"`. Wildcard expansion also preserves unchecked arithmetic and the canonical stopping conditions. These are compatibility quirks rather than input-validation guidance. Validate external text to ordinary Unicode bounds before assigning it if those bounds are required by the application.

## Diagnostics and scope

Three diagnostic keys are retained in neutral English and 13 translations: cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. The 14 resource files contain 42 values. Resource selection uses `CurrentUICulture`; argument formatting uses `CurrentCulture`. Source review compared all 42 values with the pinned original neutral and XLF catalogs. The actual portable fixture exercises compiled resource values, fallback and diagnostic formatting; this does not establish Windows WPF behavior or localized closure in the separate caller replay.

The standalone closure retains the internal range representation, shared default ranges, mutable default-map instance, internal constructor, simple-map check and range membership arithmetic. These internals supply no additional public API. The two unused internal methods `MatchLanguage` and `MatchCulture` are omitted because the current `XmlLanguage` lacks the genuine `RangeIncludes` dependency. No substitute matcher or stub is supplied. Future composite-font integration must restore the genuine language dependency and those methods; this slice does not claim complete private ABI parity.

Public construction and storage do not establish `FontFamilyMapCollection`, a composite-font owner, font fallback selection, native discovery/loading, measurement, shaping, layout, rendering or formatter integration. The separately documented [FamilyTypeface](family-typeface.md), [CharacterMetrics](character-metrics.md) and [CharacterMetricsDictionary](character-metrics-dictionary.md) slices keep their own validation boundaries. No genuine Windows WPF runtime behavior has been observed for this map slice; source-derived expectations and genuine assembly metadata are separate kinds of evidence.
