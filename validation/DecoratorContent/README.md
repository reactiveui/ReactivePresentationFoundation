# DecoratorContent

Shares XAML and C# between RPF and WPF to check content ownership in `Decorator` and `UserControl`.
The **probe** is a program that opens the windows, checks them and saves screenshots.

## Run it

```sh
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/DashboardSdk/DecoratorDashboard.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/Probe/DecoratorContent.Probe.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet validation/DecoratorContent/Probe/bin/Release/net10.0/DecoratorContent.Probe.dll sample
```

Replace `sample` with `dashboard` or `namescopes` for the other checks.
A failure means content ownership, name lookup, resources or bindings behave wrongly.

On Linux you need a display. `tools/RunUnderWeston.cs --serve` starts a private Weston instance and sends six NUL-delimited fields to its supervisor over stdout. Keep stdin open for the lifetime of the display. The [folder test launcher](../OpenFolderManagedContract/run-folder-multi-order-isolated.sh) shows how to read and export the fields.
Put the Skia and HarfBuzz native libraries on `LD_LIBRARY_PATH`.
See [Fixture](Fixture/README.md) for what the shared windows check.

The probe prints its new private temporary output directory. Native mode accepts the application path after the mode.
