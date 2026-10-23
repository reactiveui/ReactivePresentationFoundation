# XAML ProcessContent compatibility

`XamlXmlReader` supports the `mc:ProcessContent` selection and declaration rules
from [the pinned WPF XmlCompatibilityReader source](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/XmlCompatibilityReader.cs).
This closes the case where the reader discarded supported children inside an
ignorable wrapper even though the document requested that they be processed.

A matching ignorable element contributes its children and text to the XAML node
stream, while its opening and closing tags are suppressed. A named entry matches
the namespace URI and local name; `prefix:*` matches every name in that namespace.
Namespace aliases therefore share rules, and namespace bindings declared on a
transparent wrapper remain available to its descendants. Empty wrappers do not
leave a closing-tag marker behind. Other ignorable elements retain subtree-skip
behavior.

Mixed text and object content also uses the corrected
[collection-value writer path](xaml-collection-values-compatibility.md), so direct
text values can be followed by object items within the same items member.

Rules are inherited lexically. A local set for one namespace replaces that
namespace's inherited set; other namespaces still consult their parent scope.
Each nonempty declaration requires the referenced namespace to be listed in
`mc:Ignorable` on the same element. An inherited `Ignorable` declaration alone
does not satisfy this validation. Listing a supported namespace is valid and
does not cause supported elements to be hidden.

Qualified names require one colon, a defined prefix, and a valid XML name or the
wildcard. Duplicate names, duplicate wildcards, and mixed names and wildcards
are rejected. An empty declaration is allowed. Invalid declarations throw
`XmlException`, following the reference compatibility reader's exception family.
Name errors identify the declaration attribute. Scope validation runs after all
attributes and reports the final attribute's physical location.
`SkipXmlCompatibilityProcessing` skips
these rules and exposes compatibility attributes and unknown wrapper objects to
the ordinary XAML pipeline.

The new scope dictionaries and local declaration sets are allocated only when
needed. This section adds no public declarations or platform-specific code.
It preserves the parser's existing whitespace handling. It does not establish
complete markup compatibility: complete alternate-content grammar validation
and broader XML reader behavior still
require separate parity work. Full WPF API and prebuilt-library compatibility
remain incomplete.

`MustUnderstand` validation is described in
[its compatibility note](xaml-must-understand-compatibility.md).
Preserve-directive validation and compatibility attribute ordering are described
in [the preserve compatibility note](xaml-preserve-directives-compatibility.md).

The [local Linux test receipts](compatibility-receipts/xaml-processcontent28/tests.json)
record actual XML-to-object transforms, node-stream checks, invalid declarations,
and surrounding reader/loader regressions. The strict build output is retained
beside those receipts.
