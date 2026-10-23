# XAML preserve-directive compatibility

The XML reader validates `mc:PreserveElements` and `mc:PreserveAttributes`
against [the pinned WPF XmlCompatibilityReader implementation](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/XmlCompatibilityReader.cs).
That implementation parses and validates these declarations but does not use
them to restore ignored XML elements or attributes. RPF retains that behavior.

Each entry names a namespace prefix and a local name, or a namespace wildcard.
The prefix must exist, the name must satisfy the XML name grammar, and the
namespace must be declared in `mc:Ignorable` on the same element. An inherited
declaration alone is insufficient. A locally listed supported namespace satisfies
validation and remains supported.

Duplicate names, duplicate wildcards, and mixed names and wildcards are rejected
within each directive and namespace. Aliases for the same namespace share those
constraints. Element and attribute preserve lists are independent, as are
`ProcessContent` rules. A declaration in a nested scope starts its own validation
set. Empty lists are valid. Invalid declarations produce `XmlException`. Name
errors identify the declaration attribute; scope verification runs after all
attributes and reports the final attribute's physical location, following WPF.
Compatibility handlers run in source order, and unknown compatibility attribute
names are rejected. `SkipXmlCompatibilityProcessing` bypasses these
rules and exposes the attributes as ordinary directives.

The implementation adds no public declarations or platform-specific code.
Ordinary documents without preserve declarations do not allocate preserve rule
sets. This section does not establish complete markup compatibility; complete
alternate-content grammar, namespace substitution, and other XML-reader details
remain separate work. Full WPF API and binary compatibility remain incomplete.

[Linux validation receipts](compatibility-receipts/xaml-preserve29/tests.json)
record the new declaration checks and surrounding reader, writer, and loader
regressions, with the strict net10.0 build output alongside them.
