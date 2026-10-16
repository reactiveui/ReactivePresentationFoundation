# XAML schema context settings

RPF supplies `System.Xaml.XamlSchemaContextSettings` in System.Xaml. It is a public, nonsealed class derived from `object`, with a default constructor and a copy constructor taking `XamlSchemaContextSettings settings`. Both read/write Boolean properties have nonvirtual accessors:

| Property | Default |
| --- | --- |
| `FullyQualifyAssemblyNamesInClrNamespaces` | `false` |
| `SupportMarkupExtensionsWithDuplicateArity` | `false` |

Setters store their supplied values independently. The copy constructor copies both values into a separate instance; subsequent assignments on either instance do not affect the other. Passing `null` produces the defaults.

```csharp
using System.Xaml;

var settings = new XamlSchemaContextSettings
{
    FullyQualifyAssemblyNamesInClrNamespaces = true,
};
var copy = new XamlSchemaContextSettings(settings);
settings.FullyQualifyAssemblyNamesInClrNamespaces = false;
// copy.FullyQualifyAssemblyNamesInClrNamespaces remains true.
```

A derived instance can be copied. Copying reads the two base properties even when the derived class hides them, and creates an ordinary `XamlSchemaContextSettings` instance. A derived constructor can also delegate to the base copy constructor, including with a null source. Additional derived state is outside this contract. The copy parameter retains the reference API's legacy unknown nullable metadata, despite accepting null at runtime.

This implementation supplies settings storage and copying only. It does not establish schema-engine integration, assembly-name qualification behavior, or markup-extension constructor resolution.

[Validation and reproduction](../validation/XamlSchemaContextSettings/README.md) cover exact public/protected metadata against the WindowsDesktop **10.0.13 reference assembly**, and matching observations against a separate official managed System.Xaml **10.0.12 runtime oracle**. Three focused tests passed against the actual Release product DLL; whole-file coverage was **12/12 executable lines and 2/2 branches (100%)**. These results apply to this settings class.
