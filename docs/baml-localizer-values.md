# BAML localizer values

`System.Windows.Markup.Localizer` provides small value and policy objects used by BAML localization clients. This page covers `BamlLocalizableResource`, `ElementLocalizability`, and the extension point `BamlLocalizabilityResolver`. These types describe localizable values and how a client should treat them; they do not implement BAML parsing, resource extraction, or rewriting.

## BamlLocalizableResource

`BamlLocalizableResource` stores a resource's `Content`, `Comments`, `Category`, `Modifiable`, and `Readable` settings. All five properties have public getters and setters, so the object is mutable. The parameterless constructor sets `Content` and `Comments` to `null`, `Category` to `LocalizationCategory.None`, and both flags to `true`. The five-argument constructor assigns the supplied values directly; it does not normalize or validate them. In particular, null strings are accepted at runtime.

`Equals(object)` accepts any `BamlLocalizableResource` instance, including a derived instance, and compares all five properties. String values compare case-sensitively by value. `GetHashCode()` XORs the content hash (or zero for null), comments hash (or zero), integer category value, `2` when modifiable, and `1` when readable. This matches the equality fields, but because the object is mutable its hash can change after insertion into a hash-based collection. Avoid mutating an instance while it is used as a dictionary key or set member. String hash codes are runtime/process-specific; they are not persistent identifiers.

## ElementLocalizability

`ElementLocalizability` stores a `FormattingTag` and a `LocalizabilityAttribute` in public, mutable properties. The default constructor leaves both values null. The two-argument constructor stores the supplied values as-is, including nulls. `Attribute` is a reference to the supplied attribute object; it is not copied. This class does not define value equality or a custom hash code.

The formatting tag identifies an inline formatting element for a localization client. The attribute carries localization policy such as category, readability, and modifiability, as defined by `LocalizabilityAttribute`. A client may use these settings while presenting or applying localized content.

## BamlLocalizabilityResolver

`BamlLocalizabilityResolver` is an abstract base class with a protected constructor. A localization client supplies a concrete subclass implementing four lookups:

| Method | Client supplies |
| --- | --- |
| `GetElementLocalizability(assembly, className)` | Element policy and optional formatting tag, returned as `ElementLocalizability` |
| `GetPropertyLocalizability(assembly, className, property)` | Policy for the named property, returned as `LocalizabilityAttribute` |
| `ResolveAssemblyFromClass(className)` | The assembly name for a class |
| `ResolveFormattingTagToClass(formattingTag)` | The class name represented by a formatting tag |

The resolver is an extension protocol: BAML localization tools call into the client's implementation when they need type, property, or formatting metadata. The base class performs no lookup, caching, fallback, or validation itself. Implementations should define their own behavior for unknown names and malformed inputs and return values appropriate to the consuming tool.

## Scope and validation

This is documentation for the three public API types and observed value semantics. It does not claim parity for a BAML rewrite engine or native Windows execution. The API shape and the runtime evidence for the covered behavior are recorded in [the focused validation record](../validation/BamlLocalizerValuesParity/README.md).
