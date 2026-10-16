# XAML reader settings

RPF supplies the public `System.Xaml.XamlReaderSettings` class in System.Xaml with the canonical WPF constructors and six read/write properties. The class is open for derivation; its property accessors are nonvirtual. Its reference-type signatures preserve WPF's legacy nullable metadata.

| Property | Type | Default |
| --- | --- | --- |
| `AllowProtectedMembersOnRoot` | `bool` | `false` |
| `BaseUri` | `Uri` | `null` |
| `IgnoreUidsOnPropertyElements` | `bool` | `false` |
| `LocalAssembly` | `Assembly` | `null` |
| `ProvideLineInfo` | `bool` | `false` |
| `ValuesMustBeString` | `bool` | `false` |

Each setter retains its value. `BaseUri` accepts null, relative, absolute and empty relative URIs and retains the exact supplied object. `LocalAssembly` accepts null and retains the supplied assembly identity.

```csharp
using System.Xaml;

var settings = new XamlReaderSettings
{
    BaseUri = new Uri("views/", UriKind.Relative),
    LocalAssembly = typeof(App).Assembly,
    ProvideLineInfo = true,
};
var copy = new XamlReaderSettings(settings);
settings.ProvideLineInfo = false; // copy.ProvideLineInfo remains true
```

The copy constructor copies all six values into an independent settings instance. It is a shallow copy: `BaseUri` and `LocalAssembly` keep their original object identities. Reassigning properties on either settings instance does not change the other. Passing null to `new XamlReaderSettings(null)` produces default settings rather than throwing.

This addition provides settings storage and copying. RPF has no runtime XAML reader integration for these settings yet. Setting a flag does not establish that a reader enforces protected-member access, UID handling, line-information production or string-only values, nor that it resolves references using the stored URI or assembly.

[Validation and reproduction](../validation/XamlReaderSettings/README.md) cover exact public metadata against WindowsDesktop 10.0.13 and managed behavior against the separate System.Xaml 10.0.12 runtime oracle. The 194 observed rows comprise defaults, null copying and 192 copy permutations. Three focused tests run against the actual Release product DLL; whole-file coverage for this class is 24/24 executable lines and 2/2 branches (100%). These bounded checks do not establish general XAML parsing support.
