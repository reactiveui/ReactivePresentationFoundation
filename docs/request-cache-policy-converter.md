# Request cache policy converter

`System.Windows.Media.RequestCachePolicyConverter` converts a case-insensitive HTTP cache level name into an `HttpRequestCachePolicy`, and converts either HTTP or general request cache policies to their level names.

```csharp
using System.Net.Cache;
using System.Windows.Media;

var converter = new RequestCachePolicyConverter();
var policy = (HttpRequestCachePolicy)converter.ConvertFrom("CacheIfAvailable");
string level = (string)converter.ConvertTo(policy, typeof(string));
```

`CanConvertFrom` accepts only `string`; `CanConvertTo` accepts `string` and `InstanceDescriptor`. Parsing and invalid enum handling follow the BCL. A null input uses the base converter exception; a non-string input throws `ArgumentException` with parameter `value` and the localized `General_BadType` message. Resource selection follows `CurrentUICulture`; formatting follows `CurrentCulture`.

The descriptor path preserves an upstream constructor-reflection bug: it looks for a constructor taking the policy type instead of the level enum. The returned `InstanceDescriptor` therefore has null `MemberInfo`, and BCL `Invoke()` returns null. Consumers must not rely on that descriptor to reconstruct a policy. This compatibility behavior does not establish request caching, network access, or a reliable descriptor round trip.

## Validation boundary

The selected .NET 10.0.13 actor passes three focused tests, with 20/20 executable lines and 18/18 branches covered in this converter. Its complete declared public/protected metadata matches the genuine reference raw exactly, including typed custom attributes and effective nullability; all 175 metadata leaf mutation controls are rejected. The metadata reader uses read-only `MetadataLoadContext` inspection. Behavior guidance comes from retained official WPF v10.0.0 source and the BCL, not a native cache-converter runtime capture.

See [converter localization](converter-localization.md) for the neutral and thirteen satellite resources, and the [retained evidence](validation/request-cache-localization-2026-10-17/README.md) for actor identity, raw reports, rejected attempts, and limits.

Fresh strict managed builds for .NET 8, 9, 10, and 11 and the .NET 10 facade build each finish with zero warnings and errors. The final v966 actor's PresentationCore DLL and PDB are byte-identical to the runtime-tested v950 component; the retained identity review verifies all six module identities and 1,001 source-document hashes. Those build inputs precede the later build/SDK-only merge, so this is evidence for the hashed inputs rather than an exact current-HEAD build claim.
