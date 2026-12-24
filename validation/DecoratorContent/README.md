# DecoratorContent

Shares XAML and C# between RPF and WPF to check content ownership in `Decorator` and `UserControl`.
The **probe** is a program that opens the windows, checks them and saves screenshots.

## Run it

```sh
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/DashboardSdk/DecoratorDashboard.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/Probe/DecoratorContent.Probe.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet validation/DecoratorContent/Probe/bin/Release/net10.0/DecoratorContent.Probe.dll sample artifacts/decorator-sample
```

Replace `sample` with `dashboard` or `namescopes` for the other checks.
A failure means content ownership, name lookup, resources or bindings behave wrongly.

On Linux you need a display, such as Weston started by `tools/RunUnderWeston.cs`.
Put the Skia and HarfBuzz native libraries on `LD_LIBRARY_PATH`.
See [Fixture](Fixture/README.md) for what the shared windows check.
