# XmlNamespaceMapping

`System.Windows.Data.XmlNamespaceMapping` pairs a prefix with a `System.Uri`. The parameterless constructor leaves both properties unset. The two-argument constructor stores `prefix` and `uri` as supplied, including nulls. It accepts empty, relative, unusual, and otherwise hostile values without validating them at construction time.

`Prefix` and `Uri` may be assigned only between `ISupportInitialize.BeginInit` and `EndInit`. `EndInit` requires both values; it validates `Prefix` first, then `Uri`, and throws `InvalidOperationException` if the first missing value is found. A failed `EndInit` leaves initialization active, so the missing value can be supplied and `EndInit` retried. The setters themselves accept null and do not validate or normalize the assigned value.

Equality, `Equals`, `GetHashCode`, and the equality operators are part of the observed contract for the mapping value and are covered across matching, differing, null, and hostile values. See the [parity record](../validation/XmlNamespaceMappingParity/README.md) for the oracle comparison, metadata, identity, and coverage evidence.

The validation concerns this value type and its initialization protocol. It does not establish behavior of namespace collections, XAML parsing, rendering, or native integration. The managed Linux run establishes behavior for the frozen products used in that run.
