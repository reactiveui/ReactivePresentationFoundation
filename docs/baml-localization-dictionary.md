# BAML localization dictionary

`System.Windows.Markup.Localizer.BamlLocalizationDictionary` is a mutable dictionary of `BamlLocalizableResource` values indexed by `BamlLocalizableResourceKey`. It provides typed operations and the non-generic `IDictionary`, `ICollection`, and `IEnumerable` contracts used by older localization clients. This type stores entries supplied by its caller; `BamlLocalizer` fills it from BAML and applies it to BAML (see [BAML localization](baml-localization.md)).

## Reading and editing entries

Use the typed indexer, `Add`, `Contains`, and `Remove` when keys and values are statically known. `Add` rejects an existing key with `ArgumentException`; assigning through the indexer replaces an existing value or inserts a missing key. A null key throws `ArgumentNullException` with parameter `key`. Reading an absent non-null key throws `KeyNotFoundException`; checking or removing an absent key returns `false` or has no effect, respectively. `Clear` removes every entry. Null resource values are accepted by the runtime collection.

The explicit `IDictionary` members accept `object` values and delegate validation to the backing dictionary. A null key throws `ArgumentNullException` (`key`). Adding or assigning a key of the wrong type throws `ArgumentException` (`key`), and a value of the wrong type throws `ArgumentException` (`value`). Reading an incompatible key returns null, containment returns false, and removal has no effect. `IDictionary.IsFixedSize` and `IsReadOnly` are both `false`. The public `Count` and explicit `ICollection.Count` report the number of entries. `Keys` and `Values` expose the backing dictionary's live views, so they reflect subsequent additions, replacements, and removals; they do not provide a sorted order.

`RootElementKey` returns `null` for dictionaries created and populated through this public collection API, which has no setter or constructor argument for a root key. `BamlLocalizer.ExtractResources` sets it to the key of the root element of the BAML; see [BAML localization](baml-localization.md).

## Enumeration and copying

`GetEnumerator()` returns `BamlLocalizationDictionaryEnumerator`. Its typed `Current` and `Entry` expose the current `DictionaryEntry`; `Key` and `Value` expose the typed key and resource. The explicit `IEnumerator.Current`, `IDictionaryEnumerator.Key`, and `IDictionaryEnumerator.Value` members expose the same current entry through the non-generic interfaces. The enumerator delegates advancing and resetting to the underlying dictionary enumerator. On an empty dictionary, `MoveNext()` returns `false`, including after `Reset()`.

The typed `CopyTo(DictionaryEntry[], int)` copies entries starting at the requested index and leaves array elements before and after the copied range untouched. Its checks follow this order: a null destination throws `ArgumentNullException` (`array`); a negative index throws `ArgumentOutOfRangeException` (`arrayIndex`); an index greater than or equal to the destination length throws `ArgumentException` (`arrayIndex`); and insufficient remaining space throws `ArgumentException` without a parameter name. Therefore an empty destination is invalid even for an empty dictionary, and an index equal to the array length is invalid even when there are no entries.

The explicit `ICollection.CopyTo(Array, int)` also rejects a null array with `ArgumentNullException` (`array`) and a multidimensional array with `ArgumentException` (`array`). A one-dimensional array must be a `DictionaryEntry[]`; an incompatible element type follows the typed copy path's null-destination failure. These exception types and parameter names, including the ordering at boundary indices, were compared against the genuine runtime.

Entries and values are mutable references. Copying entries copies their key and value references, so changing a copied `BamlLocalizableResource` changes the same resource visible through the dictionary. The collection does not clone keys or values and exposes no public copy or clone API.

## Validation scope

The API shape and observed behavior are recorded in the [focused parity validation](../validation/BamlLocalizationDictionaryParity/README.md). That evidence covers the dictionary and enumerator API; it does not establish BAML extraction, rewriting, or native Windows execution behavior.

On the observed .NET 10 runtime, adding a new key invalidates an active enumerator; replacing an existing value, removing an entry, and clearing the dictionary do not invalidate it. Accessing the current entry before the first successful move or after enumeration ends throws `InvalidOperationException`.

Verified on Linux. Not verified on Windows or macOS.
