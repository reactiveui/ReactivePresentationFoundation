# MenuSharedLab

Builds the same menu XAML and C# files with Microsoft WPF, with RPF projects and with the RPF SDK.
The files come from the menu sample, so no copy exists here.

## Run it

Build the XAML compiler first. Then build a fixture and run the probe.

```sh
dotnet build validation/MenuSharedLab/MenuSharedLab.Wpf.csproj -c Release -p:EnableWindowsTargeting=true
dotnet build validation/MenuSharedLab/SourceSdk/Probe/MenuSharedLab.SourceSdk.Probe.csproj -c Release -f net10.0 -p:RPFBackend=Portable -p:RPFRuntimeTargetFrameworks=net10.0
dotnet validation/MenuSharedLab/SourceSdk/Probe/bin/Release/net10.0/MenuSharedLab.SourceSdk.Probe.dll artifacts/menu-sdk
```

The probe opens the windows and nested popups, and checks threads and object lifetime.

A build failure means the shared files no longer compile on one side. A probe failure means menu behavior broke.

The WPF build does not run the windows on Linux.
