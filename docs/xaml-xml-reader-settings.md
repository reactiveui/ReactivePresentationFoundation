# XAML XML reader settings

RPF supplies `System.Xaml.XamlXmlReaderSettings` in System.Xaml, deriving from [XamlReaderSettings](xaml-reader-settings.md). It has a public default constructor and a public copy constructor taking `XamlXmlReaderSettings settings`. The class is open for derivation; its read/write property accessors are nonvirtual, and its reference-type signatures retain WPF's legacy nullable metadata.

The four properties declared by this class are:

| Property | Type | Default |
| --- | --- | --- |
| `CloseInput` | `bool` | `false` |
| `SkipXmlCompatibilityProcessing` | `bool` | `false` |
| `XmlLang` | `string` | `null` |
| `XmlSpacePreserve` | `bool` | `false` |

It also inherits six read/write properties: `AllowProtectedMembersOnRoot`, `IgnoreUidsOnPropertyElements`, `ProvideLineInfo` and `ValuesMustBeString` default to `false`; `BaseUri` and `LocalAssembly` default to `null`.

Setters retain supplied values without validation. In particular, `XmlLang` accepts null, empty, whitespace and arbitrary language strings; setting it does not validate a language tag. `BaseUri`, `LocalAssembly` and `XmlLang` retain the supplied object identities.

```csharp
using System.Xaml;

var settings = new XamlXmlReaderSettings
{
    BaseUri = new Uri("views/", UriKind.Relative),
    XmlLang = "en-US",
    XmlSpacePreserve = true,
    ProvideLineInfo = true,
};
var copy = new XamlXmlReaderSettings(settings);
settings.XmlLang = "fr"; // copy.XmlLang remains "en-US"
```

The copy constructor copies all ten values into an independent instance. Copying is shallow: the URI, assembly and language objects retain their identities, while subsequent property assignments on either settings instance do not affect the other. `new XamlXmlReaderSettings(null)` produces defaults. A derived settings instance is accepted as the copy source; the ten settings values are copied, without preserving its runtime type or additional derived state. `new XamlReaderSettings(settings)` copies only the six inherited values into a base settings instance.

This addition supplies settings storage and copying. Runtime reader integration has not been added: these flags do not yet establish input closing, XML compatibility processing, language or whitespace handling, or enforcement of inherited reader settings.

[Validation and reproduction](../validation/XamlXmlReaderSettings/README.md) cover exact public metadata against WindowsDesktop 10.0.13 and managed behavior against a separate System.Xaml 10.0.12 runtime oracle. All 10,752 copy cases agree, and normalized observations are byte-equal. Three focused tests passed against the actual Release product DLL; whole-file coverage is 18/18 executable lines and 2/2 branches (100%). These bounded checks do not establish general XML/XAML parsing support.
