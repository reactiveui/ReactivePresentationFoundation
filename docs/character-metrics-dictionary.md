# Character metrics dictionary

`System.Windows.Media.CharacterMetricsDictionary` stores mutable [CharacterMetrics](character-metrics.md) values by integer device-font character code. It is a sealed class implementing generic `IDictionary<int, CharacterMetrics>` and nongeneric `System.Collections.IDictionary`. The [dated validation record](validation/character-metrics-dictionary-2026-10-18/README.md) records passing net10.0 compilation, integrated behavior tests, exact raw metadata comparison, 160-check genuine-reference caller replay and whole two-file coverage. Source-only evidence sealing and independent extraction review passed.

The dictionary has **no public constructor or factory**. Obtain it through the public [FamilyTypeface](family-typeface.md) owner: `new FamilyTypeface().DeviceFontCharacterMetrics`. The owner lazily creates and retains its real dictionary; separate faces own separate instances. The linked FamilyTypeface record validates this owner path separately from the dictionary's original isolated-host evidence.

```csharp
using System.Windows.Media;

CharacterMetricsDictionary ownedMetrics = new FamilyTypeface().DeviceFontCharacterMetrics;

static bool TryReadMetrics(
    CharacterMetricsDictionary dictionary,
    int characterCode,
    out CharacterMetrics metrics)
{
    return dictionary.TryGetValue(characterCode, out metrics);
}
```

## Storage and lookup

Writes accept integer codes from `0x0000` through `0xFFFF`, including surrogate code units. This is a BMP device-font table, not a full Unicode scalar dictionary. Storage consists of a lazily allocated table of 256 pages with 256 slots per page; only pages needed by writes are allocated. Null values cannot be stored. The dictionary is mutable, not fixed-size, and not synchronized; its nongeneric `SyncRoot` is the dictionary itself.

A missing BMP key returns null from the indexer; `TryGetValue` returns false and a null value. `ContainsKey` reports presence. Lookup and removal retain a wider canonical range guard through `0x10FFFF`. Consequently, a supplementary key (`0x10000`–`0x10FFFF`) returns no entry while no page table exists, but throws `IndexOutOfRangeException` after a BMP write has allocated the table. This is a compatibility quirk, not supported supplementary storage. Codes below zero or above `0x10FFFF` return no entry from lookup and false from generic removal. Keep supplied device-font codes within the BMP storage bounds.

Generic `Add(int, CharacterMetrics)` and `Add(KeyValuePair<int, CharacterMetrics>)` reject an existing key with `ArgumentException`; the integer indexer replaces an entry. Generic writes validate the BMP key before the value: an invalid key throws `ArgumentOutOfRangeException`, and a valid key with null value throws `ArgumentNullException`. Pair containment and removal compare metrics through `CharacterMetrics.Equals`, including its documented baseline inconsistency. `Clear` releases the page table and empties the dictionary.

## Nongeneric compatibility behavior

Nongeneric writes accept an `int` key or a hexadecimal string. Both the nongeneric indexer setter and `IDictionary.Add` replace an existing entry. Only writes convert strings: the nongeneric getter and `Contains` accept integer keys, returning null or false for other key types; nongeneric `Remove` ignores other key types.

The string grammar permits one or more ASCII hexadecimal digits with optional ASCII spaces before and after. It accepts upper- or lowercase A–F, without a `0x` prefix, sign, tab or embedded space. Parsing uses unchecked Int32 accumulation, so very long input can wrap. Prefer integer BMP keys and validate external input rather than relying on that overflow behavior.

Nongeneric writes convert the key, then the value, then enforce the BMP storage bound. Null keys throw `ArgumentNullException`; incompatible key types, invalid strings and converted keys outside `0`–`0x10FFFF` throw `ArgumentException`. Null values throw `ArgumentNullException`; other value types throw `ArgumentException`. A converted supplementary key with valid metrics reaches storage validation and throws `ArgumentOutOfRangeException`. This ordering differs from generic writes when both key and value are invalid.

## Snapshots, copying and enumeration

`Keys` and `Values` return detached array snapshots in ascending character-code order when the dictionary is stable. Later dictionary changes do not update those arrays. Replacing an element in a returned array does not change the dictionary, while the metrics objects themselves are shared mutable references. The dictionary remains writable even though its array snapshots have fixed size.

Generic `CopyTo` writes `KeyValuePair<int, CharacterMetrics>` entries. It can partially fill the destination before throwing `ArgumentException` for insufficient capacity. Nongeneric `ICollection.CopyTo` checks capacity first and copies `DictionaryEntry` values into a one-dimensional compatible array. Neither accepts an index equal to the array length, even for an empty dictionary. Null destinations throw `ArgumentNullException`, negative indexes throw `ArgumentOutOfRangeException`, and invalid capacity, rank or element type produce `ArgumentException` under the canonical validation order. Prefer zero-based arrays with sufficient capacity.

Enumerators consult live storage without a mutation version check. There is no fail-fast guarantee, and mutation during traversal can produce surprising results, including skipped entries across sparse pages. Do not depend on concurrent or intervening mutation behavior. With a stable dictionary, enumeration visits entries in ascending key order. Read `Current` only after a successful `MoveNext`; generic and nongeneric interfaces preserve different invalid-state behavior, and nongeneric `Reset` retains the cached metrics value. These quirks are retained for compatibility and are not traversal guidance.

## Diagnostics and validation boundary

Eight diagnostic keys are retained in neutral English and 13 translations: cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. The 14 resource files contain 112 diagnostic values. Resource lookup uses `CurrentUICulture`; diagnostic argument formatting uses `CurrentCulture`. Actual-product tests exercised all eight keys in neutral and satellite resource sets and formatted diagnostics with `fr-FR`. The resource entries are non-executable data with no executable coverage denominator.

The measured scope is the dictionary and its resource accessor: 12 passing behavior tests in the integrated main test project, a separately passing restored-closure test, 160 explicit public/interface caller checks, and 226/226 executable lines plus 136/136 branches covered across both whole product files. Closure controls accepted the positive case and rejected all 15 negative cases. Resource evidence binds all 14 compiled assemblies and verifies all 112 diagnostic values. These Linux net10.0 results use actual RPF assemblies and source-derived expectations; they do not establish genuine Windows WPF execution. Other target frameworks remain pending. Font discovery, glyph measurement, shaping, layout, rendering, and font-engine integration remain outside scope. Public device-font dictionary ownership is covered separately by the FamilyTypeface guide. The separately accepted CharacterMetrics validation is unchanged.
