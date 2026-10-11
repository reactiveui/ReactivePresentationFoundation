# Navigation Native AOT validation

This TUnit fixture links the production `PresentationFramework` and runs in a Native AOT executable. The test class registers two compiled pages with `RPF.Presentation.CompiledRoots`, as the generated initialization of an application does. The tests navigate a `Frame` to them by a relative URI and by a `pack://application:,,,/Assembly;component/` URI, check the `Navigating`, `Navigated` and `LoadCompleted` order, go back so that the journal creates the page again from its URI, and call `Application.LoadComponent` with a URI and with an existing component. No reflection finds the pages.

```sh
dotnet publish validation/NavigationAot/NavigationAot.csproj -c Release -r linux-x64 --self-contained true
./validation/NavigationAot/bin/Release/net10.0/linux-x64/publish/NavigationAot
```

The fixture does not treat trim and AOT warnings as errors because the framework still reports about 540 of them in other areas (collection views, value serializers, array extension); none comes from the navigation code.

Loose XAML files, compiled BAML resources and web documents are not part of this fixture: loose XAML is read by `XamlReader`, which is not Native AOT compatible, and BAML needs the `RPF.Baml` loader.

Verified on Linux. Not verified on Windows or macOS.
