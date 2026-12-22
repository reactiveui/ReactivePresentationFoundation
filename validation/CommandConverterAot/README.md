# Command conversion in Native AOT

This TUnit executable references `PresentationFramework` the way an application does and publishes with strict Native AOT analysis (`IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors`) for `net10.0` and `net11.0`. Its eight command cases convert command text with `CommandConverter` while every reflection fallback is off, which is the state of a Native AOT executable:

- standard commands by name and by owner (`Copy`, `ApplicationCommands.Copy`, `BrowseBack`, `ToggleBold`, `Play`) and the string form of a standard command;
- the public commands of `Slider` and `ScrollBar` through their owner type;
- custom owners of the application that nothing registers in code: a public static class with a command field and a command property (`AppCommands`) and an internal static class with a command typed as `ICommand` (`InternalCommands`). The registration generator registers them with `RPF.XamlStaticMemberRegistry`. A class without a command member (`NotCommands`), a missing member and an unknown name are refused;
- the same literals through `XamlReader.Parse` (`<KeyBinding Command="Copy"/>`, `ApplicationCommands.Copy`, `Slider.IncreaseLarge`, `local:AppCommands.Save`, `local:AppCommands.Export`) and a literal that names no command, which fails with `XamlParseException`.

The XAML cases register two things by hand, in the static constructor of the test class, because runtime XAML loading of framework types is not generated: `RPF.XamlSchemaMemberRegistry.Register(typeof(KeyBinding))` (the schema members of the element) and `RPF.XamlCollectionSchemaRegistry.Register(typeof(string))`. The `local` prefix maps through `[assembly: XmlnsDefinition]` in `AssemblyInfo.cs`; the generator registers that mapping and the types of the mapped namespace. A `clr-namespace:` URI without a registered manifest is not found in a Native AOT executable (see [registered XAML namespaces](../../docs/xaml-namespace-manifests.md)). Compiled XAML does not need these registrations, because the XAML compiler calls `CompiledCommandResolver` (see `tests/RPF.Presentation.Tests/CommandConverterDiscoveryTests.cs`).

## What failed before, and why

The strict publish of this project has no warning with the current framework (the 27 `IL2026` and 450 `IL3050` findings that earlier passes reported are gone, see [Native AOT analysis](../../docs/native-aot-analysis.md)). One case still failed at run time: `Slider.IncreaseLarge` in XAML. `CommandConverter` asks the XAML type resolver for `Slider`, and the resolver builds the manifest of the CLR namespace of the type from the types the generator listed. `XamlSchemaTypeRegistry.BuildManifest` compared `Type.Namespace` of each listed type with the namespace, and for a type that is nested in a nested type (`CoreFoundationComplexScriptBreaker.NativeMethods.CFRange` of `System.Windows.Media.TextFormatting`) Native AOT returns an empty `Type.Namespace` while `FullName` is correct. The manifest was refused with `ArgumentException: Each type must have a CLR name in the supplied namespace.` and every XAML type of a namespace with such a type, `Slider` among them, could not be resolved. `BuildManifest` still checks `Type.Namespace` first and, when it differs, checks the namespace of the outermost declaring type. The same case on the managed runtime passed, so the managed test `ManifestListsTypesNestedInNestedTypes` (`tests/RPF.WindowsBase.Tests`) checks the contract and this fixture is the regression test for the Native AOT behavior.

## Running

```sh
dotnet publish validation/CommandConverterAot/CommandConverterAot.csproj -f net10.0 -c Release -r linux-x64 -o artifacts/command-converter-aot-net10.0
artifacts/command-converter-aot-net10.0/CommandConverterAot --progress off
dotnet publish validation/CommandConverterAot/CommandConverterAot.csproj -f net11.0 -c Release -r linux-x64 -o artifacts/command-converter-aot-net11.0
artifacts/command-converter-aot-net11.0/CommandConverterAot --progress off
```

Results on Linux x64, SDK `11.0.101`: both publishes succeed without a warning or error and all 8 cases pass (net10.0 and net11.0). Before the `BuildManifest` change the XAML control and custom command case failed on net10.0 (7 of 8 passed).

## Windows Desktop 11 comparison and native execution

On Windows x64 the same eight command cases ran against Windows Desktop 11.0.0
without the RPF registry setup. WPF rejected `NotCommands.Text` with
`NotSupportedException`. The registered-only converter now throws that exception
and keeps the registration hint. The other seven cases agreed on the first run.
All eight passed with the corrected expectation.

Two additional TUnit cases use a lossless JPEG XR image and synthetic ICC profiles.
They verify URI context resolution, BGRA pixels and the intermediate bitmap for an
incompatible gray profile through `ColorConvertedBitmapExtension.ProvideValue`.

Windows x64, Fedora 45 x64 and macOS Arm64 passed all ten native cases on both target frameworks
without skips on 22 December 2026. The Fedora source archive generated MinVer warnings
about absent Git metadata. Neither linker nor native compiler produced a diagnostic.
The managed platform workflow publishes and runs this executable for both frameworks
on Windows x64, Linux x64 and macOS Arm64. Each run uploads its TRX result.
