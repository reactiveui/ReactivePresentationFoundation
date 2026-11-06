# StaticExtension

`System.Windows.Markup.StaticExtension` supplies a static field, property or enum value through `MarkupExtension.ProvideValue`. Both constructors, `Member`, `MemberType` and the inherited virtual slot match the pinned .NET10 WPF public declaration, including unknown nullable contracts, named parameters and the string-null `DefaultValue` overload.

```csharp
using System.Windows.Markup;

var extension = new StaticExtension(nameof(Math.PI)) { MemberType = typeof(Math) };
var pi = (double)extension.ProvideValue(null);
```

Ordinary SDK callers use the API without source migration. The contextual reflection scope used in the validation harness is for its deliberately isolated private assembly-load context; ordinary application loading requires no custom loader or additional scope setup.

An explicit `MemberType` bypasses provider services. Otherwise the extension requests `IXamlTypeResolver` and resolves the initial qualified prefix. Provider or resolver callbacks may change `Member`; the current suffix is consumed using the original delimiter. Those mutations persist, and nested evaluation does not cancel the outer lookup. Public static fields are searched one declaring type at a time through the hierarchy before public static properties; an inherited public property with a private getter can be read, and a hiding write-only property stops the search. A Windows WPF 10.0.13 probe covers both cases. Enum parsing uses the selected type. Reflection getter exceptions retain their wrapper and original inner error. There is no provider or result cache, dispatcher requirement, retry or new ordering fence.

For an explicit `MemberType`, WPF reads the type's `FullName` after capturing the selected member and before
checking the type or reflecting the member. A Windows WPF 10.0.13 probe covers type-name callbacks that mutate the
extension, throw, or return null; missing-member diagnostics use the captured type name and current member text.

Public `TypeDescriptor` discovery in the owning contextual reflection scope returns the internal descriptor converter. Its `InstanceDescriptor` selects the public string constructor with the current `Member`, including null, and is complete. `MemberType` is not serialized by that descriptor. Other conversions retain the base `TypeConverter` behavior. The converter caches only the owned public constructor; descriptors were observed without invoking them.

The class has two reference fields. An earlier Linux/.NET10.0.12 implementation measured warmed costs of 32B per construction, 0B for property reads and explicitly typed reference/property lookup, 88B for qualified lookup, 24B for an enum result, and 136B for a descriptor. The escaped 4096-byte positive allocation was 4120B. Those measurements predate the hierarchy and registered-lookup changes and are not current performance claims. The measurements used 128 warmups and 4096 samples; `coldBytes` measured the first call after mode setup.

The public reference class attributes are augmented by two independently observed runtime attributes: `TypeForwardedFrom` with the PresentationFramework3.5 identity and `TypeConverter` naming the internal converter. The reference-declared shape is exact; raw whole-reference class-attribute equality is intentionally false. Diagnostic English exception text is not an equality contract.

Validation reuses69 unchanged public-reference observation actors, an unchanged genuine caller and an actual repository-SDK caller. Their public results, extension state, callback traces/order, exception types/parameters/HResults/original causes and descriptor identities match the bounded official-managed observations. The official asset was exercised only through reviewed public APIs on Linux; this is not a native Windows/macOS WPF claim. The retained initializer case was not executed, and loader/native/initializer blockers remained blockers.

See [validation](validation/static-extension/README.md) for current counters, provenance, setup failures and the corrected fixture-staging incident.
