# XAML name resolver service

RPF supplies the canonical `System.Xaml.IXamlNameResolver` interface for markup
extensions and applications that exchange name-resolution services. It lives in
the `System.Xaml` assembly alongside `IXamlNameProvider`, `INameScope` and the
other XAML service contracts.

| Member | Purpose |
| --- | --- |
| `object Resolve(string name)` | Obtain the object associated with a name. |
| `object Resolve(string name, out bool isFullyInitialized)` | Obtain an object and its provider-reported initialization state. |
| `IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope()` | Enumerate the provider's visible named objects. |
| `bool IsFixupTokenAvailable` | Report whether the provider supports deferred resolution. |
| `object GetFixupToken(IEnumerable<string> names)` | Request a token for unresolved names. |
| `object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly)` | Request a token with an explicit direct-assignment policy. |
| `event EventHandler OnNameScopeInitializationComplete` | Observe provider-reported scope initialization completion. |

All reference-type positions retain the WPF nullable-oblivious contract,
including nested generic arguments and event accessors. Applications can retain
the canonical named arguments `name`, `isFullyInitialized`, `names` and
`canAssignDirectly`.

## Using an application-provided resolver

A markup consumer obtains the resolver through its supplied `IServiceProvider`:

```csharp
var resolver = serviceProvider.GetService(typeof(System.Xaml.IXamlNameResolver))
    as System.Xaml.IXamlNameResolver
    ?? throw new InvalidOperationException("No name resolver was supplied.");

var value = resolver.Resolve(name: "target", out var isFullyInitialized);
```

The provider owns scope lookup, initialization tracking, unresolved-name policy,
token identity and completion events. Consumers should check
`IsFixupTokenAvailable` before requesting deferred resolution and unsubscribe
completion handlers when finished. Tokens are opaque objects interpreted by the
provider's surrounding loader or application; the interface supplies no default
token implementation.

The [focused tests](../tests/RPF.WindowsBase.Tests/XamlNameResolverTests.cs)
check the declared interface and recursive nullable metadata. An
[application-owned example provider](../tests/RPF.WindowsBase.Tests/XamlNameResolverTests.Helpers.cs)
also exercises service discovery from a real `MarkupExtension`, existing and
unresolved names, initialization changes, both token overloads, enumeration and
event subscription/removal. Its dictionary, token and completion policies are
test fixtures, not framework loader behavior.

## Validation and remaining work

The five focused Linux .NET 10 tests pass, and the containing Release test
project builds with zero warnings or errors. Independent metadata inspection
against the Microsoft WindowsDesktop 10.0.12 reference confirms the exact
interface signatures, flags, parameter names, output parameter and accessors.

Run the focused tests from the repository root:

```sh
dotnet run --project tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj \
  -c Release -f net10.0 -- --treenode-filter '/*/*/XamlNameResolverTests/*'
```

This addition establishes a service contract and permits application
implementations. Framework-owned service production, `x:Reference`, automatic
forward-reference settlement, XAML reader/writer integration, complete namescope
visibility rules and native Windows/macOS validation remain separate work. It
does not change the frozen API inventory counts or certify WPF runtime parity.
