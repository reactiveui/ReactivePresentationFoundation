# XamlXmlWriterSettings

`System.Xaml.XamlXmlWriterSettings` is a public, extensible class in RPF's `System.Xaml` assembly that derives from `XamlWriterSettings`. It stores the two XML writer flags and exposes the canonical copy operation.

```csharp
public class XamlXmlWriterSettings : XamlWriterSettings
{
    public XamlXmlWriterSettings();
    public bool AssumeValidInput { get; set; }
    public bool CloseOutput { get; set; }
    public XamlXmlWriterSettings Copy();
}
```

Both flags default to `false`. Each can be set and reset independently, and changing one instance leaves other instances unchanged. `Copy()` returns a new `XamlXmlWriterSettings` containing both current flag values. Calling it on a derived instance still returns the canonical `XamlXmlWriterSettings` type; derived fields and collections are not copied. Source, copy, and repeated copies can be mutated independently. There is no declared copy constructor. The separate inherited-base construction `new XamlWriterSettings(settings)` creates `XamlWriterSettings`, including when its argument is derived or null.

The accepted actor matches the full selected public/protected metadata of the Microsoft Windows Desktop 10.0.13 reference: type and member flags, assembly-qualified types, inheritance, interfaces, constructors, methods, accessors, attributes, parameters, modifiers, defaults, and nullable metadata. The properties are ordinary public instance nonvirtual Boolean accessors; `Copy()` is public, instance, nonvirtual, and parameterless. Its return has canonical oblivious (`Unknown`) nullable metadata. No public/protected fields, events, additional interfaces, or extra constructors are declared.

An unchanged caller compiled against that 10.0.13 reference was run against both the genuine System.Xaml 10.0.12 implementation and the accepted RPF actor. Their observations agree for defaults, all four flag combinations, reset, independent instances, copies, derived instances, base settings construction, and null receiver exceptions. This validates the settings contract; it does not establish XML writer pipeline integration or output/stream closing behavior.

Independent root review passed all 5 focused tests. Changed-file coverage is 11/11 executable lines (100%); branches are 0/0, so branch percentage is not applicable. Each test recorded the actual loaded assembly path and MVID. The runner also pinned the caller bytes and checked the actor DLL/PDB before and after execution. The strict `RPF.System.Xaml` product build succeeded in 6.63 seconds with 0 warnings and 0 errors.

The accepted source SHA-256 is `986f90dd0633394426895e97059b1b29830be920797c5b44b89cfd4ef5ac3438`; the accepted actor SHA-256 is `c50a40c88ca2c8f5a40caf2b5d703f4be4f7ac8e42eda9eca11da7012b6f56e5`. An earlier actor lacking `Copy()` was rejected before acceptance. Its preliminary build or checks are not evidence of a complete implementation.

See the [validation guide](../validation/XamlXmlWriterSettings/README.md), [worker evidence](../validation/XamlXmlWriterSettings/records/worker/), and retained [root evidence](../validation/XamlXmlWriterSettings/records/root/). The original root run is under `artifacts/xaml-xml-writer-settings-composed-v7/root-review`, with its summary at `artifacts/root-xaml-xml-writer-settings-review-v7.log` and strict build at `artifacts/xaml-xml-writer-settings-composed-v7/build.log`.
