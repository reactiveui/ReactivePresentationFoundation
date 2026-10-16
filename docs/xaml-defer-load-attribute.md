# XAML deferred-load metadata attribute

RPF supplies `System.Windows.Markup.XamlDeferLoadAttribute` in System.Xaml. This public sealed attribute derives from `System.Attribute` and identifies loader and content types. Its canonical usage is `[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]`.

The two public constructors take `(string loaderType, string contentType)` or `(Type loaderType, Type contentType)`. Four public, nonvirtual, getter-only properties expose the stored values:

| Property | String constructor | Type constructor |
| --- | --- | --- |
| `LoaderType` | `null` | Original loader `Type` instance |
| `ContentType` | `null` | Original content `Type` instance |
| `LoaderTypeName` | Original loader string | Eager snapshot of `loaderType.AssemblyQualifiedName` |
| `ContentTypeName` | Original content string | Eager snapshot of `contentType.AssemblyQualifiedName` |

The string constructor retains each string unchanged, including empty, whitespace, unresolved and embedded-null names. It performs no type resolution. The Type constructor retains type identity and reads `AssemblyQualifiedName` once for the loader, then once for the content, during construction. Getters return those snapshots without consulting the types again. A custom `Type` returning a null assembly-qualified name produces a null name property.

Both constructors reject null arguments with `ArgumentNullException`, naming `loaderType` or `contentType`. They validate the loader first, then the content, before reading either assembly-qualified name. If both arguments are null, `loaderType` wins. The public API retains the reference assembly's legacy unknown nullable metadata; consumers must account for the runtime null results described above.

```csharp
using System.Windows.Markup;

var names = new XamlDeferLoadAttribute("Example.Loader, Example", "Example.Content, Example");
// names.LoaderType is null; names.LoaderTypeName retains the supplied name.
var types = new XamlDeferLoadAttribute(typeof(MyLoader), typeof(MyContent));
// types.LoaderType is typeof(MyLoader); names are captured during construction.
```

This is a managed attribute contract. It does not implement deferred loading, loader activation, parser integration, a XAML loading engine or rendering.

[Validation and reproduction](../validation/XamlDeferLoadAttribute/README.md) retain an exact selected-type metadata/NRT comparison against WindowsDesktop **10.0.13**, and **114 matching observations** against the separate official managed System.Xaml **10.0.12** runtime oracle using the unchanged reference-compiled caller. Three focused actual-product tests passed; whole-file coverage was **18/18 executable lines (100%)**, with **0/0 reported branches (N/A)**. These results establish this attribute's bounded contract.
