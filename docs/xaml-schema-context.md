# XAML schema context and language catalog

RPF provides `System.Xaml.XamlSchemaContext`, the static `XamlLanguage` catalog,
and `IXamlSchemaContextProvider` in `System.Xaml`. A schema context maps CLR
types and XAML names, resolves XML namespaces and their CLR namespace mappings,
and exposes its discovered types and namespaces. `XamlLanguage` supplies the
shared XAML directives and built-in language types. The provider interface lets
an object expose the schema context used to interpret its XAML.

```csharp
using System.Xaml;

var context = new XamlSchemaContext();
XamlType stringType = context.GetXamlType(typeof(string));
XamlType markupExtension = XamlLanguage.MarkupExtension;
```

The public surface covers the constructors, settings, lookup and enumeration
members of `XamlSchemaContext`, the language catalog, and the provider
contract. Schema-context lookup uses lazy caches; concurrent lookups publish a
single cached descriptor, and failed resolution can be retried. Namespace
discovery accounts for assembly XML namespace attributes, compatible namespace
mappings, and collectible assemblies. The context can retain discovered
metadata independently of a collectible assembly's lifetime. The reproducible
cases and their precise expected observations are kept in the validation
project rather than inferred from these examples.

This is a managed schema metadata slice. It does not provide a general XAML
parser, reader/writer pipeline, BAML implementation, or native Windows
certification. Metadata compatibility and runtime behavior are measured
separately: the canonical public declarations target the WindowsDesktop
10.0.13 reference assembly, while executable observations use the official
managed System.Xaml 10.0.12 runtime oracle on .NET 10. These version numbers
describe different artifacts and should not be conflated.

The language namespace constants retain the framework URIs
`http://schemas.microsoft.com/winfx/2006/xaml` and
`http://www.w3.org/XML/1998/namespace`. RPF source and the validation callers
are licensed under the repository MIT license; see [`LICENSE`](../LICENSE).

[Validation and reproduction](../validation/XamlSchemaContextParity/README.md)
records the focused API and behavior evidence, including earlier failed
probes. The final composed v66 actor passed the focused foundation run, and the
independent v69 replay passed with restoration verified against the same actor
and preserved caller package. Cohort acceptance is complete; the earlier
v62 `XamlType` protected nested type discrepancy remains recorded as history.
