# WpfSdkSwitch

Checks that a WPF project moves to the RPF SDK with only its SDK line changed.
It uses the window from the [SDK switch sample](../../samples/OperationsDashboard/SdkSwitch/).

## Run it

```sh
dotnet run tools/Build.cs -- pack
dotnet run tools/Build.cs -- smoke
```

`pack` builds the local packages. `smoke` starts the application and checks startup, binding, clicks and drawing.

A failure means an unchanged WPF application no longer builds or runs after the SDK switch.

`WpfSdkSwitch.csproj.before` is the original Microsoft SDK project.
