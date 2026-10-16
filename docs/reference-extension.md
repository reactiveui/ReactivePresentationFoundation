# Referencing named objects

`System.Windows.Markup.Reference` resolves a name through the
`System.Xaml.IXamlNameResolver` service supplied to `ProvideValue`. The open class
inherits `MarkupExtension` and belongs to `System.Xaml`.

```csharp
var reference = new System.Windows.Markup.Reference("target");
object valueOrToken = reference.ProvideValue(serviceProvider);
```

The application or loader must supply the resolver. A successful lookup returns
the exact resolved object. An unresolved lookup calls
`GetFixupToken(new[] { Name }, canAssignDirectly: true)` and returns the opaque
token, including a possible null result. The resolver's surrounding application
or loader owns eventual assignment and token settlement. `Reference` does not
subscribe to scope-completion events or consult `IsFixupTokenAvailable`.

## Names, failures and callbacks

Both constructors and the `Name` setter preserve the supplied string reference,
including null, empty and whitespace values. `ProvideValue` first rejects a null
provider, then requests the canonical resolver service, then rejects a null or
empty name. Whitespace names are passed through unchanged.

Service callbacks can replace the name before lookup. If a resolver callback
changes `Name` and returns null, the fixup request receives the current name,
including null. The extension does not revalidate it, retry the lookup or restore
earlier state. Provider, resolver and fixup exceptions propagate directly.
Repeated calls obtain the service and resolve again; no provider, object or token
cache is introduced.

## Validation and limits

The [public API probe](../validation/ReferenceExtension/Program.cs) exercises
construction, failure ordering, ordinary lookup, unresolved names, callback
mutations and token/error results against the official WindowsDesktop 10.0.12
managed `System.Xaml` asset and RPF. The
[validation guide](../validation/ReferenceExtension/README.md) records the exact
asset identity and commands. All seven focused tests pass under the repository
analyzer policy, with zero build warnings or errors. They additionally check object and
exception identity, nullable metadata, derived virtual dispatch and fresh fixup
name arrays.

This delivers the extension and its application-provided service path. Automatic
`x:Reference` syntax recognition by every RPF compiler/loader, framework-owned
resolver production, namescope visibility rules and forward-reference settlement
remain separate work. Managed Linux observations do not establish native
Windows/macOS WPF behavior or complete System.Xaml compatibility.
