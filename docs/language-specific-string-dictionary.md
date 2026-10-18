# Language-specific string dictionary

`System.Windows.Media.LanguageSpecificStringDictionary` stores strings by `XmlLanguage`. This native-free implementation preserves the genuine internal backing-dictionary constructor, generic collection operations and nongeneric conversion, copying and enumeration behavior. Portable strict builds, nine installed-main tests, exact metadata, ten-section caller replay, 28 exact-cause caller negative controls and whole two-file fixture coverage pass. Root main source/output binding and fresh independent final archive review also pass. The [dated validation record](validation/language-specific-string-dictionary-2026-10-18/README.md) and [post-seal acceptance](validation/language-specific-string-dictionary-2026-10-18/POSTSEAL-ACCEPTANCE.md) identify the immutable source-only archive and acceptance boundaries.

The public class is sealed, derives from `Object` and implements `IDictionary<XmlLanguage, string>` and nongeneric `IDictionary`, including their inherited collection/enumeration interfaces. It has ten ordinary public methods and five properties, with six accessors. It adds no `IReadOnlyDictionary` interface. The canonical public surface retains legacy nullable-oblivious reference types and seven `CLSCompliant(false)` placements: five methods and the `Keys`/`Values` properties.

There is no public constructor or factory. The sole internal constructor takes `IDictionary<XmlLanguage, string> innerDictionary` and retains that actual dictionary. A host-side validation guard can supply a real mutable `Dictionary<XmlLanguage, string>` or BCL `ReadOnlyDictionary<XmlLanguage, string>` to consumer code. Such guarded instances establish backing behavior only; this change supplies no public `FontFamily.FamilyNames` or `Typeface.FaceNames` owner path. The existing [FamilyTypeface](family-typeface.md) device-font owner concerns a different dictionary.

## Storage and validation

`Count`, `IsReadOnly`, generic lookups, pair membership/removal and generic enumeration delegate to backing storage. Generic `Keys` and `Values` retain its own live views. Mutations of a real read-only backing dictionary follow that dictionary's exceptions; there is no synthetic read-only flag. Nongeneric `IsFixedSize` is always false, `IsSynchronized` is false and `SyncRoot` is the actual backing dictionary.

Generic `Add` and indexer assignment reject null string values before invoking backing storage. The pair overload of `Add` uses the same validation, while pair `Contains` and `Remove` delegate directly. This ordering matters for invalid keys and read-only storage.

Nongeneric operations accept `XmlLanguage` keys or string tags converted with `XmlLanguage.GetLanguage`. Unsupported or null lookup keys return null/false or make removal a no-op; malformed string tags can still throw during language conversion. A valid but absent key reaches the backing indexer and can throw `KeyNotFoundException`. Nongeneric insertion/assignment converts the key before the value, rejects null keys/values and rejects values other than strings. Empty strings remain valid values.

## Copies, views and enumeration

Both dictionary `CopyTo` implementations check null destination, negative index, index at or beyond array length and insufficient capacity in that order. An empty destination at index zero still fails, even for an empty dictionary. Generic copying produces language/string pairs. Nongeneric copying produces `DictionaryEntry` values, checks rank and compatible element type after the initial checks, and preserves the canonical `Array.SetValue` path for other compatible arrays.

Nongeneric `Keys` and `Values` return fresh wrappers over live backing storage. Their `CopyTo` methods simply enumerate and call `Array.SetValue`; they perform no eager argument validation. An empty view therefore completes without examining even an invalid destination or index. This differs from the dictionary's own copy checks.

Generic enumeration returns the backing enumerator. Nongeneric dictionary enumeration yields `DictionaryEntry`; key/value view enumeration yields the corresponding component. The nongeneric context check tests the current pair's key for null and throws `InvalidOperationException` when inactive. `Reset` obtains a fresh backing enumerator, allowing it to see current storage. Mutation invalidation otherwise follows the retained backing enumerator.

## Diagnostics and boundaries

Six canonical diagnostic keys are retained in 14 catalogs: neutral English plus cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. These are 84 resource values. Resource selection uses `CurrentUICulture`; diagnostic formatting uses `CurrentCulture`. The actual focused fixture checks separately named expected catalogs derived from pinned source/XLF text, exact neutral and 13 satellite streams, identities, key sets and values without fallback. Diagnostic tests also exercise emitted exceptions and parent/invariant fallback. These portable source-derived checks do not establish genuine Windows WPF behavior.

This native-free prerequisite adds neither font discovery/loading nor physical or composite font resolution, metrics, shaping, layout, rendering or formatter integration. Full `FontFamily` ownership still requires its real composite state and named/physical-family behavior. Genuine Windows WPF execution has not been observed for this slice.
