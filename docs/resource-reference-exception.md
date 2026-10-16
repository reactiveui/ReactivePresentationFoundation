# Resource lookup failures and stored null values

Commit `68ad1228` makes `FrameworkElement.FindResource` throw
`System.Windows.ResourceReferenceKeyNotFoundException` for an absent key. Its
`Key` property retains the original key object, allowing callers to identify
which lookup failed without parsing a message.

The lookup carries a separate internal `found` flag. A present key whose value
is null succeeds and `FindResource` returns null. Lookup checks the element's
resources (including merged dictionaries), then ancestor resources, then the
active application's resources. A stored null stops lookup at its containing
scope; it does not fall through to an ancestor or application value.
`TryFindResource` continues to return null for either an absent key or a stored
null, so its return value alone cannot distinguish the two. Both methods reject
null keys with `ArgumentNullException` for `resourceKey`.

The exception derives from `InvalidOperationException`. Its canonical surface
has public parameterless and `(string message, object resourceKey)` constructors,
a protected `(SerializationInfo info, StreamingContext context)` constructor,
a read-only `object Key` property, and a public `GetObjectData` override.
The parameterless constructor leaves `Key` null. The two-argument constructor
retains even a null or exception-valued key; an exception-valued key is not an
inner exception. Formatter serialization retains inherited exception state and
a `Key` entry. These legacy formatter members preserve the audited declaration
metadata, including the absence of added `Obsolete` attributes. The exception's
reference-valued declarations and the two public lookup signatures have effective
nullable state `Unknown` (oblivious); this is an annotation contract, not a
promise of non-null results or acceptance of null lookup keys.

[The validation record](../validation/ResourceReferenceException/README.md)
documents five focused tests, unchanged official-reference caller execution,
strict product build receipts, full changed-code coverage, and the official
managed exception comparison. The official exception runtime probe used 10.0.12;
reference metadata came from 10.0.13. Official `FrameworkElement` execution was
blocked by Windows CRT initialization on Linux. Consequently the local lookup
policies above are candidate behavior, not an official runtime lookup oracle
result. Exact localized message parity, system-resource fallback, and dispatcher
unhandled-exception delivery are unverified.

The earlier [resource lookup annotation audit](resource-lookup-annotations.md)
remains a historical account of `fc87692a`; its unchanged-body result does not
describe the subsequent runtime change.
