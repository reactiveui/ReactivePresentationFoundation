# Character hits

`System.Windows.Media.TextFormatting.CharacterHit` in PresentationCore stores two signed `int` values identifying a character hit and its leading or trailing edge within a glyph run. The constructor is `CharacterHit(int firstCharacterIndex, int trailingLength)`. The getter-only properties `FirstCharacterIndex` and `TrailingLength` return the supplied values unchanged.

```csharp
using System.Windows.Media.TextFormatting;

var leading = new CharacterHit(firstCharacterIndex: 3, trailingLength: 0);
var trailing = new CharacterHit(firstCharacterIndex: 3, trailingLength: 2);
CharacterHit empty = default; // FirstCharacterIndex == 0; TrailingLength == 0
```

`FirstCharacterIndex` denotes the index of the first character hit. Conventionally, `TrailingLength` is zero for a leading edge or the number of codepoints to the next valid caret position for a trailing edge. These meanings describe the stored values; constructing a hit performs no text lookup, shaping, layout, caret navigation or coordinate conversion.

The constructor accepts every signed `int` for either argument, including negative values, `int.MinValue` and `int.MaxValue`. It performs no validation, clamping or normalization. It does not calculate an effective position or decide whether a pair identifies a valid caret position in any text. Both `default(CharacterHit)` and `new CharacterHit()` produce the zero pair. Copying or boxing a hit copies its component values.

## Equality and hashing

`CharacterHit` implements `IEquatable<CharacterHit>`. `Equals(CharacterHit obj)`, `Equals(object obj)`, `==` and `!=` compare both stored components. Object equality returns false for null and objects of other types. There is no declared public static `CharacterHit.Equals(left, right)` overload.

Equal derived positions do not imply equal hits: `(3, 2)` and `(5, 0)` differ because their stored components differ. Generic equality comparers, dictionaries and hash sets use this same value equality.

`GetHashCode()` returns `FirstCharacterIndex.GetHashCode() ^ TrailingLength.GetHashCode()`. Different hits can therefore collide: `(3, 2)` and `(2, 3)` both hash to 1, and every pair with equal components hashes to 0. Compare values using equality; a shared hash does not establish equality.

The [dated validation dossier](validation/character-hit-2026-10-18/README.md) records actual-product tests, exact full public metadata comparison, genuine-reference caller replay and whole new-file coverage for this bounded value contract. Text formatting, glyph-run production, hit testing, rendering integration and whole-WPF parity remain outside its scope.
