# XAML type visibility compatibility

The reader and mapper visibility behavior follows the System.Xaml and
PresentationFramework sources at [dotnet/wpf commit
4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d).
This is a scoped implementation of type visibility, not a claim of complete
XAML, WPF API, or binary compatibility.

`XamlXmlReader` checks each resolved type against its `LocalAssembly`, including
markup-extension suffix candidates. Public descriptors are accepted immediately.
Other descriptors require a CLR type and a local assembly. Private, protected,
and private-protected enclosing types remain inaccessible. Internal and
protected-internal types require same-assembly or friend-assembly access. Generic
arguments and element types are checked recursively. A denied type becomes an
unknown descriptor retaining its namespace, name, and type arguments; merely
finding it through reflection no longer exposes it to an ordinary reader.

Friend metadata is parsed completely before matching. Names are case-sensitive;
the first matching simple name determines the result. An omitted expected token
permits any reader token. An explicitly supplied token, including an empty token,
requires an equal reader token. Null friend identities throw `XamlSchemaException`
without an inner exception; invalid identities wrap the assembly-name parse
exception. Same-assembly access bypasses friend metadata. Successfully parsed
metadata is cached per schema context, with weak assembly keys.

`XamlTypeMapper` caches both admissions and denials for non-public types. Its
`AllowInternalType` override is consulted only for the internal-type shapes
recognized by WPF's mapper. An admitted type receives a plain `XamlType` whose
public visibility is masked to true, using the shared schema context. It does
not receive the WPF-specific type subclass. Public types continue sharing WPF
descriptors. Legacy `XamlTypeMapper.GetType` retains its own visibility checks
and failure contract; schema lookup itself retains denied descriptors instead
of throwing the legacy exception.

Ordinary member resolution checks accessor visibility separately from the
declaring type, which has already passed the type check. A public accessor can
therefore be used on an admitted internal type. Internal accessors use local or
friend assembly access; protected accessors require the configured root context
and an appropriate declaring or derived type. Private-protected accessors also
require assembly access. Non-public generic accessors check their method type
arguments using CLR visibility, independently of any descriptor visibility mask.
The parser accepts a readable member without a visible setter only when it is
read-only or its type is usable as read-only. A public scalar getter no longer
exposes a private setter. Explicit collection values use the same setter
visibility check, including protected root context.

These changes add internal implementation helpers and preserve the existing
public declarations. They do not establish complete attached-member visibility,
generated BAML known-type integration, the public WPF `XamlReader`, restrictive
readers, or asynchronous loading. SDK/settings-only migration and compatibility
with prebuilt WPF libraries still require broader work.

Focused Linux validation and the strict net10.0 build are recorded in
[the validation receipts](compatibility-receipts/xaml-visibility28/tests.json).
Friend-metadata edge cases use synthetic assemblies so malformed declarations
can be exercised without emitting invalid C# assembly attributes. Reader and
mapper tests use actual runtime types and an XML-to-object transform.
