# XPS text and fixed-page text structure in Native AOT

This TUnit fixture publishes a Linux Native AOT executable and runs two groups of tests that are linked from the regular test projects, so the fixture and the regular suites run the same code.

- `XpsTextMarkupTests` of `tests/RPF.Printing.Tests` (9 test cases): a visual with a `TextBlock`, a `TextBox`, `FormattedText` with two formatting runs, an underline and wrapping, a `FlowDocument`, right-to-left text, a hyperlink, and text that falls back to outlines are written to an XPS package with `XpsSerializationManager`, and the saved fixed page markup (glyph runs, positions, brushes, embedded and obfuscated font parts) is read back and checked. The font is a TrueType file that the tests build themselves with `ControlledTrueTypeFont`.
- `FixedTextStructureTests` of `tests/RPF.Presentation.Tests` (8 test cases): fixed pages with glyph runs, ruling lines (paths with line geometry, filled thin rectangles, path figures, canvases), a ruled table and an image are shown in a `DocumentViewer`, and the text of Select All and Copy is compared with the reading order that the structure of the page gives (paragraph separation by rules, cell by cell and row by row reading of a table, embedded objects).

It does not establish parity or AOT support for the rest of the printing, XPS, document or XAML APIs.

## Changes to the shared tests for the fixture

The fixture defines `NATIVE_AOT_FIXTURE`.

- `XpsTextMarkupTests` leaves out two tests (`SavedPackageLoadsAndItsFixedPageShowsTheText` and `LoadedGlyphRunsOfAHyperlinkHaveTheNavigateUri`) and their helpers. They load the saved package with `XpsDocument.GetFixedDocumentSequence`, which parses the package with the XAML loader and fails here with `Cannot create unknown type '{http://schemas.microsoft.com/xps/2005/06}FixedDocumentSequence'` because the runtime-registration generator is disabled. That is an open item of the XAML loader, not of the text writer.
- `FixedTextStructureTests` runs unchanged: the `DocumentViewer` gets its template from the Aero2 theme dictionary, which the fixture makes part of the executable with `RPF.Themes.Aero2Theme.Register()` (`ThemeSetup.cs`) and which is found without loading anything by name (see [Native AOT themes](../../docs/native-aot-themes.md)). Earlier the test gave the viewer a template built in code, because the theme dictionary could not be loaded in a Native AOT executable.

## Warnings

The XAML schema registries and the collection-view registries that `PresentationFramework` loads report 38 trim and AOT analysis warnings (29 IL2026, 2 IL2055, 1 IL2072, 6 IL3050). None of them comes from the XPS writer, ReachFramework, the fixed-page structure code or the test code. The fixture therefore sets `IlcTreatWarningsAsErrors` and `ILLinkTreatWarningsAsErrors` to `false`; with them on, the publish fails with these warnings as errors. The 38 warnings are, by source line (the list below has 36; two more came with later changes: `src/RPF.WindowsBase/XamlWriterAttributeRegistry.cs` IL2026 and `src/RPF.System.Xaml/XamlArrayRegistry.cs` IL3050):

- `src/RPF.System.Xaml/XamlSchemaMemberRegistry.cs`: 11 (IL2026)
- `src/RPF.System.Xaml/XamlSchemaContext.Namespaces.cs`: 7 (4 IL3050, 2 IL2055, 1 IL2026)
- `src/RPF.System.Xaml/XamlCollectionSchemaRegistry.cs`: 4 (IL2026)
- `src/RPF.System.Xaml/Markup/ValueSerializer.Discovery.cs`: 2 (IL2026)
- `src/RPF.System.Xaml/Markup/ArrayExtension.cs`: 1 (IL3050)
- `src/RPF.System.Xaml/Schema/XamlValueConverter.cs`: 1 (IL2072)
- `src/RPF.System.Xaml/XamlType.Reflection.cs`, `XamlShouldSerializeRegistry.cs`, `XamlPrivateAccessTypeRegistry.cs`, `XamlDictionaryEntryRegistry.cs`, `XamlDependencyPropertyFieldRegistry.cs`, `XamlCollectionMethodRegistry.cs`, `XamlAttributeTypeNameRegistry.cs`: 1 each (IL2026)
- `src/RPF.PresentationFramework/CollectionViewTypeRegistry.cs`: 2; `src/RPF.PresentationFramework/BindingListFilterRegistry.cs`: 1 (IL2026)

The optional RPF runtime-registration generator is disabled, and the command line must pass `-p:RPFEnableRuntimeRegistrationGenerator=false` so that it reaches the transitive projects as well. A publish with the generator enabled reports 405 warnings (368 IL3050, 31 IL2026, 4 IL2111, 1 IL2055, 1 IL2072), again none from the areas of this fixture.

## Result

On Linux x64, a publish using SDK `11.0.100` (the ILCompiler package is 10.0.15) produced a native ELF executable with the 38 warnings above, and all 17 test cases passed. Windows and macOS were not tested.

From the repository root, using a working .NET 10 Native AOT toolchain:

```sh
artifact_dir=$(mktemp -d "${TMPDIR:-/tmp}/rpf-xps-text-aot.XXXXXX")
dotnet publish validation/XpsTextAot/XpsTextAot.csproj --artifacts-path "$artifact_dir" -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false
"$artifact_dir/publish/XpsTextAot/release_linux-x64/XpsTextAot" --progress off --minimum-expected-tests 17
```
