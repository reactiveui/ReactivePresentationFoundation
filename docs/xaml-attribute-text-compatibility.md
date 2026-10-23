# XAML attribute text compatibility

Object attribute values follow WPF's `XamlScanner.EnqueueAnotherAttribute` and
`XamlText` behavior from dotnet/wpf commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

After XML decoding, attribute text preserves spaces, line feeds and tabs, while
removing carriage returns. Explicit references such as `&#13;` therefore differ
from `&#10;` and `&#9;`. This processing occurs before markup-extension detection
and expansion on both root and child objects. A carriage return before `{` can
expose markup syntax after removal.

The leading `{}` literal escape is removed exactly once. The resulting literal
is emitted directly, even if it starts with another brace or another escape.
Nested markup arguments are parsed from the already normalized attribute text.

WPF disables carriage-return removal when the resolved member is named
`UnicodeString` and its declaring XAML type is named `Glyphs`. The check uses
names rather than CLR type identity. It therefore also applies to a member
inherited from a declaring type with that name. Other members on Glyphs, and
UnicodeString members declared on other types, retain ordinary normalization.

The reader caches the resolved member and normalized text for each object
attribute. Physical values used by namespace bindings, markup compatibility
directives and generic type-argument grammar remain separate from this object
attribute processing.

`XamlAttributeTextTests` covers reader values, escaped literals, root and child
markup extensions, declaring-type behavior, and object-writer results. Linux
validation receipts are under `docs/compatibility-receipts/xaml-attribute33/`.
This section does not establish complete WPF API or binary compatibility.
