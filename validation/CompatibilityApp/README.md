# CompatibilityApp

Hosts a separately compiled control library to check reusable `UserControl` behavior.
It checks bindings, local resources, name scopes, routed events and load events after a control moves.
The window comes from the [Operations Dashboard sample](../../samples/OperationsDashboard/Compatibility/).

## Run it

The repository smoke command builds packages, then runs this application with its probe.

```sh
dotnet run tools/Build.cs -- smoke
```

A failure means a control behaves differently when it comes from another library.

Set `-p:RPFBackend=WindowsWpf` for Microsoft WPF, or `Portable` for RPF, when you build the project.
`CompatibilityApp.csproj.before` is the project before the SDK change.
