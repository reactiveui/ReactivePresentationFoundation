# XAML namespace assembly attributes

`System.Windows.Markup.XmlnsDefinitionAttribute`, `XmlnsPrefixAttribute`, and `XmlnsCompatibleWithAttribute` are public sealed attributes in `System.Xaml`. Each targets assemblies and allows multiple instances.

```csharp
using System.Windows.Markup;

[assembly: XmlnsDefinition("urn:example:widgets", "Example.Widgets",
    AssemblyName = "Example.WidgetLibrary")]
[assembly: XmlnsPrefix("urn:example:widgets", "widgets")]
[assembly: XmlnsCompatibleWith("urn:example:widgets:v1", "urn:example:widgets")]
```

`XmlnsDefinitionAttribute(xmlNamespace, clrNamespace)` stores the XML-to-CLR namespace association in read-only `XmlNamespace` and `ClrNamespace` properties. Its mutable `AssemblyName` property starts as `null` and preserves any assigned string or `null`; it does not resolve or load an assembly. `XmlnsPrefixAttribute(xmlNamespace, prefix)` stores a preferred prefix in read-only `XmlNamespace` and `Prefix` properties. `XmlnsCompatibleWithAttribute(oldNamespace, newNamespace)` stores a compatibility declaration in read-only `OldNamespace` and `NewNamespace` properties.

Constructors reject `null` with `ArgumentNullException`, checking arguments from left to right. `ParamName` is respectively `xmlNamespace` then `clrNamespace`, `xmlNamespace` then `prefix`, or `oldNamespace` then `newNamespace`; when both arguments are null, the first name wins. Empty strings, whitespace, arbitrary namespace or prefix text, embedded NUL characters, and Unicode strings are preserved. These attributes do not validate URI, XML-prefix, CLR-namespace, or assembly-name syntax.

This slice provides assembly metadata and ordinary reflection behavior. It does not establish parser, schema-context, serializer, namespace-resolution, or compatibility-rewrite integration.

## Compatibility evidence

The canonical public metadata baseline is `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, `ref/net10.0/System.Xaml.dll`. The retained comparison matches type identity, flags, base types, assembly usage, constructors, properties, accessors, parameter names, custom attributes, and effective nullable metadata. String nullability is `Unknown`, matching that reference contract; constructor runtime null rejection is a separate behavior.

The independent behavior oracle is Microsoft WindowsDesktop managed `System.Xaml` **10.0.12**, executed with `COMPlus_ReadyToRun=0`. Product observations match all 147 constructor cases, including 39 null rejections, and 252 `AssemblyName` assignments. The unchanged caller compiled against the canonical reference also passed against both genuine and product assemblies. The genuine runtime has additional nullable annotations, compiler-generated accessor attributes, `TypeForwardedFromAttribute`, and different member ordering; [the retained diff](../validation/XmlnsAttributes/records/genuine-metadata.diff) records these differences. Exact genuine-runtime metadata parity is not claimed.

The shared actual-product build includes both namespace and whitespace attributes. Its actor SHA-256 is `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12`; the strict build completed in 9.77 seconds with zero warnings and zero errors, with source hashes checked before and after. Both the agent and independent root actual-product runs passed four focused tests and covered 26/26 executable lines across the three complete namespace-attribute files. Coverage reports contain zero branches, so branch coverage is N/A. This is selected-file coverage, not whole-module coverage.

See [the validation guide](../validation/XmlnsAttributes/README.md) for retained records, loaded-assembly checks, and reproduction. The earlier source-linked module is a separate validation lane and is not the evidence for the actual product result.
