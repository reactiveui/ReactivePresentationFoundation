# XAML language and whitespace attributes

`System.Windows.Markup.XmlLangPropertyAttribute`, `TrimSurroundingWhitespaceAttribute`, and `WhitespaceSignificantCollectionAttribute` are public sealed `System.Attribute` subclasses in `System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089`.

`XmlLangPropertyAttribute(string name)` retains the supplied string reference and exposes it through the read-only `Name` property. It accepts null, empty strings, whitespace, dotted names, embedded NUL, Unicode, and long strings without validation or normalization. Repeated reads retain the same reference. This describes storage of a property name, not XML language parsing or property resolution.

Both whitespace attributes have public parameterless constructors and no additional public members. Their names express metadata intent: significant collection whitespace and trimming surrounding whitespace. These declarations do not implement a XAML parser, loader, whitespace preservation, trimming, collection handling, or language propagation.

All three apply once to classes (`AttributeTargets.Class`, `AllowMultiple=false`) and inherit in ordinary CLR attribute lookup. The marker declarations explicitly encode `Inherited=true`; `XmlLangPropertyAttribute` obtains the same effective value from the `AttributeUsageAttribute` default. An inherited lookup finds a base declaration, a direct lookup excludes it, and a derived language declaration replaces the inherited one. Standard inherited `Attribute` equality, `Match`, `TypeId`, and default-attribute behavior are exercised by the fixture.

## Metadata baseline and behavior oracle

The canonical metadata baseline is WindowsDesktop **10.0.13 reference metadata**. The product matches the captured three-type public metadata projection exactly: identity, public/sealed flags, base type, constructors, `Name`, usage metadata, and nullable states. The constructor parameter, `Name` property, and getter return have nullable state **Unknown** in this reference. Local annotation suppression preserves that surface while runtime null acceptance remains intentional.

The genuine WindowsDesktop **10.0.12 managed runtime** is a separate behavior oracle. Its language parameter, property, and return are **Nullable**, and its captured metadata additionally contains nullable compiler attributes, a compiler-generated getter attribute, and `TypeForwardedFromAttribute` entries. Those raw differences remain in `genuine-metadata.diff`; no exact metadata match to that runtime is claimed. Genuine observations, source-only observations, and actual product observations agree for the bounded public attribute behavior exercised. Microsoft implementation bodies and private fields were not inspected.

## Retained validation

The [validation fixture](../validation/WhitespaceAttributes/README.md) separates the source-only lane from actual-product evidence. The actual shared product actor has SHA-256 `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12`. Its initial compile already included the concurrently authored, uncommitted namespace attributes. The strict product build completed in 9.77 seconds with zero warnings and zero errors; before/after source checks matched.

Both the agent and root actual-product runs passed all three focused tests. The whole `XmlLangPropertyAttribute.cs` file has 2/2 executable lines covered (100%) and 0/0 branches (N/A). The two marker files have zero authored source sequence points, established separately from product metadata and its matching portable PDB; their coverage is N/A, not 100%. These results establish attribute declarations and ordinary CLR behavior only.
