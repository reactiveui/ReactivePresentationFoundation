# Family typeface collection

`System.Windows.Media.FamilyTypefaceCollection` is a sealed ordered collection of [FamilyTypeface](family-typeface.md) objects. This guide describes the retained mutable operations. The [dated validation record](validation/family-typeface-collection-2026-10-18/README.md) records passing portable tests, actual-main validation and bounded source/output binding. The shared source-only archive passes independent review V2955.

There is **no public constructor, factory or public owner path** in this scope. The real internal parameterless constructor creates an empty mutable collection. Actual tests invoke that constructor; the guard host also supplies its resulting object to a separately compiled public SDK caller. Neither technique creates an application construction API. No `FontFamily` integration or public collection producer is established.

## Public operations

The type implements generic and nongeneric list, collection and enumeration interfaces. Its public surface comprises nine ordinary methods, three properties and four accessors (16 member rows, excluding the type declaration). No `IReadOnlyList<T>` or `IReadOnlyCollection<T>` interface is added.

| Operation | Validated mutable behavior |
| --- | --- |
| `Add`, `Insert` | Store the actual face reference; reject null and an equal face already present; insertion permits indices from zero through `Count` |
| Indexed get/set | Require an existing index; setters reject null and permit values equal to another entry |
| `Contains`, `IndexOf`, `Remove` | Search using current face equality; first equal entry wins; null is absent; removal preserves the order of remaining entries |
| `RemoveAt`, `Clear` | Remove an existing index or all entries; clear releases storage and permits reuse |
| `Count`, `IsReadOnly` | Report the live count and false for the retained mutable state |

Face equality compares only style, weight and stretch, including derived faces. Device names, numeric metrics and device-font character metrics do not distinguish entries. Mutating a stored face can therefore change later searches and duplicate checks. Setters can deliberately create duplicates; removal finds the first current match. There is no cloning or snapshotting of faces.

Nongeneric `IList.Add` returns the inserted index. Nongeneric insertion and assignment convert the supplied object before validating the index: null raises `ArgumentNullException` for `obj`, and an incompatible object raises `ArgumentException`. The typed mutation helpers check null `item` before index bounds. Nongeneric searches treat incompatible objects as absent, and nongeneric removal ignores them. These distinctions matter when both the object and index are invalid.

The nongeneric flags report `IsFixedSize == false` and `IsSynchronized == false`; `SyncRoot` is the collection itself. These flags supply no thread-safety guarantee.

## Copying and enumeration

`CopyTo` checks null, array rank, element-type compatibility, index-at-or-beyond-length, then available space, in that order. A destination element type must accept `FamilyTypeface`; a derived-face array fails this check even if every current entry has that derived type. Rank, conversion, index and space failures use canonical localized diagnostics.

The source preserves unusual empty-copy behavior: an index equal to array length is rejected even for an empty collection, while an ordinary negative index can pass when the collection is empty. There is no independent negative-index check, and unchecked space arithmetic can affect extreme inputs. Nonempty copies delegate directly to `Array.Copy`, including arrays with nonzero lower bounds. Actual Linux net10.0 tests and replay cover these bounded runtime cases; callers should use a conventional one-dimensional destination and a valid nonnegative index with enough space.

Enumeration reads the live collection without a version check or snapshot. Mutations can change which object is visited next. Generic `Current` is null before the first successful move and after exhaustion; nongeneric `Current` throws when no current object exists. `Reset` resets the index but retains the previous current object, and `Dispose` is inert. An exhausted enumerator may resume after growth with a skipped appended index because its exhausted position is retained. Prefer a new enumerator after modifying the collection.

## Resources and remaining boundaries

Six diagnostic keys are retained in neutral English and 13 translations: cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans and zh-Hant. The 14 catalogs contain 84 values checked against pinned source/XLF during source review. `CurrentUICulture` selects resources and `CurrentCulture` formats arguments. Passing actual-product tests exercise all 14 cultures against loaded resources and independent neutral/French anchors; source review supplies the independent check of all translated text.

The native readonly constructor taking `ICollection<Typeface>`, its inner-list state, lazy materializer and readonly-only mutation guards are omitted together. The dependency lacks the real `FamilyTypeface(Typeface)` metrics constructor and required native metrics production. Constant `IsReadOnly == false` describes every state obtainable through the retained constructor. Adding readonly/native production requires restoring the complete canonical path with real metrics first.

This step validates the bounded mutable collection. Full nonpublic ABI/layout parity, FontFamily owner reachability, font discovery/loading, shaping, layout, rendering and formatter integration remain outside scope. These Linux actual-RPF results and source-derived expectations do not establish genuine Windows WPF runtime behavior. The separate qualified-attribute supplement passes for the one observed attribute; raw metadata equality alone does not certify attribute owners or arbitrary attribute shapes.
