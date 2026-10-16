# Attachable member identifiers

`System.Xaml.AttachableMemberIdentifier` identifies a member using a declaring `Type` and member name. Its constructor retains both supplied components, including null; the read-only `DeclaringType` and `MemberName` properties return them unchanged. Empty names, whitespace, dots, and Unicode are accepted without validation or normalization.

Equality compares declaring types using `Type` equality and names using ordinal, case-sensitive string equality. Two identifiers with null components can be equal; a null identifier is distinct from an identifier containing null components. `==` accepts two null operands as equal, and `!=` negates that result. The typed `Equals` method and operators use component equality even for derived instances. `Equals(object)` remains a virtual override, so a derived class can change calls dispatched through that overload without changing typed or operator dispatch.

The hash contract is `unchecked(((DeclaringType?.GetHashCode() ?? 0) * 33) ^ (MemberName?.GetHashCode() ?? 0))`. Overflow wraps, and a missing component contributes zero. The formula is part of the compatibility contract; resulting type/string hashes can vary between processes and must not be persisted as stable identifiers.

`ToString()` returns `MemberName` when the declaring type is null, including a null result when both components are null. Otherwise it formats the type, a dot, and the member name; a null name leaves the trailing dot. Formatting uses the type's textual formatting rather than `FullName`. A custom type implementing `IFormattable` receives null format and provider arguments; the probe retains this behavior under `fr-FR` culture. This does not promise culture invariance for arbitrary user-defined type formatters.

The public class is inheritable and implements `IEquatable<AttachableMemberIdentifier>`. Its metadata preserves the canonical reference's public signatures, parameter names, member flags, attributes, and nullable-oblivious (`Unknown`) annotations. Read-only property getters are nonvirtual, and typed equality cannot be overridden.

The [validation receipts](../validation/AttachableMemberIdentifier/README.md) establish this bounded CLR contract against the canonical reference and a genuine managed runtime implementation. They cover identifier construction, equality, operators, hashing, text, metadata, and collection use. They do not establish XAML parser or loader integration, or attached-property storage behavior. The later property-services slice is documented separately.
