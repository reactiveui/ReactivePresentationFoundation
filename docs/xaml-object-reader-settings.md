# XAML object reader settings

RPF supplies `System.Xaml.XamlObjectReaderSettings` in System.Xaml. This public, nonsealed class derives from `XamlReaderSettings`, has a public parameterless constructor, and declares one nonvirtual read/write Boolean property, `RequireExplicitContentVisibility`, which defaults to `false`.

It also inherits six read/write settings:

| Property | Type | Default |
| --- | --- | --- |
| `AllowProtectedMembersOnRoot` | `bool` | `false` |
| `BaseUri` | `Uri` | `null` |
| `IgnoreUidsOnPropertyElements` | `bool` | `false` |
| `LocalAssembly` | `Assembly` | `null` |
| `ProvideLineInfo` | `bool` | `false` |
| `ValuesMustBeString` | `bool` | `false` |

```csharp
using System.Xaml;

var settings = new XamlObjectReaderSettings
{
    RequireExplicitContentVisibility = true,
    ProvideLineInfo = true,
    BaseUri = new Uri("views/", UriKind.Relative),
};
var baseSettings = new XamlReaderSettings(settings);
```

Setters retain their supplied values independently for each instance. `BaseUri` and `LocalAssembly` retain object identity, including null. `XamlObjectReaderSettings` has no copy constructor. The example calls the **base class** copy constructor, producing a `XamlReaderSettings` containing the six inherited values; it does not copy `RequireExplicitContentVisibility`. Later property assignments on either instance do not change the other. See [base reader settings](xaml-reader-settings.md) for the base copying contract.

This is settings storage only. RPF has no object-reader pipeline consuming these settings yet; setting `RequireExplicitContentVisibility` does not establish visibility enforcement or object-graph serialization support.

[Validation and reproduction](../validation/XamlObjectReaderSettings/README.md) document exact public metadata against WindowsDesktop 10.0.13 and managed observations against the separate official System.Xaml 10.0.12 runtime oracle. The 389 observation rows include 384 inherited-state/base-copy combinations. All four focused tests passed against the actual Release product DLL, with whole-file coverage of 4/4 executable lines and 0/0 branches (not applicable) for this class.
