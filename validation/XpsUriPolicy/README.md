# XPS root and resource URI policy foundation

The unwired part policy, root/URI XML reader, and node-aware reference validator
are adapted from WPF 10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

- [FixedSchema.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSchema.cs)
- [XPSS0ValidatingLoader.cs](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/XPSS0ValidatingLoader.cs)
- [PresentationFramework Strings.resx](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Resources/Strings.resx)

Original .NET Foundation MIT attribution is retained in the source headers; see
the repository LICENSE. The original downloaded Strings.resx SHA-256 is
`C4C336CC79FFAB8ABCB97D37B2B19CF0F187662E09A87A5997F5263B20578E40`.
`XpsValidationMessages` retains the exact neutral diagnostics. Localized satellite
resources are not supplied by this foundation.

`XpsPartPolicy` dispatches the six supported parameter-free media types, selects
the fixed/document-structure root namespace, and applies WPF's URI extraction
rules. Resource dictionary Source attributes are rejected. NavigateUri is excluded.
ColorConvertedBitmap and ContextColor parsing retain their literal-prefix,
literal-space, case, and empty-token behavior.

`XpsRootUriReader` checks the first element's namespace, without checking its local
name. URI validation remains lazy and accessor-dependent: Value and the three
GetAttribute overloads preserve WPF's different attribute-name choices. The last
value is cached by object identity, not string equality. Read-call counters are
preserved, including unsuccessful reads. A successful Read alone does not prove
that every resource URI was checked. Inherited XML reader indexers retain WPF's
forwarding behavior.

`XpsUriReferenceValidator` rejects different-node duplicate URIs for fixed
documents/sequences while allowing repeats on the same node. Duplicate tracking
occurs before the supplied required-resource snapshot's membership/MIME checks.
The loader remains responsible for supplying the correct inherited resource scope.

Shared TUnit tests exercise the actual private WPF reader and schema policy in a
genuine Windows oracle pinned to 10.0.13. Portable tests additionally compose the
real source reader, compatibility reader, XSD settings, relationship validator,
resource snapshot and root/URI reader. These tests access attribute values so the
lazy checks run; they never invoke an object loader.

This work does not add a document-loading entry point. Package acquisition,
recursive loading/resource-scope lifetime, XPS ambient context, restricted XAML
object construction and downstream proxy validation still require integration.
Native AOT and macOS support need separate verification.
