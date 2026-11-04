# XPS XML markup compatibility foundation

RPF's internal `System.Windows.Markup.XmlCompatibilityReader` and forwarding
`XmlWrappingReader` are adapted from the complete MIT-licensed WPF implementation
at commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` (WPF 10.0.13).

| Upstream file | SHA-256 of original downloaded bytes |
| --- | --- |
| [XmlCompatibilityReader.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/XmlCompatibilityReader.cs) | `9C7D1C5A390EB733E7F36016235CDEEFC9A5D5969AB9DFF71A572CD3678D58B9` |
| [XmlWrappingReader.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/XmlWrappingReader.cs) | `02B0E3A26488AADBA0216C6851C3187762C5DF7675C9D15F3CC6D8E9BE5DE789` |
| [WindowsBase Strings.resx](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/WindowsBase/Resources/Strings.resx) | `A7D90FFC142D8681E167D1FB519020F1DC6E1287F72C8B30DEF9E2CC9E88AEA2` |

Original copyright and licensing are retained in the source headers; see the
repository MIT LICENSE. `XmlCompatibilityMessages` contains the original neutral
XCR diagnostic strings. RPF does not add localized satellite resources here.

The port includes ignorable elements and attributes, ProcessContent, MustUnderstand,
AlternateContent/Choice/Fallback grammar, namespace mapping and cycle detection,
scoped declarations, attribute navigation, physical source coordinates, and source
ownership. PreserveElements/PreserveAttributes retain WPF's declaration validation
and storage behavior; WPF does not use them to expose ignored content in this reader.

Implementation-only changes split the reader into partial files, add nullability
annotations and XML documentation, encapsulate forwarding fields, and extract
private helpers to satisfy analyzers. Dictionary storage and first-unknown-prefix
short-circuit behavior are retained. Root scope construction remains eager. The
namespace-mapping hook is internal in RPF; shared oracle tests use both public and
nonpublic reflection binding flags to reach the corresponding WPF hook.

The genuine test project pins WPF 10.0.13 and shares its TUnit test source with the
portable focused project and `RPF.Presentation.Tests`. Tests compare XML reader
observations rather than constructing UI objects.

This remains an unwired streaming XML foundation. It supplies no XPS schema,
root-namespace, URI/resource, package, or object-construction validation. A loader
must compose those checks before consuming untrusted content. Managed XML APIs
alone do not establish Native AOT or macOS support; those require separate checks.
